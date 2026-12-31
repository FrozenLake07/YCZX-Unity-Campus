using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A depth hint for the solid façades and floors which fill the screen.
// These are existing triangles with their original floating-point positions,
// no convex hulls or closed boxes over windows, no colour or shadow pass.
// Disable a hint together with its source. No global visibility state.
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public sealed class Depth179 : MonoBehaviour {
    [Serializable]
    public struct Section {
        public MeshRenderer parent;
        public MeshFilter filter;
        public Mesh original, sheet;
        public Bounds solid;
        public int triangles;
    }
    [SerializeField,HideInInspector] Section[] sections;
    [SerializeField,HideInInspector] Material opaque, depth;
    [SerializeField,HideInInspector] Walk walk;
    readonly Plane[] planes=new Plane[6];
    Camera eye;
    bool enabled179;
#if CAMPUS_QA
    [NonSerialized] public int packets,faces;
#endif

#if UNITY_EDITOR
    // Do not put moving flags, raised crowns, seasonal flowers or animated
    // trims in the opaque occluder list. New material classes default to off.
    static bool Solid(Color32 c,Vector3 point){
        // The low-bed mantle starts strictly above -0.085 m. Do not cull
        // the stationary plinths already present in the camera depth list.
        if((c.a>=212 && c.a<=215) || c.a==208 || (c.a==12 && point.y>-.085f))return false;
        if(c.a==0) return c.r!=27 || c.g!=69 || c.b!=58;
        if(c.a==5 && c.r==80 && c.g==67 && c.b==55)return false;
        return (c.a<33 || c.a==35 || (c.a>=37&&c.a<=41) ||
            (c.a>=201&&c.a<=235));
    }
    public void Bake(List<MeshRenderer> sources, Walk owner, Material surface, Material pass){
        walk=owner;opaque=surface;depth=pass;
        var results=new List<Section>();
        var source=new List<Vector3>();
        var codes=new List<Color32>();
        var index=new List<int>();
        var vertices=new List<Vector3>();
        var selected=new List<int>();
        var seen=new Dictionary<int,int>();
        int sum=0,nv=0;
        int Local(int i){
            if(!seen.TryGetValue(i,out int j)){
                seen.Add(i,j=vertices.Count);
                vertices.Add(source[i]);
            }
            return j;
        }
        foreach(var r in sources){
            // The campus builder stores all solid vertices in world space.
            // Skip transformed additions. Hints are strictly optional.
            if(!r.localToWorldMatrix.isIdentity)continue;
            var filter=r.GetComponent<MeshFilter>();
            Mesh mesh=filter.sharedMesh;
            if(!mesh.isReadable||mesh.subMeshCount!=1||mesh.bounds.size.sqrMagnitude<3f)continue;
            mesh.GetVertices(source);
            mesh.GetColors(codes);
            mesh.GetTriangles(index,0);
            if(codes.Count!=source.Count)continue;
            vertices.Clear();selected.Clear();seen.Clear();
            double coverage=0;
            for(int j=0;j<index.Count;j+=3){
                int a=index[j],b=index[j+1],c=index[j+2];
                if(!Solid(codes[a],source[a])||!Solid(codes[b],source[b])||!Solid(codes[c],source[c]))continue;
                Vector3 cross=Vector3.Cross(source[b]-source[a],source[c]-source[a]);
                // Large breaks between meshes are intentional. Never sew
                // two edges together, even when they almost coincide.
                float area=cross.sqrMagnitude;
                if(area<.0625f)continue;
                coverage+=Mathf.Sqrt(area)*.5f;
                selected.Add(Local(a));selected.Add(Local(b));selected.Add(Local(c));
            }
            if(coverage<12 || selected.Count==0)continue;
            var copy=new Mesh {name="Early Z "+r.name};
            if(vertices.Count>=65535)copy.indexFormat=IndexFormat.UInt32;
            copy.SetVertices(vertices);
            copy.SetIndices(selected,MeshTopology.Triangles,0,true);
            Bounds box=copy.bounds;
            box.Expand(.14f);
            results.Add(new Section {parent=r,filter=filter,original=mesh,sheet=copy,solid=box,triangles=selected.Count/3});
            nv+=vertices.Count;sum+=selected.Count/3;
        }
        sections=results.ToArray();
        Debug.Log("LM179 depth batches="+sections.Length+" vertices="+nv+" existing triangles="+sum);
    }
#endif
    void Start(){
        eye=GetComponent<Camera>();
        enabled179=sections!=null && depth && depth.shader.isSupported && opaque &&
            SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D11;
#if CAMPUS_QA
        if(Walk.HasArg("-noPrime179"))enabled179=false;
#endif
        if(!enabled179)return;
#if !UNITY_EDITOR
        foreach(var section in sections)
            if(section.sheet && section.sheet.isReadable)section.sheet.UploadMeshData(true);
#endif
    }
    // Called once for this view. Graphics.DrawMesh refers only to this
    // camera. The reflection, shadow map and editorial cameras stay independent.
    public void Submit(){
        if(!enabled179 || !isActiveAndEnabled || !eye || (eye.cullingMask&(1<<8))==0 ||
           !walk || eye.actualRenderingPath!=RenderingPath.Forward)return;
        GeometryUtility.CalculateFrustumPlanes(eye,planes);
        Vector3 position=eye.transform.position;
        float limit=Mathf.Min(eye.farClipPlane,Mathf.Max(128f,position.y*2.3f+43f));
        float limit2=limit*limit;
#if CAMPUS_QA
        packets=faces=0;
#endif
        for(int i=0;i<sections.Length;i++){
            ref Section s=ref sections[i];
            // Cull the (often much smaller) solid subset in managed memory
            // before fetching any Renderer, MeshFilter or Transform state.
            if(s.solid.SqrDistance(position)>limit2 || !GeometryUtility.TestPlanesAABB(planes,s.solid))continue;
            var r=s.parent;
            if(!r||!r.enabled||r.forceRenderingOff||!r.gameObject.activeInHierarchy)continue;
            if(!s.sheet || !s.filter || s.filter.sharedMesh!=s.original || r.sharedMaterial!=opaque ||
               r.gameObject.layer!=8 || r.shadowCastingMode==ShadowCastingMode.ShadowsOnly)continue;
            if(!r.localToWorldMatrix.isIdentity)continue;
            Graphics.DrawMesh(s.sheet,Matrix4x4.identity,depth,8,eye,0,null,
                ShadowCastingMode.Off,false,null,LightProbeUsage.Off,null);
#if CAMPUS_QA
            faces+=s.triangles;packets++;
#endif
        }
    }
}
