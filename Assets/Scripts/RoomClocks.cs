using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>One seven-segment display at the front of each classroom. Geometry is built once from LED1.</summary>
[DisallowMultipleComponent, DefaultExecutionOrder(320)]
public sealed class RoomClocks : MonoBehaviour
{
    public int Count { get; private set; }
    public int MinuteOfDay { get; private set; } = -1;

    // a = top, b/c = upper left/right, d = middle, e/f = lower left/right, g = bottom.
    static readonly int[] Digits = {119,36,93,109,46,107,123,37,127,111};
    static readonly int Bits = Shader.PropertyToID("_LMClockBits");
    readonly Mesh[] meshes = new Mesh[2];
    readonly MeshRenderer[] displays = new MeshRenderer[2];
    Material material;
    Walk walk;
    float lastHour = -1f;

    // Only the rows have been changed to Unity world axes. The columns still
    // describe local Blender +X (depth), +Y (horizontal), +Z (vertical).
    struct Anchor
    {
        public Vector3 x, y, z, p;
        public bool flip;
        public Anchor(BinaryReader reader)
        {
            x=y=z=p=Vector3.zero;
            for (int i=0;i<3;i++)
            {
                x[i]=reader.ReadSingle(); y[i]=reader.ReadSingle();
                z[i]=reader.ReadSingle(); p[i]=reader.ReadSingle();
            }
            float det=Vector3.Dot(Vector3.Cross(x,y),z);
            if (!(Mathf.Abs(det)>1e-6f) || !(Mathf.Abs(det)<1e6f) || !(p.sqrMagnitude<1e10f))
                throw new InvalidDataException("Invalid LED1 clock transform.");
            flip=det<0f;
        }
    }

    // One draw group per building. Each digit carries a slot and a segment mask.
    sealed class Batch
    {
        readonly List<Vector3> xyz = new List<Vector3>(10800);
        readonly List<Vector2> kind = new List<Vector2>(10800);
        readonly List<Vector3> center = new List<Vector3>(10800);
        readonly List<int> tris = new List<int>(30500);
        Anchor a;
        public void Add(BinaryReader reader)
        {
            a=new Anchor(reader);
            Digital();
        }
        void Point(float x,float y,float z,int slot,float weight=0)
        {
            Vector3 offset=a.y*y+a.z*z;
            xyz.Add(a.p+a.x*x+offset);
            kind.Add(new Vector2(slot,weight));
            center.Add(a.p);
        }
        void Tri(int i,int j,int k)
        {
            tris.Add(i); tris.Add(a.flip?k:j); tris.Add(a.flip?j:k);
        }
        // Extrude a counterclockwise local Y/Z contour along +X, including both caps.
        void Solid(int first,int n)
        {
            for(int j=1;j<n-1;j++)
            {
                Tri(first,first+j+1,first+j);
                Tri(first+n,first+n+j,first+n+j+1);
            }
            for(int j=0;j<n;j++)
            {
                int u=first+j,v=first+(j+1)%n;
                Tri(u,v,v+n); Tri(u,v+n,u+n);
            }
        }
        void Digital()
        {
            // Viewed from local -X, a reader's right is -Y.
            for(int slot=0;slot<4;slot++)
            {
                float y=slot==0?.163f:slot==1?.073f:slot==2?-.073f:-.163f;
                Segment(slot,0,y, .052f,false);
                Segment(slot,1,y+.032f, .026f,true);
                Segment(slot,2,y-.032f, .026f,true);
                Segment(slot,3,y,0,false);
                Segment(slot,4,y+.032f,-.026f,true);
                Segment(slot,5,y-.032f,-.026f,true);
                Segment(slot,6,y,-.052f,false);
            }
            for(int sign=-1;sign<=1;sign+=2)
            {
                int first=xyz.Count;
                float z=sign*.025f;
                for(int side=-1;side<=1;side+=2)
                {
                    float x=side*.001f;
                    Point(x,-.006f,z-.0055f,4);Point(x,.006f,z-.0055f,4);
                    Point(x,.006f,z+.0055f,4);Point(x,-.006f,z+.0055f,4);
                }
                Solid(first,4);
            }
        }
        void Segment(int slot,int bit,float y,float z,bool vertical)
        {
            int first=xyz.Count;
            float r=vertical?.021f:.027f;
            for(int i=0;i<6;i++)
            {
                float u=i==0?-r:i==3?r:i==1||i==5?.004f-r:r-.004f;
                float v=i==0||i==3?0f:i<3?-.0041f:.0041f;
                Point(0,y+(vertical?v:u),z+(vertical?u:v),slot,.5f/(1<<bit));
            }
            for(int j=1;j<5;j++)
            {
                if(vertical) Tri(first,first+j,first+j+1);
                else Tri(first,first+j+1,first+j);
            }
        }
        public Mesh CreateMesh(string name)
        {
            if (xyz.Count==0) return null;
            var m=new Mesh {name=name};
            m.SetVertices(xyz);
            m.SetUVs(0,kind);
            m.SetUVs(1,center);
            m.SetTriangles(tris,0,true);
            m.UploadMeshData(true);
            return m;
        }
    }

    void Awake()
    {
        walk=GetComponent<Walk>();
        var anchors=Resources.Load<TextAsset>("LMClocks");
        var shader=Resources.Load<Shader>("RoomClock");
        if(!walk || !anchors || !shader || !shader.isSupported)
        {
            Debug.LogError("RoomClocks requires Walk, LMClocks.bytes and RoomClock.shader.",this);
            enabled=false;return;
        }
        try
        {
            var batches=new[]{new Batch(),new Batch()};
            using(var stream=new MemoryStream(anchors.bytes,false))
            using(var r=new BinaryReader(stream))
            {
                if(stream.Length<8 || r.ReadUInt32()!=0x3144454cu)
                    throw new InvalidDataException("Expected LED1 clock anchors.");
                int count=r.ReadInt32();
                if(count<=0 || count>640 || stream.Length!=8L+52L*count)
                    throw new InvalidDataException("Invalid LED1 record count.");
                var rooms=new HashSet<int>();
                for(int i=0;i<count;i++)
                {
                    int room=r.ReadInt32();
                    int building=(room&255)-'A';
                    if((uint)building>1 || !rooms.Add(room))
                        throw new InvalidDataException("Invalid classroom or duplicate LED1 display.");
                    batches[building].Add(r);
                    ++Count;
                }
            }
            material=new Material(shader){name="教学楼 · 同步电子钟"};
            for(int i=0;i<2;i++)
            {
                string label=(i==0?"A":"B")+" 楼 · 教室电子钟";
                Mesh m=meshes[i]=batches[i].CreateMesh(label);
                if(!m) continue;
                // One renderer spans the full building. Layer 16 culls the entire
                // batch near either end even when a clock is directly in view.
                // Layer 22 has no short camera cutoff and is excluded from the
                // reflection camera. RoomClock.shader clips each clock at 10/16/21 m.
                var root=new GameObject(label){layer=22};
                if(gameObject.scene!=root.scene)
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root,gameObject.scene);
                root.AddComponent<MeshFilter>().sharedMesh=m;
                var renderer=displays[i]=root.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=material;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                renderer.lightProbeUsage=LightProbeUsage.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
                renderer.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            }
            Synchronize();
        }
        finally { Resources.UnloadAsset(anchors); }
    }

    // Called after both the climate simulation and console input, even while paused.
    void LateUpdate()=>Synchronize();
    public void Synchronize()
    {
        if(!material || !walk.Climate) return;
        float hour=walk.Climate.Hour;
        if(hour==lastHour)return;
        lastHour=hour;
        int minute=ClimatePanel.MinuteOfDay(hour);
        if(minute!=MinuteOfDay)
        {
            MinuteOfDay=minute;
            int h=minute/60,m=minute%60;
            material.SetVector(Bits,new Vector4(Digits[h/10],Digits[h%10],Digits[m/10],Digits[m%10]));
        }
    }
    void OnEnable(){for(int i=0;i<2;i++) if(displays[i])displays[i].enabled=true;}
    void OnDisable(){for(int i=0;i<2;i++) if(displays[i])displays[i].enabled=false;}
    void OnDestroy()
    {
        for(int i=0;i<2;i++)
        {
            if(displays[i])Destroy(displays[i].gameObject);
            if(meshes[i])Destroy(meshes[i]);
        }
        if(material)Destroy(material);
    }
}
