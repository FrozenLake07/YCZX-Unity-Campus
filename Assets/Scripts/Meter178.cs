// One luminance meter per Lens. Only the two 1x1 adaptation states persist.
// No readback or synchronisation on the render path.
using UnityEngine;

internal sealed class Meter178 {
    readonly RenderTexture[] states=new RenderTexture[2];
    static readonly int Level=Shader.PropertyToID("_LMShutter178");
    static readonly int Tick=Shader.PropertyToID("_LMAdapt178");
    int index;
    int lastFrame=-1;
    Vector3 position,front;
    bool cold=true;
    public void Reset(){cold=true;}
    public void Update(Camera cam,RenderTexture source,Material film){
        var t=cam.transform;
        for(int i=0;i<2;i++){
            if(!states[i])states[i]=new RenderTexture(1,1,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear){
                name="LuMing • exposure "+i, filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp,
                useMipMap=false, hideFlags=HideFlags.HideAndDontSave
            };
            if(!states[i].IsCreated()){
                states[i].Create();
                cold=true;
            }
        }
        bool skip=cold||lastFrame<0||(t.position-position).sqrMagnitude>16||Vector3.Dot(t.forward,front)<.615f;
        if(lastFrame!=Time.frameCount||skip){
            var raw=RenderTexture.GetTemporary(64,64,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
            var avg=RenderTexture.GetTemporary(8,8,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear);
            try{
                raw.filterMode=avg.filterMode=FilterMode.Bilinear;
                raw.wrapMode=avg.wrapMode=TextureWrapMode.Clamp;
                Graphics.Blit(source,raw,film,6);
                Graphics.Blit(raw,avg,film,7);
                film.SetTexture(Level,cold? (Texture)Texture2D.blackTexture:states[index]);
                film.SetFloat(Tick,skip?1f:Mathf.Min(.2f,Time.unscaledDeltaTime));
                index=1-index;
                Graphics.Blit(avg,states[index],film,8);
            }finally{
                RenderTexture.ReleaseTemporary(raw);
                RenderTexture.ReleaseTemporary(avg);
            }
            cold=false;lastFrame=Time.frameCount;position=t.position;front=t.forward;
        }
        film.SetTexture(Level,states[index]);
    }
    public void Dispose(){
        for(int i=0;i<2;i++){
            if(states[i]){states[i].Release();Object.Destroy(states[i]);states[i]=null;}
        }
        cold=true;
    }
}
