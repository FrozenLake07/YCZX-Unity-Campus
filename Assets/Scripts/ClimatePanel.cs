using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UI = UnityEngine.UI;
using static Guide;

/// <summary>
/// A single side sheet for the running scene. Walk owns pause, mouse lock and global hotkeys.
/// All displayed values come from CampusClimate, including changes made with commands.
/// </summary>
public sealed class ClimatePanel : MonoBehaviour
{
    public bool Visible { get; private set; }

    const float Width=416, Height=668, Left=24, Content=368;
    static readonly Color JadeDark=C(0x245047), JadeHover=C(0x37665B);
    static readonly Color Wash=C(0xE6E9DF), Active=C(0x205047);
    static readonly string[] WeatherNames={"晴天","多云","雾天","雨天","雪天"};
    static readonly string[] SeasonNames={"春季","夏季","秋季","冬季"};
    static readonly string[] MomentNames={"清晨","正午","黄昏","夜晚"};
    readonly int[] Minutes={390,720,1050,1260};
    static readonly string[] Examples={"time 17:30","weather rain","季节 秋","help"};
    static readonly Vector2 MidLeft=new Vector2(0,.5f);

    Walk walk;
    Guide guide;
    CampusClimate climate;
    Canvas canvas;
    CanvasGroup opacity;
    UI.GraphicRaycaster raycaster;
    RectTransform sheet;
    Font body,display,numbers;
    Texture2D icons,sky;
    GameObject ownEvents;
    UI.Text clock,summary,speed,autoText,feedback;
    UI.Slider timer,rate;
    UI.Button autoButton;
    UI.InputField input;
    Choice[] moments,weather,seasons;
    float opened,lastRate=-1;
    int lastMinute=-1,lastWeather=-1,lastSeason=-1,lastAuto=-1,focusAt=-1;

    sealed class Choice
    {
        public UI.Button button;
        public UI.Text label;
        public UI.RawImage icon;
    }

    public void Setup(Walk walk, CampusClimate climate)
    {
        this.walk=walk;this.climate=climate;
        if(canvas)return;
        guide=walk.GetComponent<Guide>();
        body=guide&&guide.BodyFace?guide.BodyFace:Face("Microsoft YaHei UI","Microsoft YaHei","DengXian","SimHei","Noto Sans CJK SC","SimSun");
        display=guide&&guide.DisplayFace?guide.DisplayFace:Face("KaiTi","STKaiti","Kaiti SC","SimSun","Microsoft YaHei");
        numbers=guide&&guide.NumberFace?guide.NumberFace:Face("Georgia","Times New Roman","Microsoft YaHei");
        var root=new GameObject("LumingClimate",typeof(RectTransform),typeof(Canvas),typeof(UI.CanvasScaler),typeof(UI.GraphicRaycaster));
        canvas=root.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=82;
        var scale=root.GetComponent<UI.CanvasScaler>();
        scale.uiScaleMode=UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new Vector2(1280,720);
        scale.screenMatchMode=UI.CanvasScaler.ScreenMatchMode.Expand;
        raycaster=root.GetComponent<UI.GraphicRaycaster>();
        raycaster.enabled=false;

        // Keep the Canvas active for the project's screenshot visibility switch.
        sheet=Box(root.transform,"ClimateSheet",0,0,Width,Height);
        sheet.anchorMin=sheet.anchorMax=sheet.pivot=MidLeft;
        sheet.anchoredPosition=new Vector2(Left,0);
        opacity=sheet.gameObject.AddComponent<CanvasGroup>();
        sheet.gameObject.SetActive(false);
        Bar(sheet,3,5,Width,Height,C(0x031B17,65));
        Bar(sheet,0,0,Width,Height,Paper);
        Bar(sheet,0,0,Width,204,Pine);
        Bar(sheet,0,0,Width,3,Gold);
        Bar(sheet,0,484,Width,Height-484,Pine);
        icons=DrawWeather();
        sky=DrawDay();
        BuildTime();
        BuildConditions();
        BuildCommands();
    }

    public void Show(bool show)
    {
        if(!canvas||show==Visible)return;
        if(show&&(!canvas.isActiveAndEnabled||!walk||!climate))return;
        Visible=show;
        raycaster.enabled=show;
        focusAt=-1;
        if(!show)
        {
            input.DeactivateInputField();
            var e=EventSystem.current;
            if(e&&e.currentSelectedGameObject&&e.currentSelectedGameObject.transform.IsChildOf(sheet))
                e.SetSelectedGameObject(null);
            sheet.gameObject.SetActive(false);
            return;
        }
        if(!guide)guide=walk.GetComponent<Guide>();
        if(guide)guide.DismissCaption();
        if(!EventSystem.current&&!FindObjectOfType<EventSystem>())
            ownEvents=new GameObject("ClimateInputSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        if(EventSystem.current)EventSystem.current.SetSelectedGameObject(null);
        sheet.gameObject.SetActive(true);
        opened=Time.unscaledTime;opacity.alpha=0;
        sheet.anchoredPosition=new Vector2(6,0);
        input.SetTextWithoutNotify("");
        clearAt=0;feedback.text=Hint;feedback.color=Pale;
        lastMinute=lastWeather=lastSeason=lastAuto=-1;lastRate=-1;
        Refresh();
        focusAt=Time.frameCount+1;
    }

    UI.Text Text(Transform parent,string value,float x,float y,float width,float height,int size,Color colour,
                 TextAnchor anchor=TextAnchor.MiddleLeft,Font face=null)
    {
        var t=Box(parent,"Label",x,y,width,height).gameObject.AddComponent<UI.Text>();
        t.font=face?face:body;t.fontSize=size;t.alignment=anchor;t.raycastTarget=false;
        t.supportRichText=false;t.horizontalOverflow=HorizontalWrapMode.Overflow;
        t.verticalOverflow=VerticalWrapMode.Overflow;t.color=colour;t.text=value;
        return t;
    }
    UI.Button Command(string name,string label,float x,float y,float w,float h,UnityAction action,bool bright=false)
    {
        var b=Button(sheet,name,x,y,w,h,action);
        if(bright)Tint(b,Gold,C(0xF5D69B),C(0xCAA86E));
        else Tint(b,JadeDark,JadeHover,C(0x0A322D));
        Text(b.transform,label,0,0,w,h,15,bright?Ink:Paper,TextAnchor.MiddleCenter);
        return b;
    }
    void BuildTime()
    {
        Text(sheet,"时间与天气",Left-1,11,240,37,26,Paper,TextAnchor.MiddleLeft,display);
        Command("ClimateClose","关闭   Esc",290,14,102,32,()=>walk.TogglePanel());
        clock=Text(sheet,"",Left-1,46,191,52,43,Gold,TextAnchor.MiddleLeft,numbers);
        summary=Text(sheet,"",200,60,192,32,17,Paper,TextAnchor.MiddleRight);

        timer=Slider("ClimateTime",Left,95,Content,true);
        timer.minValue=0;timer.maxValue=1439f/60f;
        timer.onValueChanged.AddListener(v=>SetClock(Mathf.RoundToInt(v*60)));
        for(int i=0;i<5;i++)
        {
            float x=Left+10+i*87;
            Bar(sheet,x,118,1,4,DarkRule);
            Text(sheet,(6*i).ToString("00"),x-14,123,28,18,13,Pale,TextAnchor.MiddleCenter);
        }
        moments=Choices("Moment",MomentNames,151,36,i=>SetClock(Minutes[i]));
    }
    void BuildConditions()
    {
        Text(sheet,"天气",Left,214,160,28,17,Ink);
        weather=Choices("Weather",WeatherNames,245,57,i=>{climate.SetWeather(i);Refresh();},true);
        Text(sheet,"季节",Left,309,160,28,17,Ink);
        seasons=Choices("Season",SeasonNames,340,37,i=>{climate.SetSeason(i);Refresh();});
        Bar(sheet,Left,391,Content,1,Rule);

        autoButton=Button(sheet,"ClimateAuto",Left,404,142,33,()=>{
            climate.SetAuto(!climate.Auto);Refresh();
        });
        autoText=Text(autoButton.transform,"",0,0,142,33,15,Ink,TextAnchor.MiddleCenter);
        speed=Text(sheet,"",172,404,220,33,15,Moss,TextAnchor.MiddleRight);
        var less=Command("ClimateSlower","−",Left,442,36,32,()=>ChangeRate(-.25f));
        var more=Command("ClimateFaster","+",356,442,36,32,()=>ChangeRate(.25f));
        foreach(var b in new[]{less,more})
        {
            Tint(b,Wash,Jade,C(0xC7D8CA));
            var t=b.GetComponentInChildren<UI.Text>(true);t.color=Ink;t.fontSize=20;
        }
        rate=Slider("ClimateRate",66,442,284,false);
        rate.minValue=.25f;rate.maxValue=60;
        rate.onValueChanged.AddListener(v=>SetSpeed(v));
    }
    Choice[] Choices(string prefix,string[] names,float y,float h,Action<int> action,bool icon=false)
    {
        int count=names.Length;
        var group=new Choice[count];
        const float gap=5;
        float width=(Content-gap*(count-1))/count;
        for(int i=0;i<count;i++)
        {
            int index=i;
            var b=Button(sheet,prefix+i,Left+i*(width+gap),y,width,h,()=>action(index));
            var item=group[i]=new Choice{button=b};
            item.label=Text(b.transform,names[i],0,icon?29:0,width,icon?24:h,16,Ink,TextAnchor.MiddleCenter);
            if(!icon)continue;
            item.icon=Box(b.transform,"Symbol",(width-24)*.5f,5,24,24).gameObject.AddComponent<UI.RawImage>();
            item.icon.raycastTarget=false;item.icon.texture=icons;
            item.icon.uvRect=new Rect(i/5f,0,.2f,1);
        }
        return group;
    }
    static void Select(Choice[] choices,int active,bool dark=false)
    {
        for(int i=0;i<choices.Length;i++)
        {
            Choice c=choices[i];bool selected=i==active;
            if(dark)
            {
                if(selected)Tint(c.button,Gold,C(0xF3D59D),C(0xCAA86E));
                else Tint(c.button,JadeDark,JadeHover,C(0x0A322D));
                c.label.color=selected?Ink:Paper;
            }
            else
            {
                if(selected)Tint(c.button,Active,JadeHover,Pine);
                else Tint(c.button,Wash,C(0xD4E3D8),C(0xBED7C8));
                c.label.color=selected?Paper:Ink;
                if(c.icon)c.icon.color=selected?Gold:Moss;
            }
        }
    }

    UI.Slider Slider(string name,float x,float y,float w,bool time)
    {
        var root=Box(sheet,name,x,y,w,32);
        Paint(root,Color.clear,true);
        var slider=root.gameObject.AddComponent<UI.Slider>();
        var track=Box(root,"Track",10,time?12:14,w-20,time?8:4);
        if(time)
        {
            var gradient=track.gameObject.AddComponent<UI.RawImage>();
            gradient.texture=sky;gradient.raycastTarget=false;
        }
        else
        {
            Paint(track,C(0xC9CFC1));
            var fill=Bar(track,0,0,0,0,C(0x497869));
            fill.pivot=Vector2.zero;
            slider.fillRect=fill;
        }
        var rail=Box(root,"Rail",10,7,w-20,18);
        var thumb=Box(rail,"Thumb",0,0,16,0);
        thumb.pivot=Vector2.one*.5f;
        var image=Paint(thumb,Color.white);
        slider.targetGraphic=image;slider.handleRect=thumb;
        var colors=slider.colors;
        colors.normalColor=time?Paper:Pine;
        colors.highlightedColor=colors.selectedColor=time?Gold:C(0x38665A);
        colors.pressedColor=time?C(0xFAD390):C(0x092B26);
        colors.fadeDuration=.1f;slider.colors=colors;
        Bar(thumb,7,4,2,10,time?Ink:Gold);
        return slider;
    }
    void SetClock(int minute)
    {
        if(!Visible)return;
        if(climate.Auto)climate.SetAuto(false);
        climate.SetTime(Mathf.Clamp(minute,0,1439)/60f);
        Refresh();
    }
    void ChangeRate(float delta){SetSpeed(climate.Rate+delta);}
    void SetSpeed(float value)
    {
        if(!Visible)return;
        climate.SetRate(Mathf.Clamp(Mathf.Round(value*4f)*.25f,.25f,60f));
        Refresh();
    }
    internal static int MinuteOfDay(float hour)
    {
        return Mathf.Clamp(Mathf.FloorToInt(Mathf.Repeat(hour,24)*60f+.0001f),0,1439);
    }
    internal static string TimeLabel(int minute)
    {
        return (minute/60).ToString("00")+":"+(minute%60).ToString("00");
    }
    void Refresh()
    {
        int minute=MinuteOfDay(climate.Hour);
        int w=Mathf.Clamp(climate.Weather,0,4),s=Mathf.Clamp(climate.Season,0,3);
        Minutes[2]=climate.GoldenMinute;
        if(minute!=lastMinute||s!=lastSeason)
        {
            clock.text=TimeLabel(minute);
            int i=Array.IndexOf(Minutes,minute);
            if(s!=lastSeason||lastMinute<0||i!=Array.IndexOf(Minutes,lastMinute))Select(moments,i,true);
            lastMinute=minute;
        }
        timer.SetValueWithoutNotify(minute/60f);
        if(lastWeather!=w||lastSeason!=s)
        {
            summary.text="鹿鸣路    /    "+SeasonNames[s]+"  ·  "+WeatherNames[w];
            if(lastWeather!=w)Select(weather,w);
            if(lastSeason!=s)Select(seasons,s);
            lastWeather=w;lastSeason=s;
        }
        int run=climate.Auto?1:0;
        if(lastAuto!=run)
        {
            if(climate.Auto)Tint(autoButton,Active,JadeHover,Pine);
            else Tint(autoButton,Wash,C(0xD4E3D8),C(0xBED7C8));
            autoText.color=climate.Auto?Paper:Ink;
            autoText.text=climate.Auto?"自动走时    开":"自动走时    关";
            lastAuto=run;
        }
        rate.SetValueWithoutNotify(climate.Rate);
        if(!Mathf.Approximately(lastRate,climate.Rate))
        {
            speed.text="每秒走 "+climate.Rate.ToString("0.##",CultureInfo.InvariantCulture)+" 分钟";
            lastRate=climate.Rate;
        }
    }

    void BuildCommands()
    {
        Text(sheet,"控制台",Left,493,156,32,19,Paper);
        Command("ClimateReset","恢复默认",286,493,106,31,()=>{
            climate.ResetDefaults();Refresh();
            Feedback("已恢复默认环境。");
        });
        var field=Box(sheet,"ClimateInput",Left,533,282,40);
        var background=Paint(field,Color.white,true);
        var prompt=Text(field,"输入命令，回车执行",11,2,260,36,15,Moss);
        var typed=Text(field,"",11,2,260,36,16,Ink);
        input=field.gameObject.AddComponent<UI.InputField>();
        input.targetGraphic=background;
        input.textComponent=typed;
        input.placeholder=prompt;
        input.contentType=UI.InputField.ContentType.Standard;
        input.lineType=UI.InputField.LineType.SingleLine;
        input.characterLimit=96;
        input.customCaretColor=true;input.caretColor=Ink;input.caretWidth=2;
        input.selectionColor=C(0xC49B52,102);
        var c=input.colors;
        c.normalColor=Paper;c.highlightedColor=c.selectedColor=Color.white;c.pressedColor=Jade;
        c.fadeDuration=.12f;input.colors=c;
        // onEndEdit also fires for a click on a slider or when the panel closes.
        // uGUI's submit event handles Return, keypad Enter and Chinese IME composition.
        input.onSubmit.AddListener(Submit);
        Command("ClimateRun","执行",314,533,78,40,()=>Submit(input.text),true);
        float[] widths={101,116,78,55};
        float x=Left;
        for(int i=0;i<Examples.Length;i++)
        {
            string sample=Examples[i];
            Command("ClimateExample"+i,sample,x,582,widths[i],30,()=>{
                input.SetTextWithoutNotify(sample);
                focusAt=Time.frameCount;
            });
            x+=widths[i]+6;
        }
        feedback=Text(sheet,"",Left,617,Content,45,15,Pale);
        feedback.horizontalOverflow=HorizontalWrapMode.Wrap;
        feedback.verticalOverflow=VerticalWrapMode.Truncate;
        feedback.resizeTextForBestFit=true;
        feedback.resizeTextMinSize=13;feedback.resizeTextMaxSize=15;
    }
    const string Hint="点击示例填入命令，按回车执行。";
    float clearAt;
    void Feedback(string message)
    {
        feedback.text=message;
        feedback.color=Gold;
        clearAt=Time.unscaledTime+10;
    }
    void Submit(string command)
    {
        if(!Visible||!string.IsNullOrEmpty(Input.compositionString))return;
        command=(command??"").Replace('　',' ').Trim();
        string reply=climate.Execute(command);
        Feedback(reply);
        input.SetTextWithoutNotify("");
        Refresh();
        focusAt=Time.frameCount+1;
    }
    void Update()
    {
        if(!Visible)return;
        if(!canvas||!canvas.isActiveAndEnabled||!climate||!walk)
        {
            Show(false);
            return;
        }
        if(opacity.alpha<1)
        {
            float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-opened)/.18f);
            opacity.alpha=t;sheet.anchoredPosition=new Vector2(Left-18*(1-t),0);
        }
        if(clearAt>0&&Time.unscaledTime>=clearAt)
        {
            clearAt=0;feedback.text=Hint;feedback.color=Pale;
        }
        if(focusAt>=0&&Time.frameCount>=focusAt)
        {
            focusAt=-1;
            if(!Input.GetMouseButtonDown(0)&&EventSystem.current)
            {
                EventSystem.current.SetSelectedGameObject(input.gameObject);
                input.ActivateInputField();
            }
        }
        Refresh();
    }
    void OnDisable(){if(Visible)Show(false);}
    void OnDestroy()
    {
        if(canvas)Destroy(canvas.gameObject);
        if(ownEvents)Destroy(ownEvents);
        if(icons)Destroy(icons);
        if(sky)Destroy(sky);
    }

    // One static texture for the five ink outlines. No external sprites, material or emoji font.
    static Texture2D DrawWeather()
    {
        const int stride=96,count=5,scale=4;
        var pixels=new Color32[stride*count*stride];
        int slot=0;
        void Stroke(float x,float y,float u,float v,float width=1.55f, bool clear=false)
        {
            float dx=u-x,dy=v-y,den=Mathf.Max(.0001f,dx*dx+dy*dy);
            int left=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(x,u)-width)*scale));
            int right=Mathf.Min(stride-1,Mathf.CeilToInt((Mathf.Max(x,u)+width)*scale));
            int top=Mathf.Max(0,Mathf.FloorToInt((Mathf.Min(y,v)-width)*scale));
            int bottom=Mathf.Min(stride-1,Mathf.CeilToInt((Mathf.Max(y,v)+width)*scale));
            for(int j=top;j<=bottom;j++)
            for(int i=left;i<=right;i++)
            {
                float px=(i+.5f)/scale-x,py=(j+.5f)/scale-y;
                float f=Mathf.Clamp01((px*dx+py*dy)/den);
                px-=f*dx;py-=f*dy;
                float alpha=Mathf.Clamp01(.5f+(.5f*width-Mathf.Sqrt(px*px+py*py))*scale);
                int id=slot*stride+i+(stride-1-j)*stride*count;
                float old=pixels[id].a/255f;
                float value=clear?old*(1-alpha):Mathf.Max(old,alpha);
                pixels[id]=new Color32(255,255,255,(byte)Mathf.RoundToInt(255*value));
            }
        }
        void Disc(float x,float y,float radius,bool cut=false){Stroke(x,y,x,y,2*radius,cut);}
        void Cloud(float offset)
        {
            for(int i=0;i<2;i++)
            {
                bool cut=i==1;
                float pad=cut?1.65f:0;
                Disc(7,12+offset,4.65f-pad,cut);
                Disc(11.5f,10+offset,6.6f-pad,cut);
                Disc(17.5f,12.3f+offset,4.35f-pad,cut);
                Stroke(7,12.35f+offset,17.5f,12.35f+offset,8.6f-2*pad,cut);
            }
        }
        Disc(12,12,5.7f);Disc(12,12,4.1f,true);
        for(int i=0;i<8;i++)
        {
            float dx=Mathf.Cos(i*Mathf.PI/4),dy=Mathf.Sin(i*Mathf.PI/4);
            Stroke(12+dx*7.8f,12+dy*7.8f,12+dx*10.3f,12+dy*10.3f);
        }
        slot=1;Cloud(1.4f);
        slot=2;
        Stroke(4,5.5f,14,5.5f);Stroke(17,5.5f,20,5.5f);
        Stroke(2,9.8f,9,9.8f);Stroke(12,9.8f,22,9.8f);
        Stroke(4,14.1f,20,14.1f);
        Stroke(3,18.4f,11,18.4f);Stroke(14,18.4f,18,18.4f);
        slot=3;Cloud(-1.6f);
        for(int i=0;i<3;i++)Stroke(8+5*i,17.5f,6+5*i,21.3f);
        slot=4;
        for(int i=0;i<6;i++)
        {
            float a=i*Mathf.PI/3,dx=Mathf.Sin(a),dy=Mathf.Cos(a);
            Stroke(12,12,12+dx*10,12+dy*10);
            for(int j=-1;j<=1;j+=2)
                Stroke(12+dx*5.5f,12+dy*5.5f,12+dx*8+dy*3*j,12+dy*8-dx*3*j);
        }
        var atlas=new Texture2D(stride*count,stride,TextureFormat.RGBA32,true);
        atlas.name="Weather glyphs";atlas.wrapMode=TextureWrapMode.Clamp;
        atlas.SetPixels32(pixels);atlas.Apply(true,true);
        return atlas;
    }
    static Texture2D DrawDay()
    {
        var strip=new Texture2D(256,1,TextureFormat.RGBA32,false);
        strip.name="Hours of daylight";strip.wrapMode=TextureWrapMode.Clamp;
        var stops=new[]{C(0x486580),C(0x6882A0),C(0xE0B073),C(0xACD0CD),
                        C(0xC5DDE0),C(0xACD0CD),C(0xE9A36D),C(0x6F7896),C(0x486580)};
        for(int i=0;i<256;i++)
        {
            float t=i*8/255f;
            int k=Mathf.Min(7,(int)t);
            strip.SetPixel(i,0,Color.Lerp(stops[k],stops[k+1],Mathf.SmoothStep(0,1,t-k)));
        }
        strip.Apply(false,true);
        return strip;
    }
}
