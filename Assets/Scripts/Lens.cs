using UnityEngine;
[RequireComponent(typeof(Camera))]
public class Lens:MonoBehaviour {
    public Walk walker;
    public Material film;
    public bool ChannelPreview { get; set; }
    Camera eye;
    readonly WaterReflection water=new WaterReflection();
    void Awake(){eye=GetComponent<Camera>();}
    void OnPreCull()=>water.BeforeCull(eye,walker?walker.Quality:0);
    void OnDestroy()=>water.Dispose();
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
        if(walker.Quality<1){Graphics.Blit(source,dest,film,0);return;}
        int w=source.width,h=source.height;
        var ao=Scratch(w/2,h/2,RenderTextureFormat.RGHalf,FilterMode.Point);
        var small=Scratch(w/4,h/4,RenderTextureFormat.ARGBHalf);
        var ping=Scratch(w/4,h/4,RenderTextureFormat.ARGBHalf);
        RenderTexture wide=null,widePing=null,reflection=null,air=null;
        try{
            float tangent=Mathf.Tan(eye.fieldOfView*Mathf.Deg2Rad*.5f);
            film.SetVector("_ViewScale",new Vector4(tangent*eye.aspect,tangent,1f/w,1f/h));
            film.SetVector("_WorldUp",transform.InverseTransformDirection(Vector3.up));
            film.SetVector("_CameraOrigin",transform.position);
            film.SetMatrix("_Basis",transform.localToWorldMatrix);
            var sun=transform.InverseTransformDirection(-walker.key.transform.forward);
            film.SetVector("_SunView",new Vector4(sun.x,sun.y,sun.z,walker.key.intensity));
            Graphics.Blit(source,ao,film,3);film.SetTexture("_Occlusion",ao);
            Graphics.Blit(source,small,film,1);Blur(small,ping,.942f);
            film.SetTexture("_Halation",small);
            if(walker.Quality==2){
                wide=Scratch(w/10,h/10,RenderTextureFormat.ARGBHalf);
                widePing=Scratch(w/10,h/10,RenderTextureFormat.ARGBHalf);
                Graphics.Blit(small,wide);Blur(wide,widePing,1.81f);
                film.SetTexture("_GlowWide",wide);
                reflection=Scratch(w/2,h/2,RenderTextureFormat.ARGBHalf);
                Graphics.Blit(source,reflection,film,4);
                film.SetTexture("_Glints",reflection);
                air=Scratch(w/4,h/4,RenderTextureFormat.RGHalf);
                Graphics.Blit(source,air,film,5);film.SetTexture("_Haze",air);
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
