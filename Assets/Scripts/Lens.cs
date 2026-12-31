using UnityEngine;
using UnityEngine.Rendering;
[RequireComponent(typeof(Camera))]
public class Lens:MonoBehaviour {
    public Walk walker;
    public Material film;
    public bool ChannelPreview { get; set; }
    Camera eye;
    readonly WaterReflection water=new WaterReflection();
#if CAMPUS_QA
    public int WaterCount179=>water.RenderCount;
#endif
    static readonly int AirMask179=Shader.PropertyToID("_AirMask179");
#if CAMPUS_QA
    bool originalAir179,originalGlint179;
#endif
    void Awake(){
        eye=GetComponent<Camera>();
        dryAir180=Walk.HasArg("-dryAir180");
        Shader.SetGlobalFloat("_LMFlatSky180",Walk.HasArg("-neutralSky180")?1:0);
        volumeCapable180=!Walk.HasArg("-noVolume180") &&
            SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D11 &&
            SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGHalf);
#if CAMPUS_QA
        originalAir179=Walk.HasArg("-noAir179");
        originalGlint179=Walk.HasArg("-noGlint179");
#endif
    }
    Vector4 AirSupport179(Vector4 scale,Vector4 sun,int width,int height){
#if CAMPUS_QA
        if(originalAir179)return Vector4.zero;
#endif
        var off=new Vector4(0,0,-1,-1);
        // CampusClimate.Apply maps rain to _LMCloud=1. The two other
        // tests stay inside the zero plateaus of the scatter fade.
        var climate=walker.Climate;
        if(sun.w<.0009f || (climate && (climate.Weather==3 || climate.Night>.99f)))return off;
        // A nonzero sample requires dot(normalize(ray),sun)>=.18.
        // ray.z=1 means its unnormalized dot must also be >=.18.
        float x=scale.x*sun.x,y=scale.y*sun.y;
        float ax=Mathf.Abs(x),ay=Mathf.Abs(y);
        if(sun.z+ax+ay<.17f)return off;
        // Three full pixels plus one quarter-resolution texel per
        // axis cover all contributing texel centres, even at odd sizes.
        // Clamp addressing can only reduce their displacement.
        float margin=2f*(ax*(3f*scale.z+1f/width)+ay*(3f*scale.w+1f/height));
        float z=sun.z-.17f+margin;
        if(z>=ax+ay)return Vector4.zero;
        return new Vector4(2f*x,2f*y,z-x-y,1);
    }
    static readonly int GlintMask179=Shader.PropertyToID("_GlintMask179");
    Vector4 GlintSupport179(Vector4 scale,Vector3 up,int width,int height){
#if CAMPUS_QA
        if(originalGlint179)return new Vector4(0f,0f,0f,2f);
#endif
        // For positive depth, a valid glint requires -dot(ray,up) >=
        // .046 * length(ray) >= .046. Use .040 to keep extra headroom.
        float x=-scale.x*up.x,y=-scale.y*up.y;
        float ax=Mathf.Abs(x),ay=Mathf.Abs(y);
        // 1.68 source pixels to outer tap + .5 to snapped centre,
        // plus one bilinear texel on the actual half-resolution target.
        // Both shaders operate in depth UV, including the D3D colour flip.
        float pad=2f*(ax*(2.2f*scale.z+1f/width)+ay*(2.2f*scale.w+1f/height));
        float z=-up.z-.040f+pad;
        if(z+ax+ay<0f)return new Vector4(0,0,-1,-1);
        if(z>=ax+ay)return Vector4.zero;
        return new Vector4(2f*x,2f*y,z-x-y,1f);
    }
    public Bed178 islands;
    public Depth179 depth179;

    // Borrow the existing four-cascade atlas only while this camera renders.
    // Never keep a reference to Unity's transient atlas across cameras.
    static readonly int SunAtlas180=Shader.PropertyToID("_LMSunAtlas180");
    static readonly int Shaft180=Shader.PropertyToID("_LMShaft180");
    static readonly int ShaftSize180=Shader.PropertyToID("_ShaftSize180");
    static readonly int ShaftTint180=Shader.PropertyToID("_ShaftTint180");
    static readonly int ShaftLens180=Shader.PropertyToID("_ShaftLens180");
    CommandBuffer bindSun180,integrate180;
    Light attached180;
    RenderTexture shafts180;
    bool volumeCapable180,dryAir180,useVolume180;

    void Detach180(){
        if(!attached180)return;
        attached180.RemoveCommandBuffer(LightEvent.AfterShadowMap,bindSun180);
        attached180.RemoveCommandBuffer(LightEvent.BeforeScreenspaceMask,integrate180);
        attached180=null;
    }
    void OnPostRender()=>Detach180();
    void OnDisable(){
        Detach180();
        if(bindSun180!=null){
            bindSun180.Release();integrate180.Release();
            bindSun180=integrate180=null;
            Shader.SetGlobalTexture(Shaft180,Texture2D.blackTexture);
        }
        if(shafts180){shafts180.Release();Destroy(shafts180);shafts180=null;}
        useVolume180=false;
    }
    bool PrepareVolume180(int level){
        if(level!=2 || ChannelPreview || !volumeCapable180 || dryAir180 ||
           eye.orthographic || eye.actualRenderingPath!=RenderingPath.Forward ||
           QualitySettings.shadowCascades!=4 || QualitySettings.shadowProjection!=ShadowProjection.StableFit ||
           QualitySettings.shadows==ShadowQuality.Disable)return false;
        var key=walker.key;
        if(!key || !key.isActiveAndEnabled || key.type!=LightType.Directional ||
           key.shadows==LightShadows.None)return false;
        // A missing light event (e.g. no casters) must produce black, never
        // reuse a previous view. Only the integration command publishes the RT.
        Shader.SetGlobalTexture(Shaft180,Texture2D.blackTexture);
        var p=eye.projectionMatrix;
        var scale=new Vector4(1f/p.m00,1f/p.m11,p.m02/p.m00,p.m12/p.m11);
        var sun=transform.InverseTransformDirection(-key.transform.forward);
        var climate=walker.Climate;
        if(key.intensity<=.001f || (climate && (climate.Weather==3 || climate.Night>=.985f)) ||
           sun.z+scale.z*sun.x+scale.w*sun.y+Mathf.Abs(scale.x*sun.x)+Mathf.Abs(scale.y*sun.y)<.17f)
            return false;
        int w=Mathf.Max(1,eye.pixelWidth/4),h=Mathf.Max(1,eye.pixelHeight/4);
        if(!shafts180 || shafts180.width!=w || shafts180.height!=h || !shafts180.IsCreated()){
            if(shafts180){shafts180.Release();Destroy(shafts180);}
            shafts180=new RenderTexture(w,h,0,RenderTextureFormat.RGHalf,RenderTextureReadWrite.Linear){
                name="Sunlit air",hideFlags=HideFlags.HideAndDontSave,
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            if(!shafts180.Create())return false;
            if(bindSun180==null){
                bindSun180=new CommandBuffer{name="Bind sun shadow cascades"};
                bindSun180.SetGlobalTexture(SunAtlas180,BuiltinRenderTextureType.CurrentActive);
                integrate180=new CommandBuffer{name="Integrate sunlit air"};
            }
            integrate180.Clear();
            integrate180.Blit(Texture2D.blackTexture,shafts180,film,10);
            integrate180.SetGlobalTexture(Shaft180,shafts180);
            integrate180.SetGlobalTexture(SunAtlas180,Texture2D.blackTexture);
        }
        film.SetVector(ShaftSize180,new Vector4(1f/w,1f/h,w,h));
        film.SetVector(ShaftLens180,scale);
        film.SetVector(ShaftTint180,key.color.linear);
        film.SetMatrix("_Basis",transform.localToWorldMatrix);
        film.SetVector("_CameraOrigin",transform.position);
        film.SetVector("_SunView",new Vector4(sun.x,sun.y,sun.z,key.intensity));
        attached180=key;
        key.AddCommandBuffer(LightEvent.AfterShadowMap,bindSun180);
        key.AddCommandBuffer(LightEvent.BeforeScreenspaceMask,integrate180);
        return true;
    }
    void OnPreCull(){
        Detach180();
        int level=walker?walker.Quality:0;
        if(islands)islands.ForView(eye,level);
        water.BeforeCull(eye,level);
        if(depth179)depth179.Submit();
        useVolume180=PrepareVolume180(level);
    }
    readonly Meter178 meter=new Meter178();
    public void ResetMeter()=>meter.Reset();
    void OnDestroy(){meter.Dispose();water.Dispose();}
    static RenderTexture Scratch(int width,int height,RenderTextureFormat format,FilterMode filter=FilterMode.Bilinear){
        var rt=RenderTexture.GetTemporary(Mathf.Max(1,width),Mathf.Max(1,height),0,format,RenderTextureReadWrite.Linear);
        rt.filterMode=filter;rt.wrapMode=TextureWrapMode.Clamp;return rt;
    }
    void Blur(RenderTexture input,RenderTexture buffer,float size){
        film.SetVector("_Radius",new Vector4(size,0,0,0));Graphics.Blit(input,buffer,film,2);
        film.SetVector("_Radius",new Vector4(0,size,0,0));Graphics.Blit(buffer,input,film,2);
    }
    void OnRenderImage(RenderTexture source,RenderTexture dest){
        if(ChannelPreview){Graphics.Blit(source,dest);return;}
        meter.Update(eye,source,film);
        if(walker.Quality<1){Graphics.Blit(source,dest,film,0);return;}
        int w=source.width,h=source.height;
        var ao=Scratch(w/2,h/2,RenderTextureFormat.RGHalf,FilterMode.Point);
        var small=Scratch(w/4,h/4,RenderTextureFormat.ARGBHalf);
        var ping=Scratch(w/4,h/4,RenderTextureFormat.ARGBHalf);
        RenderTexture wide=null,widePing=null,reflection=null,air=null;
        try{
            float tangent=Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f);
            var viewScale=new Vector4(tangent*eye.aspect,tangent,1f/w,1f/h);
            film.SetVector("_ViewScale",viewScale);
            var worldUp=transform.InverseTransformDirection(Vector3.up);
            film.SetVector("_WorldUp",worldUp);
            film.SetVector("_CameraOrigin",transform.position);
            film.SetMatrix("_Basis",transform.localToWorldMatrix);
            var sun=transform.InverseTransformDirection(-walker.key.transform.forward);
            var sunView=new Vector4(sun.x,sun.y,sun.z,walker.key.intensity);
            film.SetVector("_SunView",sunView);
            Graphics.Blit(source,ao,film,3);film.SetTexture("_Occlusion",ao);
            Graphics.Blit(source,small,film,1);Blur(small,ping,.942f);
            film.SetTexture("_Halation",small);
            if(walker.Quality==2){
                wide=Scratch(w/10,h/10,RenderTextureFormat.ARGBHalf);
                widePing=Scratch(w/10,h/10,RenderTextureFormat.ARGBHalf);
                Graphics.Blit(small,wide);Blur(wide,widePing,1.81f);
                film.SetTexture("_GlowWide",wide);
                var glint=GlintSupport179(viewScale,worldUp,Mathf.Max(1,w/2),Mathf.Max(1,h/2));
                film.SetVector(GlintMask179,glint);
                if(glint.w<0f)film.SetTexture("_Glints",Texture2D.blackTexture);
                else{
                    reflection=Scratch(w/2,h/2,RenderTextureFormat.ARGBHalf);
                    Graphics.Blit(source,reflection,film,4);
                    film.SetTexture("_Glints",reflection);
                }
                var mask=dryAir180 ? new Vector4(0,0,-1,-1) :
                    AirSupport179(viewScale,sunView,Mathf.Max(1,w/4),Mathf.Max(1,h/4));
                if(useVolume180){
                    // Account for the off-axis lens used for aperture captures.
                    var p=eye.projectionMatrix;
                    if(p.m02!=0f || p.m12!=0f)mask=Vector4.zero;
                    mask.w=2;
                }
                film.SetVector(AirMask179,mask);
                if(useVolume180 || mask.w<0f)film.SetTexture("_Haze",Texture2D.blackTexture);
                else{
                    air=Scratch(w/4,h/4,RenderTextureFormat.RGHalf);
                    Graphics.Blit(source,air,film,5);film.SetTexture("_Haze",air);
                }
            }
            Graphics.Blit(source,dest,film,0);
        }finally{
            if(air)RenderTexture.ReleaseTemporary(air);
            if(reflection)RenderTexture.ReleaseTemporary(reflection);
            if(widePing)RenderTexture.ReleaseTemporary(widePing);
            if(wide)RenderTexture.ReleaseTemporary(wide);
            RenderTexture.ReleaseTemporary(small);RenderTexture.ReleaseTemporary(ping);RenderTexture.ReleaseTemporary(ao);
        }
    }
}
