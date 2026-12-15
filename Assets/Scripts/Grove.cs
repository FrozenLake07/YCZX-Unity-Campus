using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// One copy of each high-resolution tree. The crossed crowns still cast the
// distant shadow and are used by the lake mirror, even for nearby trees.
[DefaultExecutionOrder(450)]
public sealed class Grove : MonoBehaviour
{
    [Serializable] public class Form {
        public Mesh mesh;
        public Matrix4x4[] trees;
        [NonSerialized] public Bounds[] bounds;
        [NonSerialized] public Mesh model;
    }
    public Form[] types;
    public Material canopy;
    public Walk owner;
    readonly Matrix4x4[] batch=new Matrix4x4[256];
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
        new Vector2(0,0),new Vector2(.95f,.29f),new Vector2(.55f,.45f),
        new Vector2(1,.66f),new Vector2(.32f,.65f),new Vector2(0,1),
        new Vector2(-.32f,.68f),new Vector2(-1,.70f),new Vector2(-.95f,.30f)
    };
    static Mesh Prepare(Mesh src,List<Color32> colors,List<int> indices,List<Vector3> chart){
        if(!src.isReadable||src.HasVertexAttribute(VertexAttribute.TexCoord1))return src;
        src.GetColors(colors);
        int n=src.vertexCount;
        if(colors.Count!=n)return src;
        src.GetIndices(indices,0);
        // The furthest vertex joined to each starting vertex suffices to
        // recover disconnected fans. The same temporary list holds the chart.
        chart.Clear();
        for(int j=0;j<n;j++)chart.Add(Vector3.zero);
        for(int j=0;j<indices.Count;j+=3){
            int a=indices[j],b=indices[j+1],c=indices[j+2];
            if(colors[a].a!=3)continue;
            int l=Math.Min(Math.Min(a,b),c),r=Math.Max(Math.Max(a,b),c);
            if(chart[l].x<r)chart[l]=new Vector3(r,0,0);
        }
        bool found=false;
        for(int j=0;j<n;){
            if(colors[j].a!=3){j++;continue;}
            int last=j;
            for(int x=j;x<=last;x++)last=Math.Max(last,(int)chart[x].x);
            int size=last-j+1;
            Vector2[] shape=size==4?Simple:size==9?Lobed:null;
            float variation=(1+(unchecked((uint)j*2654435761u)>>16))*(1f/65537f);
            for(int x=j;x<=last;x++){
                if(shape==null){chart[x]=Vector3.zero;continue;}
                Vector2 point=shape[x-j];
                chart[x]=new Vector3(point.x,point.y,variation);
                found=true;
            }
            j=last+1;
        }
        if(!found)return src;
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
    static readonly int GardenReady=Shader.PropertyToID("_LMGardenReady");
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
        liveTypes=types;
        Form extra=SystemInfo.supportsInstancing&&SystemInfo.supports32bitsIndexBuffer?ReadGarden():null;
        if(extra!=null){
            liveTypes=new Form[types.Length+1];
            types.CopyTo(liveTypes,0);liveTypes[types.Length]=extra;
        }
        var colors=new List<Color32>();
        var indices=new List<int>();
        var chart=new List<Vector3>();
        foreach(var form in liveTypes){
            form.model=SystemInfo.supportsInstancing?Prepare(form.mesh,colors,indices,chart):form.mesh;
            var box=form.mesh.bounds;
            form.bounds=new Bounds[form.trees.Length];
            for(int i=0;i<form.trees.Length;i++){
                var m=form.trees[i];
                var e=box.extents;
                var b=new Bounds(m.MultiplyPoint3x4(box.center), Vector3.zero);

                b.extents=new Vector3(Mathf.Abs(m.m00)*e.x+Mathf.Abs(m.m01)*e.y+Mathf.Abs(m.m02)*e.z,
                    Mathf.Abs(m.m10)*e.x+Mathf.Abs(m.m11)*e.y+Mathf.Abs(m.m12)*e.z,
                    Mathf.Abs(m.m20)*e.x+Mathf.Abs(m.m21)*e.y+Mathf.Abs(m.m22)*e.z);
                b.Expand(.2f);form.bounds[i]=b;
            }
        }
    }
    // Keep only the two nearest trees on integrated graphics. Using the third
    // distance as the fade boundary avoids sudden swaps as the player moves.
    float CloseRange(Vector3 p){
        float first=4.85f*4.85f,second=first,third=first;
        foreach(var form in liveTypes)foreach(var m in form.trees){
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
    void LateUpdate(){
        Visible=0;
        if(!SystemInfo.supportsInstancing||!canopy||!owner||!owner.eye||!canopy.shader.isSupported){
            Shader.SetGlobalFloat(Radius,0);Shader.SetGlobalFloat(GardenReady,0);return;
        }
        var cam=owner.eye;
        var p=cam.transform.position;
        float radius=owner.Quality==2?15f:owner.Quality==1?10f:CloseRange(p);
        Shader.SetGlobalFloat(Radius,radius);
        Shader.SetGlobalFloat(GardenReady,garden?1f:0f);
        float h=Mathf.Max(0,p.y-6f),r2=radius*radius-h*h;
        if(r2<=0)return;
        GeometryUtility.CalculateFrustumPlanes(cam,planes);
        foreach(var form in liveTypes){
            int count=0;
            for(int i=0;i<form.trees.Length;i++){
                var m=form.trees[i];float dx=m.m03-p.x,dz=m.m23-p.z;
                if(dx*dx+dz*dz>=r2||!GeometryUtility.TestPlanesAABB(planes,form.bounds[i]))continue;
                batch[count++]=m;
                if(count==batch.Length){Draw(form,count);count=0;}
            }
            if(count!=0)Draw(form,count);
        }
    }
    void Draw(Form form,int count){
        Visible+=count;
        Graphics.DrawMeshInstanced(form.model,0,canopy,batch,count,null,
          ShadowCastingMode.Off,true,23,owner.eye,LightProbeUsage.Off,null);
    }
    void OnDisable(){Shader.SetGlobalFloat(Radius,0);Shader.SetGlobalFloat(GardenReady,0);}
    void OnDestroy(){
        if(garden)Destroy(garden);
        if(liveTypes==null)return;
        foreach(var form in liveTypes)if(form.model&&form.model!=form.mesh)Destroy(form.model);
    }
}
