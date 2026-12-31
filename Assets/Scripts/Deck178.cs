using UnityEngine;
using UnityEngine.Rendering;
using System;
using System.Collections.Generic;

// Conservative hidden-surface test for dense vegetation behind the actual
// floors. One rectangle always comes from TWO triangles on one solid mesh.
// No bridging across seams, holes or stairs and no shadow decision here.
public sealed class Deck178 {
    [Serializable] public struct Slab {
        public MeshRenderer surface;
        public Vector3 min, max;
    }
#if UNITY_EDITOR
    // Return a 1-of-4 bit mask for each exact corner of a horizontal rectangle.
    static int Corner(Vector3 p, Vector3 a, Vector3 b) {
        if(p.x!=a.x && p.x!=b.x || p.z!=a.z && p.z!=b.z)return 0;
        return (p.x==a.x ? 1 : 2) << (p.z==a.z ? 0 : 2);
    }
    public static void Collect(Mesh mesh, MeshRenderer surface, List<Slab> output) {
        if(!mesh.isReadable || mesh.bounds.max.y<=.35f || mesh.subMeshCount!=1)return;
        if(mesh.bounds.size.x*mesh.bounds.size.z<75f)return;
        var points=mesh.vertices;var triangles=mesh.GetIndices(0);
        var seen=new Dictionary<(Vector3,Vector3),int>();
        for(int j=0;j<triangles.Length;j+=3){
            Vector3 a=points[triangles[j]],b=points[triangles[j+1]],c=points[triangles[j+2]];
            if(a.y<=.35f||a.y!=b.y||a.y!=c.y)continue;
            Vector3 lo=Vector3.Min(a,Vector3.Min(b,c)),hi=Vector3.Max(a,Vector3.Max(b,c));
            if(hi.x-lo.x<=3f||hi.z-lo.z<=3f||(hi.x-lo.x)*(hi.z-lo.z)<75f)continue;
            int ia=Corner(a,lo,hi),ib=Corner(b,lo,hi),ic=Corner(c,lo,hi);
            if(ia==0||ib==0||ic==0||ia==ib||ia==ic||ib==ic)continue;
            // Encode the missing corner. Only join two triangles if they
            // share one diagonal, never the same edge of the rectangle.
            int missing=15^(ia|ib|ic);
            int opposite=missing==1?8:missing==8?1:missing==2?4:2;
            var key=(lo,hi);
            seen.TryGetValue(key,out int bits);
            if((bits&opposite)==0){seen[key]=bits|missing;continue;}
            seen.Remove(key);
            output.Add(new Slab{min=lo,max=hi,surface=surface});
        }
    }
#endif
    struct Cover {
        public float height, x0, x1, z0, z1;
        public bool Covers(Vector3 a,Vector3 b){
            if(height<0f ? b.y>=height-.15f : a.y<=height+.15f)return false;
            // All eight corners, bounded by four extrema. Factors are
            // positive on both sides and lie strictly between zero and one.
            float l=height/a.y,h=height/b.y;
            return Mathf.Min(l*a.x,h*a.x)>x0 && Mathf.Max(l*b.x,h*b.x)<x1
                && Mathf.Min(l*a.z,h*a.z)>z0 && Mathf.Max(l*b.z,h*b.z)<z1;
        }
    }
    readonly Cover[] nearby=new Cover[64];
    int length;
    Vector3 origin;
    public void Select(Camera cam, Slab[] floors, Material solid){
        length=0;
        if(floors==null||!solid||cam.orthographic||cam.stereoEnabled||cam.fieldOfView>95||cam.aspect>3f||
           cam.nearClipPlane>.14f||cam.farClipPlane<45f)return;
        origin=cam.transform.position;
        Vector3 margin=new Vector3(.055f,0,.055f);
        for(int j=0;j<floors.Length;j++){
            float y=floors[j].min.y-origin.y;
            if(Mathf.Abs(y)<.7f||Mathf.Abs(y)>7.5f)continue;
            Vector3 a=floors[j].min-origin+margin,b=floors[j].max-origin-margin;
            if(a.x>7f||a.z>7f||b.x< -7f||b.z< -7f)continue;
            MeshRenderer r=floors[j].surface;
            if(!r||!r.enabled||r.forceRenderingOff||!r.gameObject.activeInHierarchy||
               (cam.cullingMask&(1<<r.gameObject.layer))==0||
               r.sharedMaterial!=solid||r.shadowCastingMode==ShadowCastingMode.ShadowsOnly||
               !r.localToWorldMatrix.isIdentity)continue;
            nearby[length++]=new Cover{height=y,x0=a.x,x1=b.x,z0=a.z,z1=b.z};
            if(length==nearby.Length)break;
        }
    }
    public bool Hidden(Bounds bounds){
        if(length==0)return false;
        Vector3 size=bounds.extents+Vector3.one*.12f;
        Vector3 c=bounds.center-origin;
        Vector3 a=c-size,b=c+size;
        for(int i=0;i<length;i++)if(nearby[i].Covers(a,b))return true;
        return false;
    }
}
