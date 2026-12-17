using UnityEngine;
using UnityEngine.Experimental.Rendering;

// The grid is X / north / height. Probes store open sky, near visibility,
// indirect colour balance and luminaires. Each is computed in linear light.
public sealed class Daylight:MonoBehaviour {
    Texture3D campus,core;
    static Texture3D Grid(string id,int width,int depth,int height){
        var data=Resources.Load<TextAsset>(id);
        if(!data||data.GetData<byte>().Length!=(long)width*depth*height*4)throw new System.IO.InvalidDataException(id);
        var field=new Texture3D(width,depth,height,GraphicsFormat.R8G8B8A8_UNorm,TextureCreationFlags.None){
            name=id,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
        };
        field.SetPixelData(data.GetData<byte>(),0);
        field.Apply(false,true);
        Resources.UnloadAsset(data);
        Shader.SetGlobalTexture("_"+id,field);return field;
    }
    // Static reflected scene radiance, premultiplied by the geometry mask.
    // A missing file falls back to the live sky without breaking the walk.
    Texture2DArray glass;
    void LoadGlass(){
        Shader.SetGlobalFloat("_LMGlassReady",0);
        Shader.SetGlobalFloat("_LMGlassSlices",0);
        if(!SystemInfo.supports2DArrayTextures)return;
        const int size=1024*512*4;
        var file=Resources.Load<TextAsset>("LMGlass");
        if(!file)return;
        try{
            var data=file.GetData<byte>();
            // Accept the legacy atlas as well. The three new hall views are
            // appended after the original facade and vehicle probes.
            int slices=data.Length/size;
            if((slices!=11&&slices!=14)||data.Length!=size*slices)
                throw new System.IO.InvalidDataException("LMGlass");
            glass=new Texture2DArray(1024,512,slices,TextureFormat.RGBA32,true,true){
                name="Luming reflected campus",filterMode=FilterMode.Trilinear,
                wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp
            };
            for(int s=0;s<slices;s++)glass.SetPixelData(data,0,s,s*size);
            glass.Apply(true,true);
            Shader.SetGlobalTexture("_LMGlass",glass);
            Shader.SetGlobalFloat("_LMGlassSlices",slices);
            Shader.SetGlobalFloat("_LMGlassReady",1);
        } finally {Resources.UnloadAsset(file);}
    }
    void Awake(){
        LoadGlass();
        campus=Grid("DayCampus",464,464,34);
        core=Grid("DayAtrium",408,360,78);
        Shader.SetGlobalFloat("_BounceReady",1);
    }
    void OnDestroy(){
        Shader.SetGlobalFloat("_LMGlassReady",0);
        Shader.SetGlobalFloat("_LMGlassSlices",0);
        if(glass)Destroy(glass);
        Shader.SetGlobalFloat("_BounceReady",0);
        if(campus)Destroy(campus);
        if(core)Destroy(core);
    }
}
