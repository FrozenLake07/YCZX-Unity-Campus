using UnityEngine;
using System;
using System.Globalization;

/// <summary>All environment controls go through this local model. Commands never invoke a shell.</summary>
public sealed class CampusClimate : MonoBehaviour
{
    public float Hour {get; private set;}=10f;
    public int Season {get; private set;}=1;
    public int Weather {get; private set;}
    public bool Auto {get; private set;}
    public float Rate {get; private set;}=2f;
    public float Night {get; private set;}
    public float Dusk {get; private set;}
    Walk walk;
    Texture2D roofs, glow, roadEdge, meadow;
    static readonly string[] Seasons={"春季","夏季","秋季","冬季"};
    static readonly string[] Weathers={"晴天","多云","雾","雨","雪"};
    static readonly float[] Lengths={6.25f,7f,6f,5.1f};
    static readonly float[] Angles={57,72,49,34};
    static float Blend(float a,float b,float x)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,x));
    static Texture2D Map(string asset,int size,FilterMode filter,int width=0) {
        if(width==0)width=size;
        var bytes=Resources.Load<TextAsset>(asset);
        if(!bytes || bytes.GetData<byte>().Length!=size*width)throw new InvalidOperationException("Environment map "+asset);
        var map=new Texture2D(width,size,TextureFormat.R8,false,true);
        map.name=asset;map.SetPixelData(bytes.GetData<byte>(),0);map.filterMode=filter;map.wrapMode=TextureWrapMode.Clamp;
        map.Apply(false,true);Shader.SetGlobalTexture("_"+asset,map);
        Resources.UnloadAsset(bytes);
        return map;
    }
    public void Setup(Walk owner) {
#if !UNITY_EDITOR
        // Full-alpha blades cover exactly the rasterized samples. Keep the
        // existing MSAA and the original coverage state on both flower shaders.
        bool lakeFast179=SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Direct3D11;
#if CAMPUS_QA
        lakeFast179 &= !Walk.HasArg("-noLakeFast179");
        int lakeChanged179=0;
#endif
        if(lakeFast179){
            int state179=Shader.PropertyToID("_LMLakeCoverage179");
            foreach(var mat in Resources.FindObjectsOfTypeAll<Material>()){
                if(!mat || !mat.HasProperty(state179) || !mat.shader ||
                   mat.shader.name!="Luming/Blades178")continue;
                var keys=mat.shaderKeywords;
                if(!((mat.name=="Blades178" && keys.Length==0) ||
                     (mat.name=="Maple178" && keys.Length==1 && keys[0]=="LM_ACER_178") ||
                     (mat.name=="Nelumbo178" && keys.Length==1 && keys[0]=="LM_PAD_178")))continue;
                mat.SetFloat(state179,0f);
#if CAMPUS_QA
                lakeChanged179++;
#endif
            }
        }
#if CAMPUS_QA
        Debug.Log("LM179 lake full alpha "+(lakeFast179?"on":"off")+" materials="+lakeChanged179);
#endif
#endif
        walk=owner;
        roofs=Map("LMRoof",2048,FilterMode.Point);
        glow=Map("LMGlow",1024,FilterMode.Bilinear);
        roadEdge=Map("LMRoadEdge",4096,FilterMode.Bilinear);
        meadow=Map("LM179Soil",4096,FilterMode.Point,512);
        if(!owner.Automated){
            Hour=Mathf.Repeat(PlayerPrefs.GetFloat("Hour10",10),24);
            Season=Mathf.Clamp(PlayerPrefs.GetInt("Season10",0),0,3);
            Weather=Mathf.Clamp(PlayerPrefs.GetInt("Weather10",0),0,4);
            Rate=Mathf.Clamp(PlayerPrefs.GetFloat("Rate10",2),.25f,60);
            Auto=PlayerPrefs.GetInt("Auto10",0)>0;
        }
        Apply();
    }
    public void Save(){
        if(!walk||walk.Automated)return;
        PlayerPrefs.SetFloat("Hour10",Hour);PlayerPrefs.SetInt("Season10",Season);
        PlayerPrefs.SetInt("Weather10",Weather);PlayerPrefs.SetFloat("Rate10",Rate);
        PlayerPrefs.SetInt("Auto10",Auto?1:0);
    }
    void OnApplicationQuit()=>Save();
    void OnDestroy(){if(roofs)Destroy(roofs);if(glow)Destroy(glow);if(roadEdge)Destroy(roadEdge);if(meadow)Destroy(meadow);}
    public void SetTime(float v){if(!float.IsNaN(v)&&!float.IsInfinity(v)){Hour=Mathf.Repeat(v,24);Apply();}}
    public void SetSeason(int v){Season=Mathf.Clamp(v,0,3);Apply();}
    public void SetWeather(int v){Weather=Mathf.Clamp(v,0,4);Apply();}
    public void SetAuto(bool value){Auto=value;}
    public void SetRate(float value){if(!float.IsNaN(value))Rate=Mathf.Clamp(value,.25f,60);}
    public void ResetDefaults(){Hour=10;Season=1;Weather=0;Rate=2;Auto=false;Apply();}
    void Update(){
        if(!Auto||walk.Paused)return;
        SetTime(Hour+Mathf.Min(.25f,Time.unscaledDeltaTime)*Rate/60);
    }
    public int GoldenMinute => Mathf.RoundToInt((12f+Lengths[Season]-.52f)*60f);
    void Apply(){
        float length=Lengths[Season], t=(Hour-12)/length;
        float until=length-Mathf.Abs(Hour-12);
        float cloud=Weather==0?0:Weather==1?.58f:Weather==2?.91f:Weather==3?1:.84f;
        Night=1-Blend(-.92f,.39f,until);
        Dusk=(1-Blend(.67f,2.87f,until))*(1-.88f*cloud);
        float daylight=Mathf.Cos(t*Mathf.PI*.5f);
        float altitude=Mathf.Max(5,daylight*Angles[Season]);
        // X points east, Z points north. At noon the sun lies in the south.
        float azimuth=Mathf.Clamp(t,-1.15f,1.15f)*(Season==1?111:Season==3?66:91);
        float moon=Mathf.Repeat(Hour+12,24)-12;
        if(until<-.92f) {altitude=7+Mathf.Max(0,Mathf.Cos(moon*Mathf.PI/((12-length)*2)))*38;azimuth=moon*10;}
        var sun=walk.key;
        sun.transform.rotation=Quaternion.Euler(altitude,azimuth,0);
        var warm=Color.Lerp(new Color(1,.943f,.849f),new Color(1,.73f,.475f),Dusk);
        sun.color=Color.Lerp(Color.Lerp(warm,new Color(.897f,.933f,1f),cloud),new Color(.589f,.723f,1),Night);
        float intensity=(1.29f+.19f*Dusk)*(1-.81f*cloud);
        sun.intensity=intensity*Blend(-.66f,.31f,until)+.134f*Blend(.91f,1.64f,-until)*(1-.7f*cloud);
        // Relative to the selected season's local sunset. No sunrise or rain tint.
        float glow=(Weather==0 && Hour>12f)?(1f-Blend(.54f,1.96f,until))*Blend(-.86f,-.17f,until):0f;
        Shader.SetGlobalVector("_After",new Vector4(glow,Blend(-.88f,.57f,until),-sun.transform.forward.x,-sun.transform.forward.z));
        sun.color=Color.Lerp(sun.color,new Color(1f,.611f,.335f),glow*.63f);
        Shader.SetGlobalVector("_Solar",-sun.transform.forward);
        Shader.SetGlobalFloat("_Dusk",Dusk);
        Shader.SetGlobalFloat("_LMNight",Night);
        float afterHours=Blend(20.05f,21.25f,Hour)+1f-Blend(4.55f,5.6f,Hour);
        Shader.SetGlobalFloat("_LMAfterHours",afterHours*Night);
        Shader.SetGlobalFloat("_LMCloud",cloud);
        // The existing night, mist, rain, snow and dusk coefficients remain
        // exact. Clear daylight keeps distant details above recesses visible.
        float clear179=Weather==0?.628f*(1f-Night)*Blend(2.87f,3.68f,until):0f;
        Shader.SetGlobalFloat("_LMClearDay179",clear179);
        Shader.SetGlobalFloat("_LMMist",Weather==2?.746f:Weather==3?.24f:Weather==4?.136f:Weather==1?.05f:0);
        Shader.SetGlobalFloat("_LMWet",Weather==3?1:Weather==2?.16f:0);
        Shader.SetGlobalFloat("_LMSnow",Weather==4?1:0);
        Shader.SetGlobalFloat("_LMSeason",Season);
        Shader.SetGlobalFloat("_LMLit",Mathf.Max(Blend(1.58f,-.04f,until),Mathf.Max(0,(cloud-.73f)*.349f)));
        Shader.SetGlobalFloat("_LMOrb",Blend(-.76f,.29f,until)+Blend(.93f,1.65f,-until));
    }
    static bool Number(string s,out float x)=>float.TryParse(s,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out x)&&!float.IsInfinity(x)&&!float.IsNaN(x);
    public string Execute(string command){
        const string usage="time 18:30   weather rain   season autumn   auto on   speed 2   reset";
        string[] tokens=(command??"").Trim().TrimStart('/').ToLowerInvariant().Replace('：',':').Replace('=',' ').Split(new[]{' ','\t'},StringSplitOptions.RemoveEmptyEntries);
        if(tokens.Length==0)return usage;
        string key=tokens[0], v=tokens.Length==2?tokens[1]:"";
        if(tokens.Length>2)return "每次输入一条命令和一个参数";
        switch(key){
        case "help":case "?":case "帮助": return usage;
        case "reset":case "重置":if(tokens.Length>1)return "请输入 reset";ResetDefaults();return "已恢复夏日晴天 · 10:00";
        case "时间":case "time":
            var parts=v.Split(':');
            float minutes=0;
            if(parts.Length>2||!Number(parts[0],out float hr)||hr>=24||
            (parts.Length==2&&(hr%1!=0||!Number(parts[1],out minutes)||minutes>=60||minutes%1!=0)))return "用法  time 17:30  或  time 17.5";
            SetAuto(false);SetTime(hr+minutes/60);int total=Mathf.RoundToInt(Hour*60)%1440;
            return $"时间  {total/60:00}:{total%60:00}";
        case "天气":case "weather":
            int w;
            switch(v){
            case "clear":case "sunny":case "sun":case "晴":case "晴天":w=0;break;
            case "cloud":case "cloudy":case "overcast":case "阴":case "多云":w=1;break;
            case "fog":case "mist":case "foggy":case "雾天":case "雾":case "薄雾":w=2;break;
            case "rain":case "rainy":case "下雨":case "雨天":case "雨":w=3;break;
            case "snow":case "snowy":case "下雪":case "雪天":case "雪":w=4;break;
            default:return "weather  clear / cloudy / fog / rain / snow";}
            SetWeather(w);return "天气  "+Weathers[w];
        case "季节":case "season":
            int s;
            switch(v){
            case "春":case "春季":case "春天":case "spring":s=0;break;
            case "夏":case "夏季":case "夏天":case "summer":s=1;break;
            case "秋":case "秋季":case "秋天":case "autumn":case "fall":s=2;break;
            case "冬":case "冬季":case "冬天":case "winter":s=3;break;
            default:return "season  spring / summer / autumn / winter";}
            SetSeason(s);return "季节  "+Seasons[s];
        case "auto":case "自动":
            if(v=="on"||v=="开"||v=="1")SetAuto(true);
            else if(v=="off"||v=="关"||v=="0")SetAuto(false);
            else return "auto on  或  auto off";
            return Auto?"自动走时已开启":"时间已固定";
        case "rate":case "speed":case "速度":
            if(!Number(v,out float x)||x<.25f||x>60)return "每秒推进 0.25 至 60 分钟";
            SetRate(x);return $"每秒 {Rate:0.##} 分钟"+(Auto?"":" · 自动走时已关闭");
        default:return "未知指令，输入 help 查看示例";
        }
    }
}
