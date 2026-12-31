using UnityEngine;
// EdgeBake and DeskBake store geometry-dependent masks in linear space.
// Height and depth are tested in world metres in the surface shader.
public sealed class SurfaceMaps : MonoBehaviour {
    Texture2D lookup,desks,readingCourt;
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
        var book=Resources.Load<TextAsset>("LMReading");
        if(book==null||book.GetData<byte>().Length!=1024*2048*4)throw new System.IO.InvalidDataException("LMReading");
        var lights=Resources.Load<TextAsset>("LMCourt");
        const int rows=2048, readingBytes=1024*4, courtBytes=3072*2, stride=readingBytes+courtBytes;
        if(lights==null||lights.GetData<byte>().Length!=rows*courtBytes)throw new System.IO.InvalidDataException("LMCourt");
        // Both fields have 2048 scanlines and no mipmaps. Material texture
        // slots are limited on this player. Reuse one linear UNorm resource.
        // Left 1024 columns: four reading-room coefficients, filtered as before.
        // Right 1536 columns: pairs of little-endian 16-bit depth samples.
        readingCourt=new Texture2D(stride/4,rows,TextureFormat.RGBA32,false,true){
            name="LMReadingCourt",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var dst=readingCourt.GetRawTextureData<byte>();
        var rd=book.GetData<byte>();
        var cast=lights.GetData<byte>();
        for(int row=0;row<rows;row++){
            Unity.Collections.NativeArray<byte>.Copy(rd,row*readingBytes,dst,row*stride,readingBytes);
            Unity.Collections.NativeArray<byte>.Copy(cast,row*courtBytes,dst,row*stride+readingBytes,courtBytes);
        }
        readingCourt.Apply(false,true);
        Resources.UnloadAsset(book); Resources.UnloadAsset(lights);
        Shader.SetGlobalTexture("_LMReadingCourt",readingCourt);
        Shader.SetGlobalFloat("_LMEdgesReady",1);
    }
    void OnDestroy(){
        Shader.SetGlobalFloat("_LMEdgesReady",0);
        if(lookup)Destroy(lookup);
        if(desks)Destroy(desks);
        if(readingCourt){
            if(Shader.GetGlobalTexture("_LMReadingCourt")==readingCourt)
                Shader.SetGlobalTexture("_LMReadingCourt",null);
            Destroy(readingCourt);
        }
    }
}
