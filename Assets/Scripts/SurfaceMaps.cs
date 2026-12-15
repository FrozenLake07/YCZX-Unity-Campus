using UnityEngine;
// EdgeBake and DeskBake store geometry-dependent masks in linear space.
// Height and depth are tested in world metres in the surface shader.
public sealed class SurfaceMaps : MonoBehaviour {
    Texture2D lookup,desks;
    void Awake(){
        var data=Resources.Load<TextAsset>("LMEdges");
        if(data==null||data.GetData<byte>().Length!=2048*3840*4)throw new System.IO.InvalidDataException("LMEdges");
        lookup=new Texture2D(2048,3840,TextureFormat.RGBA32,true,true){name="LMEdges",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
        lookup.SetPixelData(data.GetData<byte>(),0); lookup.Apply(true,true);
        Resources.UnloadAsset(data); Shader.SetGlobalTexture("_LMEdges",lookup);
        var room=Resources.Load<TextAsset>("LMDesks");
        if(room==null||room.GetData<byte>().Length!=3456*3840*2)throw new System.IO.InvalidDataException("LMDesks");
        desks=new Texture2D(3456,3840,TextureFormat.RG16,false,true){name="LMDesks",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        desks.SetPixelData(room.GetData<byte>(),0);desks.Apply(false,true);
        Resources.UnloadAsset(room); Shader.SetGlobalTexture("_LMDesks",desks);
        Shader.SetGlobalFloat("_LMEdgesReady",1);
    }
    void OnDestroy(){
        Shader.SetGlobalFloat("_LMEdgesReady",0);
        if(lookup)Destroy(lookup);
        if(desks)Destroy(desks);
    }
}
