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
        [NonSerialized] public Mesh model;
        [NonSerialized] public Material plantedShrub;
    }
    public Form[] types;
    public Material canopy;
    public Walk owner;
    readonly Matrix4x4[] batch=new Matrix4x4[256];
    // Separate by actual work. Never turn off an in-range caster simply
    // because its crown is outside the camera frustum. No frame allocations.
    readonly Matrix4x4[] sunOnly176=new Matrix4x4[256];
    readonly Matrix4x4[] cameraOnly176=new Matrix4x4[256];
#if CAMPUS_QA
    bool legacyGrove176;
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
    static Mesh Prepare(Mesh src,List<Color32> colors,List<int> indices,List<Vector4> chart,Bark chartBark){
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
        if(chartBark!=null){
            if(chartBark.vertices==n){
                for(int i=0;i<chartBark.index.Length;i++){
                    Vector4 q=chartBark.tangent[i];
                    int a=chartBark.index[i];
                    if(q.x> -900f){chart[a]=q;continue;}
                    // A linked stalk shares the winter decision of its blade.
                    int b=(int)q.y, l=(int)q.z;
                    if(a>n-6||b<0||b>n-6||l<0||l>=n)
                        throw new InvalidDataException("Stalk profile mismatch");
                    Vector4 shade=new Vector4(0,0,chart[l].z,plane?-3f:-2f);
                    for(int k=0;k<6;k++)chart[a+k]=chart[b+k]=shade;
                }
            }else Debug.LogWarning("Growth profile mismatch on "+src.name+": "+n+" versus "+chartBark.vertices);
        }
        // Don't dirty an imported subasset when leaving Play Mode.
        Mesh model=Application.isEditor?UnityEngine.Object.Instantiate(src):src;
        model.SetUVs(1,chart);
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
            mesh.SetVertexBufferData(br.ReadBytes(nv*4),0,0,nv*4,1);
            mesh.SetVertexBufferData(br.ReadBytes(nv*32),0,0,nv*32,2);
            mesh.SetIndexBufferParams(nt*3,IndexFormat.UInt32);
            mesh.SetIndexBufferData(br.ReadBytes(nt*12),0,0,nt*12);
            mesh.subMeshCount=1;
            mesh.SetSubMesh(0,new SubMeshDescriptor(0,nt*3){vertexCount=nv});
            mesh.RecalculateBounds();
            for(int j=0;j<nr;j++){
                var xf=Matrix4x4.identity;
                for(int r=0;r<3;r++)for(int c=0;c<4;c++)xf[r,c]=br.ReadSingle();
                trees[j]=xf;
            }
            return new Form{mesh=mesh,trees=trees};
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
                    pines[i]=ReadForm(br,i==0?"常绿 · 幼松 B":"常绿 · 幼松 C");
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
            t.Apply(true,false);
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
                shrubs=new Form[n];
                shrubMaps=new Texture2D[maps];
                shrubMaterials=new Material[maps/4];
                for(int j=0;j<shrubMaterials.Length;j++)
                    shrubMaterials[j]=new Material(canopy){name="林下灌木 "+(j+2),enableInstancing=true};
                for(int j=0;j<n;j++){
                    int slot=br.ReadInt32();
                    shrubs[j]=ReadForm(br,"实景灌木 "+j);
                    shrubs[j].plantedShrub=shrubMaterials[slot];
                }
                for(int j=0;j<maps;j++){
                    int channel=j%4;
                    Texture2D map=shrubMaps[j]=ReadMap(br,channel);
                    map.name="林下灌木 "+(j/4+2)+" "+PineNames[3+channel];
                    shrubMaterials[j/4].SetTexture(PineNames[3+channel],map);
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
    void Awake(){
#if CAMPUS_QA
        legacyGrove176=Walk.HasArg("-groveLegacy");
        Debug.Log(legacyGrove176?"LM176 GROVE legacy":"LM176 GROVE split");
#endif
        ReadCrown();
        var forms=new List<Form>(types);
        if(SystemInfo.supportsInstancing&&SystemInfo.supports32bitsIndexBuffer){
            Form extra=ReadSmallTree()??ReadGarden();
            if(extra!=null)forms.Add(extra);
            ReadPines();
            if(pines!=null)forms.AddRange(pines);
            ReadPlanting();
            if(shrubs!=null)forms.AddRange(shrubs);
        }
        liveTypes=forms.ToArray();
        var colors=new List<Color32>();
        var indices=new List<int>();
        var chart=new List<Vector4>();
        int mappedForms=0,covered=0;
        foreach(var form in liveTypes){
            Bark bark=null;
            if(profiles.Count>0&&form.trees.Length>0&&!form.plantedShrub){
                var root=form.trees[0];
                profiles.TryGetValue(RootKey(root.m03,root.m23),out bark);
            }
            form.model=SystemInfo.supportsInstancing?Prepare(form.mesh,colors,indices,chart,bark):form.mesh;
            if(bark!=null&&bark.vertices==form.mesh.vertexCount&&form.model.HasVertexAttribute(VertexAttribute.TexCoord1))mappedForms++;
            if(form.plantedShrub)covered+=form.trees.Length;
            var box=form.mesh.bounds;
            form.bounds=new Bounds[form.trees.Length];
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
                form.bounds[i]=b;
            }
        }
        Debug.Log("LuMing vegetation: growth charts "+mappedForms+", shrubs "+covered+", pine forms "+(pines==null?0:pines.Length));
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
    static bool WestRow(Matrix4x4 m){
        return m.m03>=-139f && m.m03<=-18f &&
               ((m.m23>=-147.8f && m.m23<=-147f)||(m.m23>=-163.23f && m.m23<=-162.2f));
    }
    static bool StairCrown(Matrix4x4 m){
        return WestRow(m)&&m.m03< -79f&&m.m03>=(m.m23> -155f?-108f:-116f);
    }
    void LateUpdate(){
        Visible=0;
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
        Shader.SetGlobalVector(Eye,new Vector4(p.x,p.y,p.z,1));
        float shade=owner.Quality==2&&p.y<24f?20f:0f;
        Shader.SetGlobalFloat(ShadowRadius,shade);
        float h=Mathf.Max(0,p.y-(owner.Quality==2?40f:6f)),r2=radius*radius-h*h;
        float westR2=owner.Quality==2?(radius+3f)*(radius+3f)-h*h:r2;
        float stairR2=owner.Quality==2?(radius+22f)*(radius+22f)-h*h:r2;
        if(stairR2<=0&&shrubs==null)return;
        GeometryUtility.CalculateFrustumPlanes(cam,planes);
        // Keep the original path for low, medium, aerial views without
        // branch shadows, and the explicit same-binary QA baseline.
        bool splitSun=shade>0f;
#if CAMPUS_QA
        if(legacyGrove176)splitSun=false;
#endif
        float shade2=shade*shade;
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
                    if(d>=shade2&&!GeometryUtility.TestPlanesAABB(planes,form.bounds[i]))continue;
                    batch[count++]=m;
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
                bool seen=GeometryUtility.TestPlanesAABB(planes,bounds);
                if(!seen){
                    if(!casts)continue;
                    sunOnly176[sunCount++]=m;
                    if(sunCount==sunOnly176.Length){
                        Draw176(form,sunOnly176,sunCount,ShadowCastingMode.ShadowsOnly);
                        sunCount=0;
                    }
                }else if(casts){
                    batch[count++]=m;
                    if(count==batch.Length){
                        Draw176(form,batch,count,ShadowCastingMode.On);
                        count=0;
                    }
                }else{
                    cameraOnly176[cameraCount++]=m;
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
    void Draw176(Form form,Matrix4x4[] matrices,int count,ShadowCastingMode mode){
        Visible+=count;
        var material=form.plantedShrub?form.plantedShrub:form.mesh==garden&&gardenMaterial?gardenMaterial:canopy;
        Graphics.DrawMeshInstanced(form.model,0,material,matrices,count,null,
          mode,true,23,owner.eye,LightProbeUsage.Off,null);
    }
    void OnDisable(){
        Shader.SetGlobalFloat(Radius,0);Shader.SetGlobalFloat(GardenReady,0);
        Shader.SetGlobalFloat(PinesReady,0);
        Shader.SetGlobalFloat(ShrubReady,0);Shader.SetGlobalFloat(BarkReady,0);
        Shader.SetGlobalFloat(ShadowRadius,0);
    }
    void OnDestroy(){
        if(crownMap)Destroy(crownMap);
        Shader.SetGlobalFloat(CrownReady,0);
        ReleaseGarden();
        ReleasePines();
        ReleasePlanting();
        if(liveTypes==null)return;
        foreach(var form in liveTypes)if(form.model&&form.model!=form.mesh)Destroy(form.model);
    }
}
