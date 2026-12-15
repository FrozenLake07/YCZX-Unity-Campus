using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UI = UnityEngine.UI;
using UnityEngine.Events;

/// <summary>Campus guide. Walk owns the cursor, pause state, gameplay and hotkeys.</summary>
public class Guide : MonoBehaviour
{
    internal static readonly Color Paper = C(0xF8F4E8), Pine = C(0x143D37), Ink = C(0x173E38);
    internal static readonly Color Moss = C(0x506961), Gold = C(0xE3C48A), Ochre = C(0x82652E);
    internal static readonly Color Jade = C(0xDDE8DC), Pale = C(0xB9CDC3), Rule = C(0xD8D7C8);
    internal static readonly Color DarkRule = C(0x3A5E55), Seal = C(0xA54B33);
    static readonly Vector2 TopLeft = new Vector2(0,1);
    internal static Color C(int rgb, int alpha=255)
    {
        return new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)alpha);
    }
    Walk walk;
    CampusClimate climate;
    int minute = -1;
    Canvas canvas;
    UI.GraphicRaycaster raycaster;
    GameObject ownEvents;
    RectTransform panel, pauseLayer, hint, hintText, confirm, quit;
    CanvasGroup fade, arriveAlpha;
    Font body, display, numbers;
    internal Font BodyFace => body;
    internal Font DisplayFace => display;
    internal Font NumberFace => numbers;
    Texture2D sketch, vignette;
    UI.Text location, byline, controls;
    UI.Text[] settingStates;
    UI.Button[] stops, qualities;
    UI.Text[] stopNames, stopIds, qualityNames, qualityKeys;
    RectTransform[] selected;
    float start, opened;
    bool visible, entered;
    UI.Text pageLabel;
    const int PageSize=12;
    int pageIndex;
    public int PageIndex => pageIndex;
    public void NextPage()
    {
        pageIndex=(pageIndex+1)%((walk.Locations.Length+PageSize-1)/PageSize);
        Refresh();
    }
    int displayed = -1;
    const float SheetWidth=1120, SheetHeight=604;

    public void Setup(Walk owner)
    {
        walk=owner;
        if(canvas!=null) return;
        body=Face("Microsoft YaHei UI","Microsoft YaHei","DengXian","SimHei","Noto Sans CJK SC","SimSun");
        display=Face("KaiTi","STKaiti","Kaiti SC","SimSun","Microsoft YaHei");
        numbers=Face("Georgia","Times New Roman","Microsoft YaHei");
        var root=new GameObject("LumingGuide",typeof(RectTransform),typeof(Canvas),typeof(UI.CanvasScaler),typeof(UI.GraphicRaycaster));
        canvas=root.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=81;
        var scale=root.GetComponent<UI.CanvasScaler>();
        scale.uiScaleMode=UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new Vector2(1280,720);
        scale.screenMatchMode=UI.CanvasScaler.ScreenMatchMode.Expand;
        raycaster=root.GetComponent<UI.GraphicRaycaster>();
        raycaster.enabled=false;
        EnsureEvents();
        MakeCaption((RectTransform)root.transform);
        MakeBook((RectTransform)root.transform);
        pauseLayer.gameObject.SetActive(false);
        hint.gameObject.SetActive(false);
    }

    internal static Font Face(params string[] names)
    {
        var font=Font.CreateDynamicFontFromOSFont(names,32);
        return font!=null?font:Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
    void EnsureEvents()
    {
        var events=EventSystem.current;
        if(!events) events=FindObjectOfType<EventSystem>();
        if(!events)
        {
            ownEvents=new GameObject("LumingInput",typeof(EventSystem),typeof(StandaloneInputModule));
        }
        else if(!events.GetComponent<BaseInputModule>()) events.gameObject.AddComponent<StandaloneInputModule>();
    }
    internal static RectTransform Box(Transform parent,string name,float x,float y,float w,float h)
    {
        var rt=(RectTransform)new GameObject(name,typeof(RectTransform)).transform;
        rt.SetParent(parent,false);
        rt.anchorMin=rt.anchorMax=rt.pivot=TopLeft;
        rt.sizeDelta=new Vector2(w,h);
        rt.anchoredPosition=new Vector2(x,-y);
        return rt;
    }
    static RectTransform Stretch(Transform parent,string name)
    {
        var rt=Box(parent,name,0,0,0,0);
        rt.anchorMin=Vector2.zero;rt.anchorMax=Vector2.one;
        rt.offsetMin=rt.offsetMax=Vector2.zero;
        return rt;
    }
    internal static UI.Image Paint(RectTransform rt,Color color,bool raycast=false)
    {
        var g=rt.gameObject.AddComponent<UI.Image>();
        g.color=color;g.raycastTarget=raycast;
        return g;
    }
    internal static RectTransform Bar(Transform parent,float x,float y,float w,float h,Color col)
    {
        var rt=Box(parent,"Ink",x,y,w,h);Paint(rt,col);return rt;
    }
    static void Art(RectTransform rt,Texture2D image)
    {
        var g=rt.gameObject.AddComponent<UI.RawImage>();
        g.texture=image;g.raycastTarget=false;
    }
    UI.Text Label(Transform parent,string txt,float x,float y,float w,float h,int size,Color c,
                  TextAnchor a=TextAnchor.MiddleLeft,Font face=null)
    {
        var t=Box(parent,"Label",x,y,w,h).gameObject.AddComponent<UI.Text>();
        t.raycastTarget=false;t.font=face?face:body;t.color=c;t.fontSize=size;
        t.supportRichText=false;t.alignment=a;
        t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;
        t.text=txt;
        return t;
    }
    internal static void Tint(UI.Button b,Color normal,Color hover,Color press)
    {
        var colors=b.colors;
        colors.normalColor=normal;colors.highlightedColor=hover;
        colors.selectedColor=Color.Lerp(normal,hover,.65f);
        colors.pressedColor=press;colors.disabledColor=normal*.65f;
        colors.fadeDuration=.115f;colors.colorMultiplier=1;
        b.colors=colors;
    }
    internal static UI.Button Button(Transform parent,string name,float x,float y,float w,float h,UnityAction onClick)
    {
        var rt=Box(parent,name,x,y,w,h);
        var bg=Paint(rt,Color.white,true);
        var b=rt.gameObject.AddComponent<UI.Button>();b.targetGraphic=bg;
        b.onClick.AddListener(onClick);
        Tint(b,Pine,C(0x26564B),C(0x092C29));
        return b;
    }
    static void Chevron(Transform parent,float x,float y,Color c)
    {
        for(int e=-1;e<=1;e+=2)
        {
            var rt=Bar(parent,x,y+e*3,8,1.45f,c);
            rt.pivot=new Vector2(.5f,.5f);
            rt.localRotation=Quaternion.Euler(0,0,e*45);
        }
    }
    void MakeBook(RectTransform root)
    {
        pauseLayer=Stretch(root,"CampusGuide");
        fade=pauseLayer.gameObject.AddComponent<CanvasGroup>();
        Paint(pauseLayer,C(0x061E1D,148),true);
        panel=Box(pauseLayer,"GuideSpread",0,0,SheetWidth,SheetHeight);
        panel.anchorMin=panel.anchorMax=panel.pivot=Vector2.one*.5f;
        panel.anchoredPosition=Vector2.zero;
        Bar(panel,0,9,SheetWidth,SheetHeight,C(0x001411,64));
        Bar(panel,0,0,752,SheetHeight,Paper);
        var page=Bar(panel,752,0,368,SheetHeight,Pine);
        Bar(page,0,0,1,SheetHeight,C(0x0B2F2A));
        Bar(panel,0,0,752,3,C(0xC5A775));

        sketch=PaintLake();
        Art(Box(panel,"XuandePavilion",315,8,406,110),sketch);
        Label(panel,"鹿鸣路",38,12,192,70,52,Ink,TextAnchor.MiddleLeft,display);
        var seal=Bar(panel,216,28,22,40,Seal);
        Label(seal,"盐",0,1,22,19,16,Paper,TextAnchor.MiddleCenter,display);
        Label(seal,"中",0,19,22,19,16,Paper,TextAnchor.MiddleCenter,display);
        Label(panel,"江苏省盐城中学",44,75,280,24,16,Moss);
        Bar(panel,40,119,672,1,Rule);
        Label(panel,"校园导览",42,132,168,36,25,Ink,TextAnchor.MiddleLeft,display);
        var environment=Button(panel,"OpenClimate",230,132,196,36,()=>walk.TogglePanel());
        Label(environment.transform,"时间与天气",16,0,123,36,16,Paper);
        Label(environment.transform,"F6",143,0,37,36,15,Gold,TextAnchor.MiddleRight);
        var mode=Button(panel,"NextPage",438,132,274,36,NextPage);
        Tint(mode,C(0xE8E8DB),Jade,C(0xC6DDCC));
        pageLabel=Label(mode.transform,"",0,0,274,36,15,Pine,TextAnchor.MiddleCenter);

        stops=new UI.Button[walk.Locations.Length];selected=new RectTransform[stops.Length];
        stopNames=new UI.Text[stops.Length];stopIds=new UI.Text[stops.Length];
        int rows=PageSize/2;
        float step=306f/Mathf.Max(1,rows);
        for(int i=0;i<stops.Length;i++)
        {
            int index=i;float x=40+350*((i%PageSize)/rows);float y=177+step*(i%rows);
            var b=Button(panel,"Stop"+(i+1),x,y,322,step-3,()=>Visit(index));
            stops[i]=b;var row=b.transform;
            if(i<PageSize) Bar(panel,x,y+step-2,322,1,Rule);
            selected[i]=Bar(row,0,5,3,step-13,Ochre);
            stopIds[i]=Label(row,(i+1).ToString("00"),15,0,41,step-3,17,Ochre,TextAnchor.MiddleLeft,numbers);
            stopNames[i]=Label(row,StopTitle(i),60,0,213,step-3,19,Ink);
            string room=RoomId(i);
            if(room.Length>0) Label(row,room,205,0,75,step-3,16,Moss,TextAnchor.MiddleRight);
            Chevron(row,302,(step-3)*.5f,Moss);
        }

        var legend=Box(panel,"Controls",42,503,671,85);
        Help(legend,0,0,"W A S D","移动",76);
        Help(legend,187,0,"鼠标","环顾",54);
        Help(legend,343,0,"Shift","加速",59);
        Help(legend,497,0,"空格","跳跃",58);
        Help(legend,0,38,"Q / E","飞行升降",76);
        Help(legend,187,38,"滚轮","变焦",54);
        Help(legend,343,38,"F8","帧率",59);
        Help(legend,497,38,"F11","全屏",58);

        Label(page,"漫游设置",34,26,242,48,28,Paper,TextAnchor.MiddleLeft,display);
        Label(page,"Tab",247,29,85,43,15,Gold,TextAnchor.MiddleRight);
        Bar(page,36,88,296,1,DarkRule);
        Label(page,"画面品质",36,101,160,36,16,Pale);
        qualities=new UI.Button[3];qualityNames=new UI.Text[3];qualityKeys=new UI.Text[3];
        var tiers=new[]{"节能","均衡","电影"};
        for(int i=0;i<3;i++)
        {
            int tier=i;
            var b=Button(page,"Quality"+i,36+100*i,146,96,57,()=>{walk.SetQuality(tier);Refresh();});
            qualities[i]=b;
            qualityNames[i]=Label(b.transform,tiers[i],0,3,96,30,17,Paper,TextAnchor.MiddleCenter);
            qualityKeys[i]=Label(b.transform,"F"+(i+1),0,30,96,21,13,Pale,TextAnchor.MiddleCenter);
        }
        settingStates=new UI.Text[3];
        Setting(page,0,"晨昏切换","T",()=>walk.ToggleSun());
        Setting(page,1,"漫游方式","F",()=>walk.ToggleFlight());
        Setting(page,2,"声音","M",()=>walk.ToggleMute());
        var back=Button(page,"Return",36,387,296,45,()=>Visit(walk.Index));
        Label(back.transform,"回到本站",4,0,159,45,16,Pale);
        Label(back.transform,"R",231,0,57,45,15,Gold,TextAnchor.MiddleRight);
        var go=Button(page,"Continue",36,453,296,56,Resume);
        Tint(go,Gold,C(0xF7DAA2),C(0xC4A065));
        Label(go.transform,"继续漫游",19,0,177,56,20,Pine);
        Label(go.transform,"Esc",192,0,83,56,15,Pine,TextAnchor.MiddleRight);
        var close=Button(page,"Quit",36,521,296,52,()=>AskExit(true));
        quit=(RectTransform)close.transform;
        Label(quit,"退出漫游",0,0,296,52,16,Pale,TextAnchor.MiddleCenter);
        confirm=Box(page,"ConfirmQuit",36,521,296,52);
        Label(confirm,"确定退出？",0,0,107,52,16,Paper);
        var cancel=Button(confirm,"Cancel",121,3,79,46,()=>AskExit(false));
        Tint(cancel,DarkRule,C(0x4D7266),Pine);
        Label(cancel.transform,"取消",0,0,79,46,16,Paper,TextAnchor.MiddleCenter);
        var leave=Button(confirm,"Leave",211,3,85,46,()=>Application.Quit());
        Tint(leave,C(0x874333),C(0xA85036),C(0x723224));
        Label(leave.transform,"退出",0,0,85,46,16,Paper,TextAnchor.MiddleCenter);
        AskExit(false);
    }
    void Help(Transform p,float x,float y,string key,string action,float width)
    {
        Bar(p,x,y,width,28,C(0xEBE8DC));
        Label(p,key,x,y,width,28,14,Ink,TextAnchor.MiddleCenter);
        Label(p,action,x+width+11,y,98,28,15,Moss);
    }
    void Setting(RectTransform p,int i,string name,string key,UnityAction toggle)
    {
        int y=218+i*55;
        var b=Button(p,"Toggle"+i,36,y,296,53,()=>{toggle();Refresh();});
        Label(b.transform,name,4,0,122,53,17,Paper);
        Label(b.transform,key,231,0,57,53,15,Gold,TextAnchor.MiddleRight);
        Bar(b.transform,252,18,1,17,DarkRule);
        settingStates[i]=Label(b.transform,"",129,0,105,53,17,Gold,TextAnchor.MiddleRight);
        Bar(p,36,y+54,296,1,DarkRule);
    }

    string StopTitle(int i)
    {
        string name=walk.Locations[i];
        if(name=="高一一班"||name=="高二一班"||name=="高三一班")
            return name.Substring(0,2)+"（1）班";
        return name;
    }
    string RoomId(int i)
    {
        switch(walk.Locations[i])
        {
            case "高一一班": return "A510";
            case "高二一班": return "B311";
            case "高三一班": return "B511";
            case "灰桌教室": return "A305";
            case "教师办公室": return "B507";
              case "A 楼教师办公室": return "A507";
            default: return "";
        }
    }
    void Visit(int index)
    {
        if(index<0||index>=walk.Locations.Length) return;
        walk.JumpTo(index);
        Resume();
    }
    void Resume()
    {
        if(walk.Paused) walk.Pause(false);
        if(visible) Show(false);
    }
    void AskExit(bool ask)
    {
        quit.gameObject.SetActive(!ask);
        confirm.gameObject.SetActive(ask);
    }
    int State()
    {
        return ((walk.Index+1)<<10)|(pageIndex<<6)|(walk.Quality<<3)|(walk.Sunset?1:0)|(walk.Flying?2:0)|(walk.Muted?4:0);
    }
    void Refresh()
    {
        displayed=State();
        string set=pageIndex==0?"校园漫游":pageIndex==1?"楼内与连廊":pageIndex==2?"园林与场馆":"行政楼与教学区";
        pageLabel.text=set+"     "+(pageIndex+1)+" / 4     下一页  F4";
        for(int i=0;i<stops.Length;i++)
        {
            stops[i].gameObject.SetActive(i/PageSize==pageIndex);
            if(i/PageSize!=pageIndex)continue;
            bool here=i==walk.Index;
            selected[i].gameObject.SetActive(here);
            Tint(stops[i],here?Jade:Paper,here?C(0xC6DDCC):C(0xECEAD9),C(0xCBD8C9));
            stopNames[i].color=here?Pine:Ink;
            stopIds[i].color=here?Ink:Ochre;
        }
        for(int i=0;i<qualities.Length;i++)
        {
            bool active=i==walk.Quality;
            if(active)Tint(qualities[i],Gold,C(0xF3D59D),C(0xC29F61));
            else Tint(qualities[i],C(0x245047),C(0x39665B),C(0x0D302B));
            qualityNames[i].color=active?Pine:Paper;
            qualityKeys[i].color=active?Pine:Pale;
        }
        RefreshTime();
        settingStates[1].text=walk.Flying?"飞行":"步行";
        settingStates[2].text=walk.Muted?"静音":"开启";
    }
    void RefreshTime()
    {
        if(!climate){settingStates[0].text=walk.Sunset?"黄昏":"清晨";return;}
        int m=ClimatePanel.MinuteOfDay(climate.Hour);
        if(m==minute) return;
        minute=m;
        settingStates[0].text=ClimatePanel.TimeLabel(m);
    }
    internal void DismissCaption()
    {
        entered=false;
        if(hint)hint.gameObject.SetActive(false);
    }
    public void Show(bool show)
    {
        if(!canvas) return;
        if(visible==show) return;
        visible=show;
        raycaster.enabled=show;
        if(show)
        {
            EnsureEvents();
            climate=walk.GetComponent<CampusClimate>();
            minute=-1;pageIndex=walk.Index/PageSize;
            DismissCaption();
            AskExit(false);
            pauseLayer.gameObject.SetActive(true);
            fade.alpha=0;opened=Time.unscaledTime;
            Refresh();
        }
        else pauseLayer.gameObject.SetActive(false);
        if(EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
    }

    void MakeCaption(RectTransform root)
    {
        hint=Box(root,"Arrival",0,0,706,230);
        hint.anchorMin=hint.anchorMax=hint.pivot=Vector2.zero;
        hint.anchoredPosition=Vector2.zero;
        arriveAlpha=hint.gameObject.AddComponent<CanvasGroup>();
        arriveAlpha.blocksRaycasts=false;arriveAlpha.interactable=false;
        vignette=new Texture2D(128,48,TextureFormat.RGBA32,false);
        vignette.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<48;y++)
        for(int x=0;x<128;x++)
        {
            var c=C(0x031C18);
            c.a=.85f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(34,127,x)))*
                      (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,47,y)));
            vignette.SetPixel(x,y,c);
        }
        vignette.Apply(false,true);
        Art(Stretch(hint,"Shade"),vignette);
        hintText=Box(hint,"Calligraphy",42,69,624,139);
        Bar(hintText,3,15,33,2,Gold);
        byline=Label(hintText,"",49,0,549,31,15,Gold);
        location=Label(hintText,"",0,30,598,66,44,Paper,TextAnchor.MiddleLeft,display);
        controls=Label(hintText,"",3,96,600,32,16,Paper);
        foreach(var t in new[]{location,byline,controls})
        {
            var shadow=t.gameObject.AddComponent<UI.Shadow>();
            shadow.effectDistance=new Vector2(1.2f,-1.2f);
            shadow.effectColor=C(0x021512,190);
        }
    }
    public void Arrive()
    {
        if(!canvas || !walk || walk.Locations==null||walk.Locations.Length==0) return;
        int i=Mathf.Clamp(walk.Index,0,walk.Locations.Length-1);
        byline.text="鹿鸣路   /   江苏省盐城中学";
        string room=RoomId(i);
        if(room.Length>0) byline.text+="   /   "+room+(i>=6&&i<=8?"   ·   东首":"");
        location.text=StopTitle(i);
        controls.text=(room.Length>0 && room!="B507")?"G  推拉黑板      滚轮  变焦      Tab  导览      F6  时间与天气":"WASD  移动      鼠标  环顾      Tab  导览      F6  时间与天气";
        start=Time.unscaledTime;entered=true;
        arriveAlpha.alpha=0;
        hint.gameObject.SetActive(true);
    }
    void Update()
    {
        if(!walk || !canvas) return;
        if(visible)
        {
            if(displayed!=State()) Refresh();
            else if(climate) RefreshTime();
            if(fade.alpha<1)
            {
                float t=Mathf.SmoothStep(0,1,(Time.unscaledTime-opened)/.22f);
                fade.alpha=t;panel.anchoredPosition=new Vector2(0,-8*(1-t));
            }
            return;
        }
        if(!entered)return;
        float elapsed=Time.unscaledTime-start;
        if(elapsed>=5)
        {
            entered=false;hint.gameObject.SetActive(false);
            return;
        }
        float reveal=Mathf.SmoothStep(0,1,elapsed/.52f);
        arriveAlpha.alpha=reveal*(1-Mathf.SmoothStep(0,1,(elapsed-4.16f)/.84f));
        hintText.anchoredPosition=new Vector2(42-14*(1-reveal),-69);
    }
    void OnDestroy()
    {
        if(canvas)Destroy(canvas.gameObject);
        if(ownEvents)Destroy(ownEvents);
        if(vignette)Destroy(vignette);
        if(sketch)Destroy(sketch);
    }

    // One small, supersampled header illustration. All strokes are drawn once.
    static Texture2D PaintLake()
    {
        const int width=812,height=220;
        var pixels=new Color32[width*height];
        Color ink=C(0x25544B,218),reed=C(0x567E6C,164),sun=C(0xDAB56C,165),mist=C(0x6F917A,62);
        void Put(int x,int y,Color color,float strength)
        {
            if(x<0||x>=width||y<0||y>=height) return;
            int k=x+(height-1-y)*width;
            Color old=pixels[k];
            float a=color.a*Mathf.Clamp01(strength);
            if(a<=0)return;
            float total=a+(1-a)*old.a;
            var c=Color.Lerp(old,color,a/total);c.a=total;pixels[k]=c;
        }
        void Line(float x,float y,float u,float v,float w,Color c)
        {
            x*=2;y*=2;u*=2;v*=2;
            float a=u-x,b=v-y,m=Mathf.Max(.0001f,a*a+b*b);
            int loX=(int)(Mathf.Min(x,u)-w-1),hiX=(int)(Mathf.Max(x,u)+w+1);
            int loY=(int)(Mathf.Min(y,v)-w-1),hiY=(int)(Mathf.Max(y,v)+w+1);
            for(int j=loY;j<=hiY;j++)
            for(int i=loX;i<=hiX;i++)
            {
                float t=Mathf.Clamp01(((i-x)*a+(j-y)*b)/m);
                float dx=x+a*t-i,dy=y+b*t-j;
                Put(i,j,c,w+.49f-Mathf.Sqrt(dx*dx+dy*dy));
            }
        }
        void Curve(float x,float y,float mx,float my,float u,float v,float weight,Color c)
        {
            float px=x,py=y;
            for(int i=1;i<=18;i++)
            {
                float t=i/18f,r=1-t;
                float tx=r*r*x+2*r*t*mx+t*t*u,ty=r*r*y+2*r*t*my+t*t*v;
                Line(px,py,tx,ty,weight,c);px=tx;py=ty;
            }
        }
        var rng=new System.Random(109);
        Line(139,51,139,51,42,sun);
        // A hazy opposite bank, with reflections broken by the small waves.
        for(int i=0;i<55;i++)
        {
            int x=rng.Next(53,390),y=rng.Next(86,108);
            Line(x,y,Mathf.Min(401,x+rng.Next(3,31)),y,.59f,i%4==0?reed:mist);
        }
        for(int i=0;i<55;i++)
        {
            int x=rng.Next(81,376);
            float h=(float)rng.NextDouble()*(x>295?16:9);
            Line(x,85,x,85-h,rng.Next(2,7),mist);
        }
        Line(20,85,389,85,.7f,reed);
        Line(58,82,122,82,.64f,mist);
        // The school pavilion viewed across the lily pond.
        for(int i=0;i<4;i++)
        {
            int x=181+i*30;
            Line(x,54,x,83,i==0||i==3?2.8f:2.1f,ink);
            Line(x-2,82,x+2,82,2.8f,ink);
            if(i==3)break;
            Curve(x,62,x+2,56,x+9,56,1.6f,ink);
            Curve(x+30,62,x+28,56,x+21,56,1.6f,ink);
            if(i==1)continue;
            Line(x,74,x+30,74,1.45f,ink);
            for(int t=1;t<7;t++) Line(x+5*t,74,x+5*t,80,.66f,reed);
        }
        Line(173,84,279,84,2.8f,ink);
        Line(178,80,274,80,.9f,ink);
        Line(176,54,276,54,2.3f,ink);
        Line(219,57,233,57,5.4f,ink);
        for(int x=222;x<233;x+=4) Line(x,56,x,58,1,Gold);
        for(int j=0;j<20;j++)
        {
            float t=j/19f;
            Curve(160+t*33,39-t*14,168+t*28,53-t*23,212,52-t*22,1.35f,ink);
            Line(212,52-t*22,240,52-t*22,1.1f,ink);
            Curve(240,52-t*22,284-t*28,53-t*23,292-t*33,39-t*14,1.35f,ink);
        }
        Curve(192,22,193,28,201,28,1.85f,ink);
        Curve(260,22,259,28,251,28,1.85f,ink);
        Line(201,28,251,28,1.9f,ink);
        for(int j=0;j<=12;j++)
        {
            float d=(j-6)/6f;
            Curve(226+d*29,31,226+d*34,42,226+d*52,50-2*d*d,.64f,C(0xC8C9A6,151));
        }
        Curve(158,34,162,54,225,53,1.3f,ink);
        Curve(294,34,290,54,225,53,1.3f,ink);
        // Willow twigs drawn with uneven lengths and lighter tips.
        Curve(395,5,356,20,303,16,2.65f,ink);
        Curve(365,14,337,26,287,27,1.18f,ink);
        for(int i=0;i<17;i++)
        {
            int x=301+5*i,y=15-(x-337)*(x-337)/280,h=rng.Next(22,62);
            Curve(x,y,x-11,y+h*.54f,x-16,y+h,.66f,reed);
            for(int j=0;j<7;j++)
            {
                float t=.08f+j*.14f;
                float u=x-(22*t-6*t*t),v=y+t*h;
                Curve(u,v,u-(j%2==0?6:-.93f),v+2,u-(j%2==0?8:1),v+7,j%3==1?1.3f:.88f,reed);
            }
        }
        for(int i=0;i<3;i++)
        {
            float x=68+20*i,y=i==1?33:42;
            Curve(x-9,y-3,x-3,y-3,x,y+2,1.15f,ink);
            Curve(x,y+2,x+1,y-2,x+7,y-4,1.15f,ink);
        }
        var texture=new Texture2D(width,height,TextureFormat.RGBA32,false);
        texture.name="Xuande Pavilion";texture.wrapMode=TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);texture.Apply(false,true);
        return texture;
    }
}

