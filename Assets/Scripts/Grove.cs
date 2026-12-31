using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// Every near crown, including the courtyard pair, uses the original shoot mesh.
// The same root and the same camera determine coverage for colour and depth.
[DefaultExecutionOrder(450)]
public sealed class Grove : MonoBehaviour
{
    [Serializable] public class Form {
        public Mesh mesh;
        public Matrix4x4[] trees;
        [NonSerialized] public Bounds[] bounds;
        [HideInInspector] public Bounds[] hull178;
        [NonSerialized] public Bounds[] world178;
        [NonSerialized] public Mesh model;
        [NonSerialized] internal Crown179 pages179;
        [NonSerialized] public Material plantedShrub;
    }
    public Form[] types;
    [HideInInspector] public Deck178.Slab[] decks178;
    [HideInInspector] public Material solid178;
    readonly Deck178 shield178=new Deck178();
    public Material canopy;
    public Walk owner;
    readonly Matrix4x4[] batch=new Matrix4x4[256];
    // Separate by actual work. Never turn off an in-range caster simply
    // because its crown is outside the camera frustum. No frame allocations.
    readonly Matrix4x4[] sunOnly176=new Matrix4x4[256];
    readonly Matrix4x4[] cameraOnly176=new Matrix4x4[256];
#if CAMPUS_QA
    bool legacyGrove176,fullSun178,wideBatches178,withoutHull178,noDeck178;
#endif
    readonly Plane[] planes=new Plane[6];
    static readonly int Radius=Shader.PropertyToID("_GroveRange");
    public int Visible {get;private set;}

    // In the imported meshes each leaf is one connected fan of four or nine
    // consecutive vertices. Materials reorder the faces, so don't rely on the
    // order of triangles, on mesh names, or on a particular first leaf index.
    // XY are signed distance from the midrib and distance from the petiole.
    // Z is constant for the whole leaf, including both triangles of a diamond.
    static readonly Vector2[] Simple={
        new Vector2(0,0),new Vector2(1,.45f),new Vector2(0,1),new Vector2(-1,.45f)
    };
    static readonly Vector2[] Lobed={
        new Vector2(0,0),new Vector2(.95f,.26f),new Vector2(.55f,.43f),
        new Vector2(1,.67f),new Vector2(.31f,.61f),new Vector2(0,1),
        new Vector2(-.33f,.63f),new Vector2(-1,.69f),new Vector2(-.94f,.28f)
    };
    static readonly Vector2[] Ovate={
        new Vector2(0,0),new Vector2(.72f,.12f),new Vector2(.98f,.31f),
        new Vector2(1,.56f),new Vector2(.62f,.76f),new Vector2(0,1),
        new Vector2(-.69f,.77f),new Vector2(-1,.48f),new Vector2(-.87f,.21f)
    };
    Material twigs178,blades178Material;
    Texture2D vein178;
    int rounded178;
    Mesh Prepare(Form form,Mesh src,List<Color32> colors,List<int> indices,List<Vector4> chart,Bark chartBark){
        if(!src.isReadable||src.HasVertexAttribute(VertexAttribute.TexCoord1))return src;
        src.GetColors(colors);
        int n=src.vertexCount;
        if(colors.Count!=n)return src;
        src.GetIndices(indices,0);
        // The furthest vertex joined to each starting vertex suffices to
        // recover disconnected fans. The same temporary list holds the chart.
        chart.Clear();
        // A mottled bole (slot 2) identifies the palmately veined group.
        // The new contiguous nine-point fans on other broad leaves are ovate.
        bool plane=false;
        for(int j=0;j<n;j++){
            if(colors[j].a==2)plane=true;
            chart.Add(Vector4.zero);
        }
        for(int j=0;j<indices.Count;j+=3){
            int a=indices[j],b=indices[j+1],c=indices[j+2];
            if(colors[a].a!=3)continue;
            int l=Math.Min(Math.Min(a,b),c),r=Math.Max(Math.Max(a,b),c);
            if(chart[l].x<r)chart[l]=new Vector4(r,0,0,0);
        }
        bool found=false;
        for(int j=0;j<n;){
            if(colors[j].a!=3){j++;continue;}
            int last=j;
            for(int x=j;x<=last;x++)last=Math.Max(last,(int)chart[x].x);
            int size=last-j+1;
            Vector2[] shape=size==4?Simple:size==9?(plane?Lobed:Ovate):null;
            float variation=(1+(unchecked((uint)j*2654435761u)>>16))*(1f/65537f);
            for(int x=j;x<=last;x++){
                if(shape==null){chart[x]=Vector4.zero;continue;}
                Vector2 point=shape[x-j];
                chart[x]=new Vector4(point.x,point.y,variation,plane?1f:0f);
                found=true;
            }
            j=last+1;
        }
        if(!found)return src;
        int anchor178=n,blades178=0;
        if(chartBark!=null){
            if(chartBark.vertices==n){
                for(int i=0;i<chartBark.index.Length;i++){
                    Vector4 q=chartBark.tangent[i];
                    int a=chartBark.index[i];
                    if(q.x> -900f){chart[a]=q;continue;}
                    // A linked stalk shares the winter decision of its blade.
                    int b=(int)q.y, l=(int)q.z;
                    anchor178=Math.Min(anchor178,a);blades178++;
                    if(a>n-6||b<0||b>n-6||l<0||l>=n)
                        throw new InvalidDataException("Stalk profile mismatch");
                    Vector4 shade=new Vector4(0,0,chart[l].z,plane?-3f:-2f);
                    for(int k=0;k<6;k++)chart[a+k]=chart[b+k]=shade;
                }
            }else Debug.LogWarning("Growth profile mismatch on "+src.name+": "+n+" versus "+chartBark.vertices);
        }
        // Don't dirty an imported subasset when leaving Play Mode.
        Mesh model=Application.isEditor?UnityEngine.Object.Instantiate(src):src;
        if(twigs178&&Stem178.Fit(model,indices,chart,colors,anchor178,blades178,out form.pages179))rounded178++;
        else model.SetUVs(1,chart);
        return model;
    }
    // The former atlas-only garden species has its own compact source. Keep
    // the original serialized list untouched, including when domain reload
    // is disabled in the editor. The extra mesh is released on scene change.
    Form[] liveTypes;
    Mesh garden;
    Material gardenMaterial;
    Texture2D[] gardenMaps;
    static readonly string[] GardenNames={
        "_LMPineBark","_LMPineBarkN","_LMPineBarkR",
        "_LMPineTwig","_LMPineTwigN","_LMPineTwigR","_LMPineAlpha",
        "_Bark","_LMSecondBarkN","_LMBarkRough"
    };
    Form[] pines;
    Texture2D[] pineMaps;
    static readonly string[] PineNames={
        "_LMPineBark","_LMPineBarkN","_LMPineBarkR",
        "_LMPineTwig","_LMPineTwigN","_LMPineTwigR","_LMPineAlpha"
    };
    static readonly int PinesReady=Shader.PropertyToID("_LMPinesReady");
    static readonly int GardenReady=Shader.PropertyToID("_LMGardenReady");
    static readonly int ShrubReady=Shader.PropertyToID("_LMShrubReady");
    static readonly int BarkReady=Shader.PropertyToID("_LMBarkReady");
    static readonly int ShadowRadius=Shader.PropertyToID("_LMTreeShade");
    static readonly int Eye=Shader.PropertyToID("_LMTreeEye");

    // A profile follows the growth of a connected scaffold. XY stores the
    // cyclic cross-section direction, Z the longitudinal distance in metres.
    sealed class Bark {
        public int vertices;
        public int[] index;
        public Vector4[] tangent;
    }
    static Vector2Int RootKey(float x,float z){
        return new Vector2Int(Mathf.RoundToInt(x*100f),Mathf.RoundToInt(z*100f));
    }
    readonly Dictionary<Vector2Int,Bark> profiles = new Dictionary<Vector2Int,Bark>();
    Form[] shrubs;
    Texture2D[] shrubMaps;
    Material[] shrubMaterials;
    Texture2D barkRough;
    Texture2D crownMap;
    static readonly int CrownReady=Shader.PropertyToID("_LMCrownsReady");
    void ReadCrown(){
        TextAsset png=Resources.Load<TextAsset>("LMCrowns");
        if(!png)return;
        try{
            crownMap=new Texture2D(2,2,TextureFormat.RGBA32,true,false){name="六种树冠 · 顶面"};
            if(!crownMap.LoadImage(png.bytes,false)||crownMap.width!=3072||crownMap.height!=2048)
                throw new InvalidDataException("Crown atlas");
            crownMap.wrapMode=TextureWrapMode.Clamp;
            crownMap.filterMode=FilterMode.Trilinear;
            crownMap.anisoLevel=8;
            Shader.SetGlobalTexture("_LMCrowns",crownMap);
            Shader.SetGlobalFloat(CrownReady,1);
        }catch(Exception ex){
            if(crownMap)Destroy(crownMap);
            crownMap=null;
            Shader.SetGlobalFloat(CrownReady,0);
            Debug.LogWarning("Crown projection unavailable: "+ex.Message);
        }finally{Resources.UnloadAsset(png);}
    }
    static Form ReadForm(BinaryReader br,string name){
        return ReadForm(br,name,false,out _);
    }
    static Form ReadForm(BinaryReader br,string name,bool testShrub179,out bool plant179,bool woodOnly=false){
        plant179=false;
        int nv=br.ReadInt32(),nt=br.ReadInt32(),nr=br.ReadInt32();
        if(nv<1||nv>1000000||nt<1||nt>1000000||nr<1||nr>8192||
           br.BaseStream.Length-br.BaseStream.Position<48L*nv+12L*nt+48L*nr)
            throw new InvalidDataException("Plant dimensions");
        var mesh=new Mesh{name=name};
        try{
            var trees=new Matrix4x4[nr];
            mesh.SetVertexBufferParams(nv,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3,0),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4,1),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4,2),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4,2));
            mesh.SetVertexBufferData(br.ReadBytes(nv*12),0,0,nv*12,0);
            var colour179=br.ReadBytes(nv*4);
            mesh.SetVertexBufferData(colour179,0,0,nv*4,1);
            // Check the source bytes before discarding the readable copy.
            // All models sharing a material must satisfy the same contract.
            plant179=testShrub179&&colour179.Length==nv*4;
            for(int i=3;i<colour179.Length&&plant179;i+=4)plant179=colour179[i]==6;
            if(!woodOnly)colour179=null;
            var chart179=br.ReadBytes(nv*32);
            mesh.SetVertexBufferData(chart179,0,0,nv*32,2);
            plant179&=chart179.Length==nv*32;
            for(int i=24;i<chart179.Length&&plant179;i+=32)
                plant179=BitConverter.ToInt64(chart179,i)==0L;
            chart179=null;
            var indexData=br.ReadBytes(nt*12);
            if(woodOnly){
                int carry=0;
                for(int h=0;h<indexData.Length;h+=12){
                    int first=BitConverter.ToInt32(indexData,h);
                    if(colour179[first*4+3]==5)continue;
                    if(h!=carry)System.Buffer.BlockCopy(indexData,h,indexData,carry,12);
                    carry+=12;
                }
                if(carry<=0)throw new InvalidDataException("Missing pine trunk");
                nt=carry/12;
            }
            mesh.SetIndexBufferParams(nt*3,IndexFormat.UInt32);
            mesh.SetIndexBufferData(indexData,0,0,nt*12);
            mesh.subMeshCount=1;
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,nt*3){vertexCount=nv});
            mesh.RecalculateBounds();
            bool order178=nv>300000;
#if CAMPUS_QA
            order178&=!Walk.HasArg("-oldlayout178");
#endif
            if(order178)mesh.OptimizeReorderVertexBuffer();
            var cover=Volume178.Describe(mesh);
            if(!Application.isEditor)mesh.UploadMeshData(true);
            for(int j=0;j<nr;j++){
                var xf=Matrix4x4.identity;
                for(int r=0;r<3;r++)for(int c=0;c<4;c++)xf[r,c]=br.ReadSingle();
                trees[j]=xf;
            }
            return new Form{mesh=mesh,trees=trees,hull178=cover};
        }catch{Destroy(mesh);throw;}
    }
    // Full authoring meshes including the original split normals, corner UVs,
    // alpha, roughness and GL normal maps. A missing asset leaves the existing
    // canopy in place. No scene or camera coordinates are generated here.
    void ReadPines(){
        TextAsset raw=Resources.Load<TextAsset>("LMPines");
        if(!raw)return;
        try{
            using(var br=new BinaryReader(new MemoryStream(raw.bytes,false))){
                if(br.ReadUInt32()!=0x31384e50u||br.ReadInt32()!=2||br.ReadInt32()!=PineNames.Length)
                    throw new InvalidDataException("Pine header");
                pines=new Form[2];
                for(int i=0;i<pines.Length;i++){
                    pines[i]=ReadForm(br,i==0?"常绿 · 幼松 B":"常绿 · 幼松 C",false,out _,solid1710&&evergreen1710);
                }
                pineMaps=new Texture2D[PineNames.Length];
                for(int i=0;i<pineMaps.Length;i++){
                    int length=br.ReadInt32();
                    if(length<=0||length>br.BaseStream.Length-br.BaseStream.Position)
                        throw new InvalidDataException("Pine map");
                    bool linear=i!=0&&i!=3;
                    var tex=new Texture2D(2,2,TextureFormat.RGBA32,true,linear){name=PineNames[i]};
                    pineMaps[i]=tex;
                    if(!tex.LoadImage(br.ReadBytes(length),false))throw new InvalidDataException("Pine PNG");
                    tex.wrapMode=TextureWrapMode.Repeat;
                    tex.filterMode=FilterMode.Trilinear;
                    tex.anisoLevel=8;
                    Shader.SetGlobalTexture(PineNames[i],tex);
                }
                if(br.BaseStream.Position!=br.BaseStream.Length)throw new InvalidDataException("Pine data");
            }
        }catch(Exception ex){
            Debug.LogWarning("Pine resource unavailable: "+ex.Message);
            ReleasePines();
        }finally{Resources.UnloadAsset(raw);}
    }
    void ReleasePines(){
        if(pines!=null)foreach(var f in pines)if(f!=null&&f.mesh)Destroy(f.mesh);
        if(pineMaps!=null)foreach(var tex in pineMaps)if(tex)Destroy(tex);
        pines=null;pineMaps=null;
    }
    static Texture2D LinearMap(BinaryReader br,int width,int height,int length,TextureFormat fmt){
        if(width<=0||height<=0||width>8192||height>8192||length<1||
           length>br.BaseStream.Length-br.BaseStream.Position||!SystemInfo.SupportsTextureFormat(fmt))
            throw new InvalidDataException("Linear plant texture");
        var t=new Texture2D(width,height,fmt,true,true);
        try{
            t.SetPixelData(br.ReadBytes(length),0);
            t.Apply(true,fmt!=TextureFormat.R16);
            t.wrapMode=TextureWrapMode.Repeat;
            t.filterMode=FilterMode.Trilinear;
            t.anisoLevel=8;
            return t;
        }catch{Destroy(t);throw;}
    }
    static Texture2D ReadMap(BinaryReader br,int channel){
        int storage=br.ReadInt32(),w=br.ReadInt32(),h=br.ReadInt32(),length=br.ReadInt32();
        if(length<=0||length>br.BaseStream.Length-br.BaseStream.Position)
            throw new InvalidDataException("Planting bitmap");
        if(storage==0){
            var map=new Texture2D(2,2,TextureFormat.RGBA32,true,channel!=0);
            try{
                if(!map.LoadImage(br.ReadBytes(length),false)||map.width!=w||map.height!=h)
                    throw new InvalidDataException("Planting PNG or JPEG");
                map.wrapMode=TextureWrapMode.Repeat;
                map.filterMode=FilterMode.Trilinear;
                map.anisoLevel=8;
                return map;
            }catch{Destroy(map);throw;}
        }
        TextureFormat fmt=channel<2?
          (storage==3?TextureFormat.RGBA64:storage==1?TextureFormat.RGBAHalf:TextureFormat.RGBAFloat):
          (storage==3?TextureFormat.R16:storage==1?TextureFormat.RHalf:TextureFormat.RFloat);
        return LinearMap(br,w,h,length,fmt);
    }
    void ReadPlanting(){
        TextAsset raw=Resources.Load<TextAsset>("LMPlanting");
        if(!raw)return;
        if(!canopy){Resources.UnloadAsset(raw);return;}
        try{
            using(var br=new BinaryReader(new MemoryStream(raw.bytes,false))){
                uint id=br.ReadUInt32();
                int n=br.ReadInt32(),maps=br.ReadInt32(),rows=br.ReadInt32();
                if(id!=0x31374250u||n!=7||maps!=12||rows<1||rows>128)
                    throw new InvalidDataException("Planting header");
                if(solid1710){
                    // Skip superseded maps and meshes; the bark tangents
                    // and roughness immediately after them remain in use.
                    void Pass(long size){
                        if(size<=0 || size>br.BaseStream.Length-br.BaseStream.Position)
                            throw new InvalidDataException("Archived foliage extent");
                        br.BaseStream.Position+=size;
                    }
                    for(int j=0;j<n;j++){
                        br.ReadInt32();
                        int vertices=br.ReadInt32(),triangles=br.ReadInt32(),roots=br.ReadInt32();
                        if(vertices<1||triangles<1||roots<1)throw new InvalidDataException("Archived planting dimensions");
                        Pass(vertices*48L+triangles*12L+roots*48L);
                    }
                    for(int j=0;j<maps;j++){Pass(12);Pass(br.ReadInt32());}
                }else{
                shrubs=new Form[n];
                shrubMaps=new Texture2D[maps];
                shrubMaterials=new Material[maps/4];
                for(int j=0;j<shrubMaterials.Length;j++)
                    shrubMaterials[j]=new Material(canopy){name="林下灌木 "+(j+2),enableInstancing=true};
                bool fast179=SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D11 &&
                    canopy.shader.name=="Luming/Branch";
#if CAMPUS_QA
                fast179&=!Walk.HasArg("-noPlantFast179");
#endif
                for(int j=0;j<n;j++){
                    int slot=br.ReadInt32();
                    shrubs[j]=ReadForm(br,"实景灌木 "+j,true,out bool matches179);
                    fast179&=matches179;
                    shrubs[j].plantedShrub=shrubMaterials[slot];
                }
                if(fast179)foreach(var mat in shrubMaterials)mat.EnableKeyword("LM_PLANT_179");
#if CAMPUS_QA
                Debug.Log("LM179 plant variant "+(fast179?"on":"off"));
#endif
                for(int j=0;j<maps;j++){
                    int channel=j%4;
                    Texture2D map=shrubMaps[j]=ReadMap(br,channel);
                    map.name="林下灌木 "+(j/4+2)+" "+PineNames[3+channel];
                    shrubMaterials[j/4].SetTexture(PineNames[3+channel],map);
                }
                }
                for(int j=0;j<rows;j++){
                    int nv=br.ReadInt32(),nr=br.ReadInt32(),count=br.ReadInt32();
                    if(nv<=0||nv>2000000||nr<=0||nr>nv||count<1||count>8192)
                        throw new InvalidDataException("Growth profile");
                    var bark=new Bark{vertices=nv,index=new int[nr],tangent=new Vector4[nr]};
                    for(int k=0;k<count;k++){
                        var key=RootKey(br.ReadSingle(),br.ReadSingle());
                        profiles[key]=bark;
                    }
                    for(int k=0;k<nr;k++){
                        int ix=br.ReadInt32();
                        if(ix<0||ix>=nv)throw new InvalidDataException("Bark index");
                        bark.index[k]=ix;
                        bark.tangent[k]=new Vector4(br.ReadSingle(),br.ReadSingle(),br.ReadSingle(),-1f);
                    }
                }
                int width=br.ReadInt32(),height=br.ReadInt32();
                barkRough=LinearMap(br,width,height,checked(width*height*4),TextureFormat.RFloat);
                barkRough.name="沿干树皮 · 粗糙度";
                Shader.SetGlobalTexture("_LMBarkRough",barkRough);
                if(br.BaseStream.Position!=br.BaseStream.Length)throw new InvalidDataException("Planting data");
            }
        }catch(Exception ex){
            Debug.LogWarning("Planting resource unavailable: "+ex.Message);
            ReleasePlanting();
        }finally{Resources.UnloadAsset(raw);}
    }
    void ReleasePlanting(){
        if(shrubMaterials!=null)foreach(var mat in shrubMaterials)if(mat)Destroy(mat);
        if(shrubMaps!=null)foreach(var map in shrubMaps)if(map)Destroy(map);
        if(shrubs!=null)foreach(var f in shrubs)if(f!=null&&f.mesh)Destroy(f.mesh);
        if(barkRough)Destroy(barkRough);
        shrubs=null;shrubMaps=null;shrubMaterials=null;barkRough=null;
        profiles.Clear();
    }
    void ReleaseGarden(){
        if(garden)Destroy(garden);
        if(gardenMaterial)Destroy(gardenMaterial);
        if(gardenMaps!=null)foreach(var tex in gardenMaps)if(tex)Destroy(tex);
        garden=null;
        gardenMaterial=null;
        gardenMaps=null;
    }
    // Preserve the small tree's independent branch chart. Trunk and blade
    // retain their original UVMap. Missing companions use the GT15 fallback.
    // Preserve the source alpha and all effective UVs. One lookup applies
    // to the same leaf border in colour, depth, and the sun camera.
    void PrepareMargins178(Texture2D map){
        if(map.format!=TextureFormat.R16||map.width!=1024||map.height!=1024)return;
        var bytes=Resources.Load<TextAsset>("LM178Margin");
        if(!bytes)return;
        var trim=new Texture2D(2,2,TextureFormat.RGBA32,false,true);
        try{
            if(!trim.LoadImage(bytes.bytes,false)||trim.width!=map.width||trim.height!=map.height)
                throw new InvalidDataException("Margin chart");
            var cut=trim.GetPixels32();
            var a=map.GetPixelData<ushort>(0);
            if(a.Length!=cut.Length)throw new InvalidDataException("Margin channel");
            for(int i=0;i<a.Length;i++)
                if(cut[i].r!=255)a[i]=(ushort)((a[i]*cut[i].r+127)/255);
            map.Apply(true,true);
            Debug.Log("LuMing garden margins: 14 blade outlines");
        }catch(Exception e){
            Debug.LogWarning("Margin field unavailable: "+e.Message);
        }finally{
            Resources.UnloadAsset(bytes);
            Destroy(trim);
        }
    }
    Form ReadSmallTree(){
        if(!canopy)return null;
        TextAsset resource=Resources.Load<TextAsset>("LMGardenForm");
        if(!resource)return null;
        try{
            Form result;
            using(var br=new BinaryReader(new MemoryStream(resource.bytes,false))){
                if(br.ReadUInt32()!=0x31374647u)throw new InvalidDataException("Garden mesh");
                result=ReadForm(br,"庭树 · 原生枝叶与双 UV");
                garden=result.mesh;
                if(br.BaseStream.Position!=br.BaseStream.Length)throw new InvalidDataException("Garden geometry");
            }
            Resources.UnloadAsset(resource);
            resource=Resources.Load<TextAsset>("LMGardenPBR");
            if(!resource)throw new InvalidDataException("Garden maps missing");
            using(var br=new BinaryReader(new MemoryStream(resource.bytes,false))){
                if(br.ReadUInt32()!=0x31374d47u||br.ReadInt32()!=GardenNames.Length)
                    throw new InvalidDataException("Garden textures");
                gardenMaps=new Texture2D[GardenNames.Length];
                gardenMaterial=new Material(canopy){name="小冠庭树 · 树干与枝叶",enableInstancing=true};
                for(int i=0;i<gardenMaps.Length;i++){
                    int channel=i<3?i:i<7?i-3:i-7;
                    var tex=gardenMaps[i]=ReadMap(br,channel);
                    if(i==6)PrepareMargins178(tex);
                    tex.name="小冠庭树 "+GardenNames[i];
                    gardenMaterial.SetTexture(GardenNames[i],tex);
                }
                if(br.BaseStream.Position!=br.BaseStream.Length)throw new InvalidDataException("Garden channels");
            }
            Debug.Log("LuMing small trees: "+result.trees.Length+", original vertices "+garden.vertexCount);
            return result;
        }catch(Exception ex){
            Debug.LogWarning("Garden source unavailable: "+ex.Message);
            ReleaseGarden();
            return null;
        }finally{if(resource)Resources.UnloadAsset(resource);}
    }
    Form ReadGarden(){
        var raw=Resources.Load<TextAsset>("LMGarden");
        if(!raw)return null;
        try{
            using(var reader=new BinaryReader(new MemoryStream(raw.bytes,false))){
                if(reader.ReadUInt32()!=0x35315447u)return null; // GT15
                int nv=reader.ReadInt32(),nt=reader.ReadInt32(),nr=reader.ReadInt32();
                if(nv<=0||nt<=0||nr<=0||nv>500000||nt>600000||nr>8192||
                   reader.BaseStream.Length!=16L+32L*nv+12L*nt+48L*nr)return null;
                garden=new Mesh{name="庭树 · 原枝叶"};
                garden.SetVertexBufferParams(nv,
                    new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3,0),
                    new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4,1),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4,2));
                garden.SetVertexBufferData(reader.ReadBytes(nv*12),0,0,nv*12,0);
                garden.SetVertexBufferData(reader.ReadBytes(nv*4),0,0,nv*4,1);
                garden.SetVertexBufferData(reader.ReadBytes(nv*16),0,0,nv*16,2);
                garden.SetIndexBufferParams(nt*3,IndexFormat.UInt32);
                garden.SetIndexBufferData(reader.ReadBytes(nt*12),0,0,nt*12);
                garden.subMeshCount=1;
                garden.SetSubMesh(0,new SubMeshDescriptor(0,nt*3){vertexCount=nv});
                garden.RecalculateBounds();
                var roots=new Matrix4x4[nr];
                for(int j=0;j<nr;j++){
                    var m=Matrix4x4.identity;
                    for(int r=0;r<3;r++)for(int c=0;c<4;c++)m[r,c]=reader.ReadSingle();
                    roots[j]=m;
                }
                return new Form{mesh=garden,trees=roots};
            }
        }finally{Resources.UnloadAsset(raw);}
    }
    // A single shared lookup, allocated once. No per-plant authoring objects.
    Texture2D cells1710;
    Material measured1710,previous1710;
    // The depth-writing leaf program prevents normal early depth rejection.
    // Never assign it to a distant tile. Campus tiles are static in world space.
    // 10.1*(.68+.40*.990) = 10.87 m for the widest shrub in this edition.
    // Material changes are outside the support of the fade, with hysteresis
    // and a guard band for moving between render updates / shifted lenses.
    struct LeafTile1710 {
        public MeshRenderer target;
        public Bounds area;
        public bool attached;
    }
    readonly List<LeafTile1710> readers1710=new List<LeafTile1710>(56);
    Vector3 lastCellEye1710;
    bool cellEyeValid1710;
#if CAMPUS_QA
    bool allTiles1710;
#endif
    void AssignCells1710(Vector3 p){
#if CAMPUS_QA
        if(allTiles1710)return;
#endif
        if(!measured1710)return;
        if(cellEyeValid1710&&(lastCellEye1710-p).sqrMagnitude<.16f)return;
        lastCellEye1710=p;
        cellEyeValid1710=true;
        for(int j=0;j<readers1710.Count;j++){
            var tile=readers1710[j];
            bool active=tile.area.SqrDistance(p)<(tile.attached?15f*15f:12.5f*12.5f);
            if(active==tile.attached || !tile.target)continue;
            tile.target.sharedMaterial=active?measured1710:previous1710;
            tile.attached=active;
            readers1710[j]=tile;
        }
    }
    void LoadCells1710(){
        if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Direct3D11 ||
           SystemInfo.graphicsShaderLevel<45||!SystemInfo.SupportsTextureFormat(TextureFormat.RGBAFloat))return;
#if CAMPUS_QA
        if(Walk.HasArg("-flatShrub1710"))return;
#endif
        var data=Resources.Load<TextAsset>("LM1710Leaf");
        if(!data)return;
        byte[] blob=data.bytes;
        Resources.UnloadAsset(data);
        if(blob.Length!=458752)return;
        cells1710=new Texture2D(1024,28,TextureFormat.RGBAFloat,false,true){
            filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name="LM1710 Leaf cells",hideFlags=HideFlags.DontSave
        };
        cells1710.LoadRawTextureData(blob);
        cells1710.Apply(false,true);
        foreach(MeshFilter f in FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
            Mesh m=f.sharedMesh;
            if(!m||!m.HasVertexAttribute(VertexAttribute.TexCoord2)||!m.name.StartsWith("06_",StringComparison.Ordinal))continue;
            MeshRenderer r=f.GetComponent<MeshRenderer>();
            if(!r||!r.sharedMaterial||r.sharedMaterial.shader.name!="Luming/Canopy")continue;
            if(!measured1710){
                previous1710=r.sharedMaterial;
                measured1710=new Material(previous1710){name="Canopy / measured leaf field",hideFlags=HideFlags.DontSave};
                measured1710.SetTexture("_LM1710Leaf",cells1710);
                measured1710.EnableKeyword("LM_LEAF_CELLS_1710");
            }
            if(r.sharedMaterial!=previous1710)continue;
            readers1710.Add(new LeafTile1710{target=r,area=r.bounds});
        }
#if CAMPUS_QA
        if(Walk.HasArg("-allTiles1710")){
            foreach(var tile in readers1710)tile.target.sharedMaterial=measured1710;
            allTiles1710=true;
        }
        Debug.Log("LM1710 canopies groups="+readers1710.Count+" field="+blob.Length);
#endif
    }
    void ReleaseCells1710(){
        foreach(var tile in readers1710)
            if(tile.target && tile.target.sharedMaterial==measured1710)tile.target.sharedMaterial=previous1710;
        readers1710.Clear();
        if(measured1710)Destroy(measured1710);
        if(cells1710)Destroy(cells1710);
    }

    Texture3D tips1710;
    static readonly int TipOn1710=Shader.PropertyToID("_LMTipOn1710");
    static readonly int TipData1710=Shader.PropertyToID("_LMTipVolume1710");
    void LoadTips1710(){
        Shader.SetGlobalFloat(TipOn1710,0);
        if(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Direct3D11 ||
           !SystemInfo.supports3DTextures||SystemInfo.maxTexture3DSize<256)return;
#if CAMPUS_QA
        if(Walk.HasArg("-noTips1710"))return;
#endif
        var data=Resources.Load<TextAsset>("LM1710Tip");
        if(!data)return;
        var bytes=data.bytes;
        Resources.UnloadAsset(data);
        if(bytes.Length!=256*256*32*4)return;
        // The texture holds linear moments. The ordinary SRGB conversion
        // would corrupt normals as well as coverage at the tips.
        tips1710=new Texture3D(256,256,32,UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm,
            UnityEngine.Experimental.Rendering.TextureCreationFlags.MipChain){
            name="LM1710 Gate tips",hideFlags=HideFlags.DontSave,
            filterMode=FilterMode.Trilinear,wrapMode=TextureWrapMode.Repeat
        };
        tips1710.SetPixelData(bytes,0);tips1710.Apply(true,true);
        Shader.SetGlobalTexture(TipData1710,tips1710);
        Shader.SetGlobalFloat(TipOn1710,1);
#if CAMPUS_QA
        Debug.Log("LM1710 active gate volume, levels="+tips1710.mipmapCount);
#endif
    }
    void ReleaseTips1710(){
        if(!tips1710)return;
        if(Shader.GetGlobalTexture(TipData1710)==tips1710){
            Shader.SetGlobalFloat(TipOn1710,0);
            Shader.SetGlobalTexture(TipData1710,null);
        }
        Destroy(tips1710);
    }
    // Native geometry of the flower beds. Store each botanical form once and
    // place it with the original Blender matrices. No GameObject per petal.
    sealed class FlowerForm1710 {
        public string name;
        public Mesh[] strata;
        public Matrix4x4[] placements;
        public Bounds[] extent;
        public Bounds[] cluster;
        public const int stride=24;
        public int kind;
        public float separation,maxRadius,maxStretch;
    }
    const int Signature1710=0x31464d4c;
    static readonly int FlowerReady1710=Shader.PropertyToID("_LM3DBeds1710");
    FlowerForm1710[] nursery1710;
    Material flowers1710;
    Texture2D cuticle1710;
    bool solid1710,evergreen1710;
    bool rangePacking1710=true;
    int floralCount1710,floralGroups1710;
    readonly Matrix4x4[][] floralWork1710={new Matrix4x4[256],new Matrix4x4[256],new Matrix4x4[256],new Matrix4x4[256],new Matrix4x4[256],new Matrix4x4[256]};
    readonly int[] floralSizes1710=new int[6];
    // The payload has no variable semantic channels. A vertex stores its 3D
    // position, leaf ink, baked occlusion with normal, and local tissue UV.
    // These secondary indices select the entire curved front of a verified
    // shell. At close range the finite thickness and rim are always retained.
    // An edited or unfamiliar mesh simply uses the original when in doubt.
    static int[] SurfaceIndices1710(byte[] vertices,byte[] bytes,int width,out float separation) {
        separation=0f;
        int[] index=new int[bytes.Length/width];
        if(width==2){
            var shortIndex=new ushort[index.Length];
            Buffer.BlockCopy(bytes,0,shortIndex,0,bytes.Length);
            for(int j=0;j<index.Length;j++)index[j]=shortIndex[j];
        }else Buffer.BlockCopy(bytes,0,index,0,bytes.Length);
        int nt=index.Length/3,nv=vertices.Length/24;
        var bottom=new int[nt+1]; bottom[nt]=nv;
        for(int j=nt-1;j>=0;j--){
            int k=3*j;
            bottom[j]=Math.Min(bottom[j+1],Math.Min(index[k],Math.Min(index[k+1],index[k+2])));
        }
        int from=0,used=0,last=-1;
        for(int j=0;j<nt;j++){
            int k=3*j;
            last=Math.Max(last,Math.Max(index[k],Math.Max(index[k+1],index[k+2])));
            if(last>=nv || bottom[j]<0)throw new InvalidDataException("Leaf index");
            if(last>=bottom[j+1])continue;
            int first=bottom[from],span=last-first+1;
            int end=k+3,baseIndex=from*3,keep=end-baseIndex;
            int role=vertices[24*first+15];
            if((role==1||role==2||role==6||role==11)&&span>=10&&span<=256&&(span&1)==0){
                int side=span/2,mid=first+side;
                int split=baseIndex;
                while(split<end && index[split]<mid && index[split+1]<mid && index[split+2]<mid)split+=3;
                int cut=split-baseIndex;
                bool ok=cut>=6 && 2*cut<keep;
                for(int h=0;ok && h<cut;h+=3){
                    ok=index[baseIndex+h]+side==index[split+h] &&
                        index[baseIndex+h+2]+side==index[split+h+1] &&
                        index[baseIndex+h+1]+side==index[split+h+2];
                }
                for(int h=split+cut;ok && h<end;h+=3){
                    int a=index[h],b=index[h+1],c=index[h+2];
                    ok=(a<mid || b<mid || c<mid) && (a>=mid || b>=mid || c>=mid);
                }
                float max2=0f;
                for(int h=0;ok && h<side;h++){
                    int a=24*(first+h),b=24*(mid+h);
                    ok=vertices[a+15]==role && vertices[b+15]==role &&
                        vertices[a+20]==vertices[b+20] && vertices[a+21]==vertices[b+21] &&
                        vertices[a+22]==vertices[b+22];
                    float dx=BitConverter.ToSingle(vertices,a)-BitConverter.ToSingle(vertices,b);
                    float dy=BitConverter.ToSingle(vertices,a+4)-BitConverter.ToSingle(vertices,b+4);
                    float dz=BitConverter.ToSingle(vertices,a+8)-BitConverter.ToSingle(vertices,b+8);
                    float d2=dx*dx+dy*dy+dz*dz;
                    ok&=d2<.000001f;
                    max2=Mathf.Max(d2,max2);
                }
                if(ok){
                    keep=cut;
                    separation=Mathf.Max(separation,Mathf.Sqrt(max2));
                }
            }
            if(used!=baseIndex)Array.Copy(index,baseIndex,index,used,keep);
            used+=keep;
            from=j+1;
        }
        if(used*10>9*index.Length || separation<=0f){separation=0f;return null;}
        Array.Resize(ref index,used);
        return index;
    }


    static Mesh OrganShape1710(BinaryReader r,string name,FlowerForm1710 accelerated){
        int nv=r.ReadInt32(),nt=r.ReadInt32();
        if(nv<3||nv>550000||nt<1||nt>900000)throw new InvalidDataException("Botany vertex header");
        Vector3 centre=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        Vector3 span=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
        var mesh=new Mesh{name=name,hideFlags=HideFlags.DontSave};
        mesh.SetVertexBufferParams(nv,
            new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.UNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.UNorm8,4));
        var vertices=r.ReadBytes(24*nv);
        int width=nv<=65535?2:4;
        var indices=r.ReadBytes(3*width*nt);
        if(vertices.Length!=24*nv||indices.Length!=3*width*nt)throw new EndOfStreamException("Short flower form");
        const MeshUpdateFlags fast=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontNotifyMeshUsers;
        mesh.SetVertexBufferData(vertices,0,0,vertices.Length,0,fast);
        int second=0;
        if(accelerated!=null){
            int[] slim=SurfaceIndices1710(vertices,indices,width,out accelerated.separation);
            if(slim!=null){
                second=slim.Length;
                int dest=indices.Length;
                Array.Resize(ref indices,dest+second*width);
                if(width==2){
                    ushort[] compact=new ushort[second];
                    for(int j=0;j<second;j++)compact[j]=(ushort)slim[j];
                    Buffer.BlockCopy(compact,0,indices,dest,second*2);
                }else Buffer.BlockCopy(slim,0,indices,dest,second*4);
            }
        }
        mesh.SetIndexBufferParams(3*nt+second,width==2?IndexFormat.UInt16:IndexFormat.UInt32);
        mesh.SetIndexBufferData(indices,0,0,indices.Length,fast);
        mesh.subMeshCount=second>0?2:1;
        var bb=new Bounds(centre,span);
        mesh.SetSubMesh(0,new SubMeshDescriptor(0,3*nt,MeshTopology.Triangles){bounds=bb,vertexCount=nv},fast);
        if(second>0){
            mesh.SetSubMesh(1,new SubMeshDescriptor(3*nt,second,MeshTopology.Triangles){bounds=bb,vertexCount=nv},fast);
        }
        mesh.bounds=bb;
        mesh.UploadMeshData(true);
        return mesh;
    }
    static Bounds FlowerBox1710(Bounds local,Matrix4x4 m){
        var r=local.extents;
        var f=new Vector3(Mathf.Abs(m.m00)*r.x+Mathf.Abs(m.m01)*r.y+Mathf.Abs(m.m02)*r.z,
                  Mathf.Abs(m.m10)*r.x+Mathf.Abs(m.m11)*r.y+Mathf.Abs(m.m12)*r.z,
                  Mathf.Abs(m.m20)*r.x+Mathf.Abs(m.m21)*r.y+Mathf.Abs(m.m22)*r.z);
        return new Bounds(m.MultiplyPoint3x4(local.center),2f*f+new Vector3(.144f,.094f,.121f));
    }
    void ReadNursery1710(){
        Shader.SetGlobalFloat(FlowerReady1710,0f);
        if(!SystemInfo.supportsInstancing||!SystemInfo.supports32bitsIndexBuffer)return;
#if CAMPUS_QA
        if(Walk.HasArg("-noOrgans1710"))return;
        rangePacking1710=!Walk.HasArg("-fullShells1710");
#if CAMPUS_QA
        coarse1710=!Walk.HasArg("-exactField1710");
#endif
#endif
        var planting=Resources.Load<TextAsset>("LM1710Flowers");
        var master=Resources.Load<Material>("Petals1710");
        if(!planting||!master||!master.shader.isSupported){
            if(planting)Resources.UnloadAsset(planting);return;
        }
        try{
            using(var r=new BinaryReader(new MemoryStream(planting.bytes,false))){
                int tag=r.ReadInt32(),n=r.ReadInt32(),instances=r.ReadInt32(),unit=r.ReadInt32();
                if(tag!=Signature1710||n<30||n>256||unit!=24||instances<1000)throw new InvalidDataException("Botany header");
                nursery1710=new FlowerForm1710[n];
                int total=0;
                for(int k=0;k<n;k++){
                    var row=new FlowerForm1710();
                    nursery1710[k]=row;
                    row.kind=r.ReadInt32();
                    if(row.kind==17)evergreen1710=true;
                    int count=r.ReadInt32();
                    int length=r.ReadInt32();
                    if(count<1||count>128000||length<1||length>256)throw new InvalidDataException("Planting profile");
                    row.name=System.Text.Encoding.UTF8.GetString(r.ReadBytes(length));
                    row.strata=new Mesh[3];
                    for(int a=0;a<3;a++){
                        bool slim=rangePacking1710 && a==0 && (row.kind==6||row.kind==7||row.kind==8||
                            row.kind==9||row.kind==11||row.kind==15);
                        row.strata[a]=OrganShape1710(r,row.name+" · "+a,slim?row:null);
                    }
                    var bb=row.strata[0].bounds;
                    bb.Encapsulate(row.strata[1].bounds);
                    bb.Encapsulate(row.strata[2].bounds);
                    row.placements=new Matrix4x4[count];row.extent=new Bounds[count];
                    for(int j=0;j<count;j++){
                        var m=Matrix4x4.identity;
                        for(int h=0;h<3;h++)for(int i=0;i<4;i++)m[h,i]=r.ReadSingle();
                        row.placements[j]=m;
                        row.extent[j]=FlowerBox1710(bb,m);
                        if(row.separation>0f){
                            row.maxRadius=Mathf.Max(row.maxRadius,row.extent[j].extents.magnitude);
                            // Largest eigenvalue of M' M is bounded by its
                            // maximum absolute row sum even under skew.
                            var x=new Vector3(m.m00,m.m10,m.m20);
                            var y=new Vector3(m.m01,m.m11,m.m21);
                            var z=new Vector3(m.m02,m.m12,m.m22);
                            float xy=Mathf.Abs(Vector3.Dot(x,y)),xz=Mathf.Abs(Vector3.Dot(x,z)),yz=Mathf.Abs(Vector3.Dot(y,z));
                            float bound=Mathf.Max(x.sqrMagnitude+xy+xz,Mathf.Max(y.sqrMagnitude+xy+yz,z.sqrMagnitude+xz+yz));
                            row.maxStretch=Mathf.Max(row.maxStretch,Mathf.Sqrt(bound));
                        }
                    }
                    // The binary is spatially sorted. A single conservative
                    // block test rejects many plantings well outside the view,
                    // including the 77k young leaf tips on the trimmed bed.
                    const int stride=FlowerForm1710.stride;
                    row.cluster=new Bounds[(count+stride-1)/stride];
                    for(int j=0;j<row.cluster.Length;j++){
                        var b=row.extent[j*stride];
                        int end=Math.Min(count,(j+1)*stride);
                        for(int h=j*stride+1;h<end;h++)b.Encapsulate(row.extent[h]);
                        row.cluster[j]=b;
                    }
#if CAMPUS_QA
                    if(rangePacking1710&&row.separation>0f){
                        var m0=row.strata[0];
                        Debug.Log("LM1710 surface "+row.kind+" "+m0.GetIndexCount(0)/3+" "+m0.GetIndexCount(1)/3+
                            " "+row.separation.ToString("F7",System.Globalization.CultureInfo.InvariantCulture));
                    }
#endif
                    total+=count;
                }
                int size=r.ReadInt32();
                if(size<128||size>7893000||r.BaseStream.Position+size!=r.BaseStream.Length)
                    throw new InvalidDataException("Missing epidermis lookup");
                cuticle1710=new Texture2D(2,2,TextureFormat.RGBA32,true,true){
                    name="叶脉、叶肉与花瓣光泽",anisoLevel=3,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,
                    hideFlags=HideFlags.DontSave};
                if(!cuticle1710.LoadImage(r.ReadBytes(size),true)||cuticle1710.width!=1024||cuticle1710.height!=1024)
                    throw new InvalidDataException("Mismatched epidermis lookup");
                if(r.BaseStream.Position!=r.BaseStream.Length||total!=instances)throw new InvalidDataException("Truncated nursery");
                flowers1710=new Material(master){enableInstancing=true,hideFlags=HideFlags.DontSave};
                flowers1710.SetTexture("_LMTissue1710",cuticle1710);
                solid1710=true;
                Shader.SetGlobalFloat(FlowerReady1710,1f);
                Debug.Log("LM1710 true leaves "+n+" forms, "+total+" instances");
            }
        }catch(Exception e){
            ReleaseNursery1710();
            Debug.LogError("Botany 17.10: "+e);
        }finally{Resources.UnloadAsset(planting);}
    }
    void ReleaseNursery1710(){
        solid1710=evergreen1710=false;
        Shader.SetGlobalFloat(FlowerReady1710,0f);
        if(flowers1710)Destroy(flowers1710);
        if(cuticle1710)Destroy(cuticle1710);
        flowers1710=null;cuticle1710=null;
        if(nursery1710!=null)foreach(var row in nursery1710)
            if(row!=null&&row.strata!=null)foreach(var mesh in row.strata)if(mesh)Destroy(mesh);
        nursery1710=null;
    }
    void Publish1710(FlowerForm1710 row,int bin){
        int count=floralSizes1710[bin];
        if(count==0)return;
        bool lit=bin==0||bin>=3||(row.kind==17||row.kind==18)&&bin==1;
        var mesh=row.strata[bin>=3?0:bin];
        Graphics.DrawMeshInstanced(mesh,bin>=4?1:0,flowers1710,floralWork1710[bin],count,null,
             bin==3||bin==5?ShadowCastingMode.ShadowsOnly:lit&&owner.Quality==2?ShadowCastingMode.On:ShadowCastingMode.Off,
             true,23,owner.eye,LightProbeUsage.Off,null);
        floralGroups1710++;
        floralCount1710+=count;
        floralSizes1710[bin]=0;
    }
    // Hierarchical conservative frustum classification. Keep original draw order,
    // occluders, per-shoot distance tests, shadow ranges and geometry.
    struct Cut1710 {
        public float x,y,z,d,u,v,w;
    }
    readonly Cut1710[] cuts1710=new Cut1710[6];
    bool coarse1710=true;
    void PrepareCuts1710(){
        for(int j=0;j<6;j++){
            Plane pl=planes[j];Vector3 a=pl.normal;
            cuts1710[j]=new Cut1710{x=a.x,y=a.y,z=a.z,d=pl.distance,
                u=Mathf.Abs(a.x),v=Mathf.Abs(a.y),w=Mathf.Abs(a.z)};
        }
    }
    // A negative result is outside, zero inside. Otherwise the bits say
    // exactly which planes can still split this group of 24 instances.
    int Mask1710(Bounds group){
        Vector3 c=group.center,e=group.extents;
        int mask=0;
        for(int j=0;j<6;j++){
            ref Cut1710 p=ref cuts1710[j];
            float d=p.x*c.x+p.y*c.y+p.z*c.z+p.d;
            float span=e.x*p.u+e.y*p.v+e.z*p.w+.003f;
            if(d < -span)return -1;
            if(d <= span)mask|=1<<j;
        }
        return mask;
    }
    bool Straddler1710(Bounds box,int mask){
        Vector3 c=box.center,e=box.extents;
        for(int j=0;j<6;j++){
            if((mask&(1<<j))==0)continue;
            ref Cut1710 p=ref cuts1710[j];
            float d=p.x*c.x+p.y*c.y+p.z*c.z+p.d+
                    e.x*p.u+e.y*p.v+e.z*p.w;
            if(d < -.002f)return false;
            if(d <= .002f)return GeometryUtility.TestPlanesAABB(planes,box);
        }
        return true;
    }
    // A child can never cast into view when its inflated *entire* block
    // fails the same swept test. Do not reject grazing shadow casters.
    bool GroupShade1710(Bounds box,Vector3 forward){
        box.Expand(.02f);
        return CastsIntoView178(box,forward);
    }

    void DrawBeds1710(Vector3 p,bool sunny,Vector3 forward,bool shadeTest,bool decks){
        // No rings of scene objects move with the user. AABB tests include the
        // full sway envelope. Shared matrix buffers are reused after submission.
        int quality=owner.Quality;
        float near=quality==2?12f:quality==1?9f:6f;
        float mid=quality==2?32f:quality==1?24f:17f;
        float far=quality==2?233f:quality==1?145f:82f;
        float far2=far*far;
        floralCount1710=0;floralGroups1710=0;
        var camera=owner.eye;
        Vector3 view=camera.transform.forward;
        float pixelsPerMetre=camera.pixelHeight*.5f*Mathf.Abs(camera.projectionMatrix.m11);
        float top=quality==2?40f:6f;
        float dh=Mathf.Max(0f,p.y-top);
        if(coarse1710)PrepareCuts1710();
        float pineReach=quality==2?42f:quality==1?19f:CloseRange(p);
        foreach(var row in nursery1710){
            bool hedge=row.kind==16,conifer=row.kind==17,cedar=row.kind==18;
            if(hedge&&(p.z< -305f||p.z> -270f||Mathf.Abs(p.x)>51f))continue;
            float high=hedge?near*.43f:conifer?near*.69f:near;
            float across=hedge?near*.66f:conifer?mid*.64f:mid;
            float end=hedge?near*.85f:far;
            float a=high*high,b=across*across,c=hedge?end*end:conifer?4761f:far2;
            if(conifer&&pines==null)continue;
            if(cedar){
                // Microgeometry is layered onto the permanent needle and
                // branch network. Grow the inspection range when zoomed in.
                float metres=Mathf.Min(1.68f,Mathf.Max(1f,pixelsPerMetre*(1f/1218f)));
                a=quality==2?9.61f*metres*metres:quality==1?5.29f:2.89f;
                b=quality==2?77.44f*metres*metres:quality==1?44.89f:16f;
            }
            // At walking distance always keep both sides and the seam. Only
            // suppress the extra triangles when the thickest pair in the
            // instance projects below a fraction of a pixel in this camera.
            float twoSided=row.separation>0f&&!camera.orthographic?
                row.maxRadius+(row.separation*row.maxStretch+.00024f)*pixelsPerMetre/.245f:
                float.PositiveInfinity;
            var ext=row.extent;
            for(int block=0;block<row.cluster.Length;block++){
                var coarse=row.cluster[block];
                float d0=coarse.SqrDistance(p);
                if(d0>c)continue;
                if((d0>=a||!sunny)&&!GeometryUtility.TestPlanesAABB(planes,coarse))continue;
                int active=coarse1710?Mask1710(coarse):63;
                if(active<0 && (!sunny||d0>=a||(shadeTest&&!GroupShade1710(coarse,forward))))continue;
                const int stride=FlowerForm1710.stride;
                int endIndex=Math.Min(ext.Length,(block+1)*stride);
                for(int i=block*stride;i<endIndex;i++){
                Bounds box=ext[i];
                Vector3 v=box.center-p;
                float d=v.sqrMagnitude;
                if(d>c)continue;
                // Stagger the distance changes by sprig, never by frame
                // or leaf. Opposite sides do not change silhouette together.
                float budget=cedar?d*(.858f+.285f*((i*37)&63)*(1f/63f)):d;
                int which=budget<a?0:budget<b?1:2;
                bool seen=coarse1710?(active==0||active>0&&Straddler1710(box,active)):GeometryUtility.TestPlanesAABB(planes,box);
                if(seen&&decks&&which>0&&shield178.Hidden(box))seen=false;
                if(!seen){
                    if(which!=0||!sunny||(shadeTest&&!CastsIntoView178(box,forward)))continue;
                    which=3;
                }
                if(rangePacking1710&&conifer){
                    // Grove.cginc fades to zero using the root (not crown
                    // centre). Only skip already invisible roots. Preserve
                    // the special long range of the west stair canopies.
                    var m=row.placements[i];
                    float radius=pineReach;
                    if(pineReach>41f&&WestRow(m))radius+=StairCrown(m)?22f:3f;
                    float dx=m.m03-p.x,dz=m.m23-p.z;
                    float r=dx*dx+dz*dz;
                    if(r+dh*dh>(radius+.02f)*(radius+.02f)&&(!sunny||r>401f))continue;
                }
                if((which==0||which==3) && Vector3.Dot(view,v)>twoSided)which=which==0?4:5;
                int n=floralSizes1710[which]++;
                floralWork1710[which][n]=row.placements[i];
                if(n+1==floralWork1710[which].Length)Publish1710(row,which);
            }
            }
            for(int k=0;k<6;k++)Publish1710(row,k);
        }
#if CAMPUS_QA
        if(Time.frameCount==61)Debug.Log("LM1710 organs: visible + casters "+floralCount1710+" across "+floralGroups1710+" batches");
#endif
    }


    void Awake(){
        ReadNursery1710();
        if(!solid1710)LoadCells1710();
        LoadTips1710();
#if CAMPUS_QA
        legacyGrove176=Walk.HasArg("-groveLegacy");
        fullSun178=Walk.HasArg("-fullSun178");
        withoutHull178=Walk.HasArg("-withoutHull178");
        noDeck178=Walk.HasArg("-noDeck178");
        wideBatches178=Walk.HasArg("-wideBatches178");
        Debug.Log(legacyGrove176?"LM176 GROVE legacy":"LM176 GROVE split");
#endif
        var shape178=Resources.Load<Material>("Fibre178");
        var greens=Resources.Load<Material>("Foliage178");
        if(shape178&&greens&&shape178.shader.isSupported&&greens.shader.isSupported&&SystemInfo.supportsInstancing){
            var field=Resources.Load<TextAsset>("LM178Leaf");
            if(field){
                vein178=new Texture2D(2,2,TextureFormat.RGBA32,true,true){
                    name="Leaf tissues · margin, veins and cuticle",wrapMode=TextureWrapMode.Clamp,
                    filterMode=FilterMode.Trilinear,anisoLevel=8
                };
                if(vein178.LoadImage(field.bytes,true)&&vein178.width==1024&&vein178.height==512){
                    twigs178=new Material(shape178){enableInstancing=true};
                    blades178Material=new Material(greens){enableInstancing=true};
                    blades178Material.SetTexture("_LM178Field",vein178);
                    blades178Material.SetTexture("_LM177Layers",canopy.GetTexture("_LM177Layers"));
                }else Debug.LogWarning("LuMing: leaf field unavailable. Using original fan charts.");
                Resources.UnloadAsset(field);
            }
        }
        ReadCrown();
        var forms=new List<Form>(types);
        if(SystemInfo.supportsInstancing&&SystemInfo.supports32bitsIndexBuffer){
            Form extra=ReadSmallTree()??ReadGarden();
            if(extra!=null)forms.Add(extra);
            ReadPines();
            if(pines!=null)forms.AddRange(pines);
            ReadPlanting();
            if(shrubs!=null&&!solid1710)forms.AddRange(shrubs);
        }
        liveTypes=forms.ToArray();
        var colors=new List<Color32>();
        var indices=new List<int>();
        var chart=new List<Vector4>();
        int mappedForms=0,covered=0,savedControls=0;
        int inflated179=0;
        int groups179=0;long bytes179=0;
#if CAMPUS_QA
        whole179=Walk.HasArg("-whole179");
#endif
        foreach(var form in liveTypes){
            Bark bark=null;
            if(profiles.Count>0&&form.trees.Length>0&&!form.plantedShrub){
                var root=form.trees[0];
                profiles.TryGetValue(RootKey(root.m03,root.m23),out bark);
            }
            int inputCount=form.mesh.vertexCount;
            form.model=SystemInfo.supportsInstancing?Prepare(form,form.mesh,colors,indices,chart,bark):form.mesh;
            if(bark!=null&&bark.vertices==inputCount&&form.model.HasVertexAttribute(VertexAttribute.TexCoord1))mappedForms++;
            savedControls+=inputCount-form.model.vertexCount;
            var box=form.mesh.bounds;
            if(BendEnvelope179(form))inflated179++;
            // CPU-side templates are only used to form bounds, never for
            // later climate or motion. Leave the editable copy untouched.
            if(!Application.isEditor&&form.model.subMeshCount>=3&&form.model.isReadable
#if CAMPUS_QA
               &&!Walk.HasArg("-rawGuide178")
#endif
            )form.model.UploadMeshData(true);
            if(form.plantedShrub)covered+=form.trees.Length;
            var pages=form.pages179;
            if(pages!=null){
                groups179++;
                for(int sub=0;sub<form.model.subMeshCount;sub++)bytes179+=form.model.GetIndexCount(sub)*2L;
                pages.world=new Bounds[pages.local.Length*form.trees.Length];
                for(int root=0;root<form.trees.Length;root++){
                    var m=form.trees[root];
                    Volume178.Project(pages.local,pages.world,root,m,WestRow(m),box,true);
                }
            }
            form.bounds=new Bounds[form.trees.Length];
            bool withHull=form.hull178!=null&&form.hull178.Length!=0&&!form.plantedShrub;
#if CAMPUS_QA
            withHull&=!withoutHull178&&!legacyGrove176;
#endif
            form.world178=withHull?new Bounds[form.trees.Length*form.hull178.Length]:null;
            for(int i=0;i<form.trees.Length;i++){
                var m=form.trees[i];
                var e=box.extents;
                var b=new Bounds(m.MultiplyPoint3x4(box.center), Vector3.zero);

                b.extents=new Vector3(Mathf.Abs(m.m00)*e.x+Mathf.Abs(m.m01)*e.y+Mathf.Abs(m.m02)*e.z,
                    Mathf.Abs(m.m10)*e.x+Mathf.Abs(m.m11)*e.y+Mathf.Abs(m.m12)*e.z,
                    Mathf.Abs(m.m20)*e.x+Mathf.Abs(m.m21)*e.y+Mathf.Abs(m.m22)*e.z);
                b.Expand(.54f);
                // The inward reach of the fifteen crowns is authored in
                // metres. Preserve them around screen edges and in shadows.
                if(WestRow(m)&&m.m03>=-116f&&m.m03<=-42f)
                    b.Expand(new Vector3(0,0,StairCrown(m)?5.5f:3f));
                if(withHull){
                    Volume178.Project(form.hull178,form.world178,i,m,WestRow(m),box,bark!=null);
                    // At the low river bank and the west canopy a reach can
                    // exceed the unbent reference. The coarse test must include it.
                    int n=form.hull178.Length;
                    for(int j=i*n,end=j+n;j<end;j++)b.Encapsulate(form.world178[j]);
                }
                form.bounds[i]=b;
            }
        }
        Debug.Log("LuMing vegetation: growth charts "+mappedForms+", shrubs "+covered+", pine forms "+(pines==null?0:pines.Length));
        Debug.Log("LM178 tapered shoots: "+rounded178+" · retired guides "+savedControls);
        Debug.Log("LM179 native reach "+inflated179);
        Debug.Log("LM179 crown partitions "+groups179+" · index bytes saved "+bytes179);
        profiles.Clear();
    }
    // Keep only the two nearest trees on integrated graphics. Using the third
    // distance as the fade boundary avoids sudden swaps as the player moves.
    float CloseRange(Vector3 p){
        float first=4.85f*4.85f,second=first,third=first;
        foreach(var form in liveTypes)if(!form.plantedShrub)foreach(var m in form.trees){
            float dx=m.m03-p.x,dz=m.m23-p.z;
            float d=dx*dx+dz*dz;
            if(d>=third)continue;
            if(d<first){third=second;second=first;first=d;}
            else if(d<second){third=second;second=d;}
            else third=d;
        }
        // Leave a sub-millimetre margin when squaring this value again for
        // culling. Otherwise ties can enqueue an entirely clipped third mesh.
        return Mathf.Max(0f,Mathf.Sqrt(third)-.0001f);
    }
    // Do not let native culling undo Volume178's screen-edge test.
    // Only west-row and low-bank forms have these world-space displacements.
    // Keep the original local partitions for managed instance and page culling.
    static bool BendEnvelope179(Form form){
#if CAMPUS_QA
        if(Walk.HasArg("-rawBounds179"))return false;
#endif
        Vector3 min=Vector3.zero, max=Vector3.zero;
        foreach(var m in form.trees){
            bool west=WestRow(m)&&m.m03>=-116f&&m.m03<=-24f;
            bool bank=Mathf.Abs(m.m03-27.559f)<.004f&&Mathf.Abs(m.m23+217.034f)<.004f;
            if(!west&&!bank)continue;
            Vector3 extra=west?Vector3.forward*(m.m23> -155f?-2.76f:2.76f):Vector3.down*.512f;
            var inv=m.inverse;
            var reach=inv.MultiplyVector(extra);
            min=Vector3.Min(min,reach);
            max=Vector3.Max(max,reach);
        }
        if(min.sqrMagnitude+max.sqrMagnitude==0)return false;
        // In Editor an unprocessed source mesh can still refer to an asset.
        // Bounds changes are runtime only, even on the unpartitioned path.
        if(Application.isEditor&&form.model==form.mesh)
            form.model=UnityEngine.Object.Instantiate(form.mesh);
        Mesh model=form.model;
        Bounds all=model.bounds;
        all.SetMinMax(all.min+min,all.max+max);
        if(model.isReadable){
            for(int k=0;k<model.subMeshCount;k++){
                var sub=model.GetSubMesh(k);
                var b=sub.bounds;
                b.SetMinMax(b.min+min,b.max+max);
                sub.bounds=b;
                model.SetSubMesh(k,sub,MeshUpdateFlags.DontRecalculateBounds|
                                     MeshUpdateFlags.DontValidateIndices|MeshUpdateFlags.DontNotifyMeshUsers);
            }
        }
        model.bounds=all;
        return true;
    }
    static bool WestRow(Matrix4x4 m){
        return m.m03>=-139f && m.m03<=-18f &&
               ((m.m23>=-147.8f && m.m23<=-147f)||(m.m23>=-163.23f && m.m23<=-162.2f));
    }
    static bool StairCrown(Matrix4x4 m){
        return WestRow(m)&&m.m03< -79f&&m.m03>=(m.m23> -155f?-108f:-116f);
    }
    // Fit one common interval to ALL six half-spaces. A shadow can
    // only be received at box + t*lightForward for a nonnegative t.
    // Infinite extrusion lets the low winter sun reach distant facades.
    bool CastsIntoView178(Bounds box,Vector3 ray) {
        Vector3 c=box.center,e=box.extents;
        float first=0f,last=float.PositiveInfinity;
        for(int j=0;j<6;j++) {
            Plane pl=planes[j];
            Vector3 n=pl.normal;
            float far=Vector3.Dot(n,c)+pl.distance+1.85f+
                Mathf.Abs(n.x)*e.x+Mathf.Abs(n.y)*e.y+Mathf.Abs(n.z)*e.z;
            float v=Vector3.Dot(n,ray);
            if(v>0f){if(far<0f)first=Mathf.Max(first,-far/v);}
            else if(v<0f)last=Mathf.Min(last,-far/v);
            else if(far<0f)return false;
            if(last<first)return false;
        }
        return true;
    }
    bool MightShade178(Form f,int index,Bounds whole,Vector3 forward){
        if(!CastsIntoView178(whole,forward))return false;
        if(f.world178==null)return true;
        int n=f.hull178.Length;
        for(int j=index*n,end=j+n;j<end;j++)
            if(CastsIntoView178(f.world178[j],forward))return true;
        return false;
    }
    void LateUpdate(){
        Visible=0;
#if CAMPUS_QA
        input179=drew179=passes179=0;packets179=0;
#endif
        if(!SystemInfo.supportsInstancing||!canopy||!owner||!owner.eye||!canopy.shader.isSupported){
            OnDisable();return;
        }
        var cam=owner.eye;
        var p=cam.transform.position;
        // In an upper-floor or low aerial view, height above the first fork
        // must not discard all the solid crowns directly below the camera.
        float radius=owner.Quality==2?42f:owner.Quality==1?19f:CloseRange(p);
        Shader.SetGlobalFloat(Radius,radius);
        Shader.SetGlobalFloat(GardenReady,garden?1f:0f);
        Shader.SetGlobalFloat(PinesReady,pines!=null?1f:0f);
        Shader.SetGlobalFloat(ShrubReady,shrubs!=null?1f:0f);
        Shader.SetGlobalFloat(BarkReady,barkRough?1f:0f);
        Shader.SetGlobalFloat(FlowerReady1710,solid1710?1f:0f);
        if(!solid1710)AssignCells1710(p);
        Shader.SetGlobalVector(Eye,new Vector4(p.x,p.y,p.z,1));
        float shade=owner.Quality==2&&p.y<24f?20f:0f;
        Shader.SetGlobalFloat(ShadowRadius,shade);
        float h=Mathf.Max(0,p.y-(owner.Quality==2?40f:6f)),r2=radius*radius-h*h;
        float westR2=owner.Quality==2?(radius+3f)*(radius+3f)-h*h:r2;
        float stairR2=owner.Quality==2?(radius+22f)*(radius+22f)-h*h:r2;
        if(stairR2<=0&&shrubs==null)return;
        GeometryUtility.CalculateFrustumPlanes(cam,planes);
        bool decks=decks178!=null&&decks178.Length>0;
#if CAMPUS_QA
        decks&=!noDeck178&&!legacyGrove176;
#endif
        if(decks)shield178.Select(cam,decks178,solid178);
        // Keep the original path for low, medium, aerial views without
        // branch shadows, and the explicit same-binary QA baseline.
        bool splitSun=shade>0f;
#if CAMPUS_QA
        if(legacyGrove176)splitSun=false;
#endif
        var sun178=owner.key;
        bool rayTest=splitSun&&sun178&&sun178.isActiveAndEnabled&&sun178.type==LightType.Directional;
        bool narrowBatches=splitSun;
#if CAMPUS_QA
        rayTest&=!fullSun178&&!legacyGrove176;
        narrowBatches&=!wideBatches178&&!legacyGrove176;
#endif
        Vector3 forward178=rayTest?sun178.transform.forward:Vector3.zero;
        cover179=decks;
        sunRay179=rayTest;
        direction179=forward178;
        float shade2=shade*shade;
        if(solid1710)DrawBeds1710(p,splitSun,forward178,rayTest,decks);
        foreach(var form in liveTypes){
            bool permanent=form.plantedShrub;
            if(!permanent&&stairR2<=0)continue;
            int count=0,sunCount=0,cameraCount=0;
            for(int i=0;i<form.trees.Length;i++){
                var m=form.trees[i];float dx=m.m03-p.x,dz=m.m23-p.z;
                float d=dx*dx+dz*dz;
                if(!permanent&&d>=r2&&(d>=westR2||!WestRow(m))&&
                   (d>=stairR2||!StairCrown(m)))continue;
                if(!splitSun){
                    if(d>=shade2&&(!GeometryUtility.TestPlanesAABB(planes,form.bounds[i])||
                        !Volume178.MayDraw(planes,form,i)))continue;
                    if(decks&&shade<=0f&&shield178.Hidden(form.bounds[i]))continue;
                    pageDefault179[count]=i; batch[count++]=m;
                    if(count==batch.Length){
                        Draw176(form,batch,count,shade>0&&!permanent?ShadowCastingMode.On:ShadowCastingMode.Off);
                        count=0;
                    }
                    continue;
                }
                // Grove.cginc: outside shade2, groveShadowWeight is zero.
                // Keep the entire 2.7 m transition, not just the opaque core.
                // Only the original canopy cards cast beyond that radius.
                bool near=d<shade2;
                bool casts=near&&!permanent;
                Bounds bounds=form.bounds[i];
                // Inside shade2 the old path bypassed frustum tests. Leave
                // extra margin for wind and the last pixels at screen edges.
                if(near)bounds.Expand(.8f);
                bool seen=GeometryUtility.TestPlanesAABB(planes,bounds)&&Volume178.MayDraw(planes,form,i);
                if(seen&&decks&&shield178.Hidden(bounds))seen=false;
                if(!seen){
                    if(!casts || (rayTest&&!MightShade178(form,i,bounds,forward178)))continue;
                    pageSun179[sunCount]=i; sunOnly176[sunCount++]=m;
                    if(narrowBatches||sunCount==sunOnly176.Length){
                        Draw176(form,sunOnly176,sunCount,ShadowCastingMode.ShadowsOnly);
                        sunCount=0;
                    }
                }else if(casts){
                    // Keep the caster box local to each near tree. Combining a row into
                    // one AABB pushes every branch through every intersected cascade.
                    pageDefault179[count]=i; batch[count++]=m;
                    if(narrowBatches||count==batch.Length){
                        Draw176(form,batch,count,ShadowCastingMode.On);
                        count=0;
                    }
                }else{
                    pageEye179[cameraCount]=i; cameraOnly176[cameraCount++]=m;
                    if(cameraCount==cameraOnly176.Length){
                        Draw176(form,cameraOnly176,cameraCount,ShadowCastingMode.Off);
                        cameraCount=0;
                    }
                }
            }
            if(count!=0)
                Draw176(form,batch,count,shade>0&&!permanent?ShadowCastingMode.On:ShadowCastingMode.Off);
            if(sunCount!=0)Draw176(form,sunOnly176,sunCount,ShadowCastingMode.ShadowsOnly);
            if(cameraCount!=0)Draw176(form,cameraOnly176,cameraCount,ShadowCastingMode.Off);
        }
    }
    // The trunk still has its original box. Camera-only pages can be
    // skipped when all of their possible wind positions are off screen.
    // A page casting into view always survives, including behind the eye.
    readonly int[] pageDefault179=new int[256];
    readonly int[] pageSun179=new int[256];
    readonly int[] pageEye179=new int[256];
    readonly Matrix4x4[] section179=new Matrix4x4[256];
    bool sunRay179;
    Vector3 direction179;
    bool cover179;
#if CAMPUS_QA
    bool whole179;
    [NonSerialized] public long input179,drew179,passes179;
    [NonSerialized] public int packets179;
#endif
    void Pages179(Form form,Matrix4x4[] matrices,int count,ShadowCastingMode mode){
        var pages=form.pages179;
        int[] ids=matrices==batch?pageDefault179:matrices==sunOnly176?pageSun179:pageEye179;
        bool draws=mode!=ShadowCastingMode.ShadowsOnly;
        bool shades=mode!=ShadowCastingMode.Off;
        int step=pages.local.Length;
        for(int s=1;s<step;s++){
            int page=s<pages.firstBlade?s+step-pages.firstBlade:s-pages.firstBlade+1;
            var material=page<pages.firstBlade?twigs178:blades178Material;
            int written=0;
            var job=mode;
            for(int j=0;j<count;j++){
#if CAMPUS_QA
                if(whole179){
                    if(draws||shades)section179[written++]=matrices[j];
                    continue;
                }
#endif
                Bounds box=pages.world[ids[j]*step+page];
                bool view=draws && GeometryUtility.TestPlanesAABB(planes,box);
                if(view&&cover179&&shield178.Hidden(box))view=false;
                bool light=shades&&(view||!sunRay179||CastsIntoView178(box,direction179));
                if(!view&&!light)continue;
                if(count==1)job=!light?ShadowCastingMode.Off:view?ShadowCastingMode.On:ShadowCastingMode.ShadowsOnly;
                section179[written++]=matrices[j];
            }
#if CAMPUS_QA
            long faces=form.model.GetIndexCount(page)/3;
            input179+=faces*count;
            drew179+=faces*written;
            passes179+=faces*written*(job==ShadowCastingMode.ShadowsOnly?1:job==ShadowCastingMode.On?3:2);
            if(written>0)packets179++;
#endif
            if(written>0)Graphics.DrawMeshInstanced(form.model,page,material,section179,written,null,
                job,true,23,owner.eye,LightProbeUsage.Off,null);
        }
    }

    void Draw176(Form form,Matrix4x4[] matrices,int count,ShadowCastingMode mode){
        Visible+=count;
        var material=form.plantedShrub?form.plantedShrub:form.mesh==garden&&gardenMaterial?gardenMaterial:canopy;
        Graphics.DrawMeshInstanced(form.model,0,material,matrices,count,null,
          mode,true,23,owner.eye,LightProbeUsage.Off,null);
        if(form.pages179!=null)Pages179(form,matrices,count,mode);
        else if(form.model.subMeshCount==3 && twigs178){
            Graphics.DrawMeshInstanced(form.model,2,blades178Material,matrices,count,null,mode,true,23,owner.eye,LightProbeUsage.Off,null);
            Graphics.DrawMeshInstanced(form.model,1,twigs178,matrices,count,null,mode,true,23,owner.eye,LightProbeUsage.Off,null);
        }
    }
    void OnDisable(){
        Shader.SetGlobalFloat(FlowerReady1710,0f);
        Shader.SetGlobalFloat(Radius,0);Shader.SetGlobalFloat(GardenReady,0);
        Shader.SetGlobalFloat(PinesReady,0);
        Shader.SetGlobalFloat(ShrubReady,0);Shader.SetGlobalFloat(BarkReady,0);
        Shader.SetGlobalFloat(ShadowRadius,0);
    }
    void OnDestroy(){
        ReleaseNursery1710();
        ReleaseCells1710();
        ReleaseTips1710();
        if(twigs178)Destroy(twigs178);
        if(blades178Material)Destroy(blades178Material);
        if(vein178)Destroy(vein178);
        if(crownMap)Destroy(crownMap);
        Shader.SetGlobalFloat(CrownReady,0);
        ReleaseGarden();
        ReleasePines();
        ReleasePlanting();
        if(liveTypes==null)return;
        foreach(var form in liveTypes)if(form.model&&form.model!=form.mesh)Destroy(form.model);
    }
}
