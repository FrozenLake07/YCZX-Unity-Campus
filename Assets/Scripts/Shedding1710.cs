using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Runtime.InteropServices;

// A passing front has the SAME phase here and in Wind180.cginc. There is no
// camera-centred particle fountain. Time + bind position determine whether an
// individual flower shed a petal when that particular gust passed. Evaluating
// analytically also keeps teleport, slow frames and the capture rig in sync.
[DefaultExecutionOrder(420)]
public sealed class Shedding1710 : MonoBehaviour {
    struct Zone { public int kind,offset,count; public Bounds area; }
    struct Origin {
        public Vector3 root;
        public float species,first,period,threshold,slow,fast,seconds,size,tint,rest;
    }
    [StructLayout(LayoutKind.Sequential, Pack=2)]
    struct Key {
        public short x,y,z, pitch,roll,yaw;
        public Vector3 At { get { return new Vector3(x,y,z)*(1f/2450); } }
        public Vector3 Radians { get { return new Vector3(pitch*(1f/2016), roll*(1f/2016), yaw*(1f/586)); } }
    }
    const int Types=7, Stride=63, Lift=56, MaxDraw=240;
    Zone[] bins;
    Origin[] sources;
    Key[] knots;
    readonly Mesh[] sample=new Mesh[Types];
    Material material;
    readonly Matrix4x4[] instances=new Matrix4x4[MaxDraw];
    readonly Vector4[] info=new Vector4[MaxDraw];
    readonly Plane[] planes=new Plane[6];
    MaterialPropertyBlock props;
    static readonly int Detail=Shader.PropertyToID("_LeafFlight1710");
    static readonly int Qa=Shader.PropertyToID("_LMTest17");
    Walk walk;
    Camera eye;
    int pending;
#if CAMPUS_QA
    bool trace,quiet;
    int submitted,settled,draws;
    float best;
#endif
    static void Check(bool ok){
        if(!ok)throw new InvalidDataException("17.10 · incompatible shed organ data");
    }
    void Read(BinaryReader f) {
        Check(f.ReadUInt32()==0x53464d4c && f.ReadInt32()==1 && f.ReadInt32()==Types);
        int total=f.ReadInt32(), cells=f.ReadInt32();
        Check(total>0 && total<=50000 && cells>0 && cells<=total && f.ReadInt32()==Stride && f.ReadInt32()==Lift && f.ReadInt32()==6);
        for(int id=0;id<Types;id++){
            int n=f.ReadInt32(),nf=f.ReadInt32();
            Check(n>0&&n<=256&&nf>0&&nf<512);
            var v=new Vector3[n];
            var a=new Vector3[n];
            var uv=new Vector4[n];
            for(int j=0;j<n;j++){
                v[j]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
                a[j]=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
                uv[j]=new Vector4(f.ReadSingle(),f.ReadSingle(),f.ReadSingle(),id);
            }
            var t=new int[3*nf];
            for(int j=0;j<t.Length;j++){ t[j]=f.ReadUInt16();Check(t[j]<n); }
            var mesh=sample[id]=new Mesh{name="随风 · "+id,hideFlags=HideFlags.DontSave};
            mesh.vertices=v;mesh.normals=a;mesh.SetUVs(0,uv);mesh.triangles=t;
            mesh.UploadMeshData(true);
        }
        bins=new Zone[cells];
        int end=0,last=-1;
        for(int j=0;j<cells;j++){
            var b=new Zone{kind=f.ReadInt32(),offset=f.ReadInt32(),count=f.ReadInt32()};
            Check(b.kind>=last&&b.kind<Types&&b.kind>=0&&b.offset==end&&b.count>0&&b.count<=total-end);
            var c=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
            var d=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle());
            b.area=new Bounds(c,2f*d);
            bins[j]=b;end+=b.count;last=b.kind;
        }
        Check(end==total);
        sources=new Origin[total];
        for(int j=0;j<total;j++){
            Origin h=new Origin{
                root=new Vector3(f.ReadSingle(),f.ReadSingle(),f.ReadSingle()),
                species=f.ReadSingle(),first=f.ReadSingle(),period=f.ReadSingle(),
                threshold=f.ReadSingle(),slow=f.ReadSingle(),fast=f.ReadSingle(),
                seconds=f.ReadSingle(),size=f.ReadSingle(),tint=f.ReadSingle(),rest=f.ReadSingle()
            };
            Check(h.seconds>.12f && h.seconds+h.rest < h.period && h.threshold>.66f && h.size>0);
            sources[j]=h;
        }
        knots=new Key[Stride*total];
        // One packed stream instead of a Transform per falling leaf.
        Check(f.BaseStream.Length-f.BaseStream.Position==knots.Length*12L);
        for(int j=0;j<knots.Length;j++){
            knots[j]=new Key{x=f.ReadInt16(),y=f.ReadInt16(),z=f.ReadInt16(),
                pitch=f.ReadInt16(),roll=f.ReadInt16(),yaw=f.ReadInt16()};
        }
    }
    public void Bind(Walk owner) {
        walk=owner;eye=owner.eye;
#if CAMPUS_QA
        trace=Walk.HasArg("-gustQA1710");quiet=Walk.HasArg("-quiet1710");
#endif
        props=new MaterialPropertyBlock();
        material=Resources.Load<Material>("Flight1710");
        var data=Resources.Load<TextAsset>("LM1710Shedding");
        try {
            Check(material&&material.shader.isSupported&&material.enableInstancing&&data);
            using(var f=new BinaryReader(new MemoryStream(data.bytes,false)))Read(f);
            Debug.Log("LM1710 gust field: "+sources.Length+" sites, "+bins.Length+" regions");
        }catch(Exception e){
            Debug.LogError(e);enabled=false;
        }finally{if(data)Resources.UnloadAsset(data);}
    }
    void OnDestroy(){
        for(int i=0;i<Types;i++)if(sample[i])Destroy(sample[i]);
    }
    // Unity's Euler order differs from Blender. Construct the actual
    // Rz * Ry * Rx pose in the source axes and change handedness once.
    static Quaternion Pose(Vector3 r){
        float s1=Mathf.Sin(.5f*r.x),c1=Mathf.Cos(.5f*r.x);
        float s2=Mathf.Sin(.5f*r.y),c2=Mathf.Cos(.5f*r.y);
        float s3=Mathf.Sin(.5f*r.z),c3=Mathf.Cos(.5f*r.z);
        return new Quaternion(-s1*c2*c3+c1*s2*s3, -c1*c2*s3+s1*s2*c3,
                              -c1*s2*c3-s1*c2*s3, c1*c2*c3+s1*s2*s3);
    }
    static float Ramp(float t){
        t=Mathf.Clamp01(t);return t*t*(3-2*t);
    }
    void Flush(int id){
        if(pending==0)return;
#if CAMPUS_QA
        if(trace){submitted+=pending;draws++;}
#endif
        props.SetVectorArray(Detail,info);
        Graphics.DrawMeshInstanced(sample[id],0,material,instances,pending,props,
            ShadowCastingMode.TwoSided,true,23,eye,LightProbeUsage.Off,null);
        pending=0;
    }
    void LateUpdate(){
        if(bins==null||!walk||!eye||!walk.Climate)return;
        int season=walk.Climate.Season;
#if CAMPUS_QA
        if(quiet)return;
        if(trace){submitted=settled=draws=0;best=50000f;}
#endif
        if(season==3||Shader.GetGlobalFloat(Qa)>1.5f)return;
        float time=Time.time;
        Vector3 center=eye.transform.position;
        GeometryUtility.CalculateFrustumPlanes(eye,planes);
        float lens=Mathf.Clamp(.79f/Mathf.Tan(Mathf.Deg2Rad*eye.fieldOfView*.5f),.84f,2.45f);
        int materialID=-1;
        for(int i=0;i<bins.Length;i++){
            ref Zone z=ref bins[i];
            int id=z.kind;
            bool summerTip=season==1&&id<2;
            if(season!=(id<3?2:id<6?0:1)&&!summerTip)continue;
            float radius=(id==0?43:id==1||id==2?30:18)*lens;
            if(z.area.SqrDistance(center)>radius*radius||!GeometryUtility.TestPlanesAABB(planes,z.area))continue;
            if(id!=materialID){Flush(materialID);materialID=id;}
            int end=z.offset+z.count;
            for(int j=z.offset;j<end;j++){
                ref Origin o=ref sources[j];
                if(summerTip && o.tint>.156f)continue;
                // This primary crest took place at the root. At precisely
                // that instant sample the second, faster front. Never turn
                // off a flight already in mid-air when the gust passes.
                float d=time-o.first;
                float age=d-Mathf.Floor(d/o.period)*o.period;
                float remaining=o.seconds+o.rest-age;
                if(remaining<=0f)continue;
                float force=o.slow+.192f*Mathf.Sin((time-age)*5.21f-o.fast);
                if(force<(summerTip?.941f:o.threshold))continue;
                float t=age<o.seconds?Lift*(age/o.seconds):Lift+Mathf.Min(6f,(age-o.seconds)*24f);
                int n=Mathf.Min(Stride-2,(int)t),loc=Stride*j+n;
                ref Key a=ref knots[loc];
                ref Key b=ref knots[loc+1];
                float k=t-n;
                Vector3 p=o.root+Vector3.LerpUnclamped(a.At,b.At,k);
                float dist=(p-center).sqrMagnitude;
                if(dist>radius*radius)continue;
                Vector3 r=Vector3.LerpUnclamped(a.Radians,b.Radians,k);
                float edge=Ramp(remaining*1.63f)*Ramp(age*14f)*Ramp((1f-dist/(radius*radius))*3.15f);
                if(edge<.001f)continue;
                instances[pending]=Matrix4x4.TRS(p,Pose(r),o.size*Vector3.one);
                info[pending]=new Vector4(o.tint,edge,Ramp((age-o.seconds+.179f)*5.56f),summerTip?1:0);
#if CAMPUS_QA
                if(trace){if(age>=o.seconds)settled++;else best=Mathf.Min(best,dist);}
#endif
                if(++pending==MaxDraw)Flush(id);
            }
        }
        Flush(materialID);
#if CAMPUS_QA
        if(trace)Debug.Log($"FRONT1710 {Time.frameCount} {time:F4} {season} {submitted} {settled} {draws} {Mathf.Sqrt(best):F3} {center.x:F3} {center.y:F3} {center.z:F3}");
#endif
    }
}

