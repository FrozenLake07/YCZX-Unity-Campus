using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// Metric beds gathered during scene assembly. Crown detail grows independently
// from each trimmed core, which continues to cast the hedge shadow.
public sealed class Boxwood : MonoBehaviour {
    public Walk walk;
    public Material foliage;
    public Bounds[] beds;
    Mesh mesh;
    readonly List<Matrix4x4> tiles=new List<Matrix4x4>(6000);
    readonly Matrix4x4[] group=new Matrix4x4[512];
    readonly Plane[] planes=new Plane[6];

    // The exported top triangles overlap in projection. Their bounds are
    // coverage hints, not independent boxes. Build each exposed strip once.
    struct Strip {
        public Bounds visible;
        public int first,limit;
    }
    readonly List<Strip> strips=new List<Strip>(460);
    readonly System.Random pattern=new System.Random(17937);
    void Awake(){
        if(!SystemInfo.supportsInstancing || beds==null)return;
        mesh=Spray();
        var used=new bool[beds.Length];
        var parts=new List<Bounds>(24);
        for(int i=0;i<beds.Length;i++){
            if(used[i])continue;
            parts.Clear();
            used[i]=true;
            parts.Add(beds[i]);
            for(int j=0;j<parts.Count;j++){
                var near=parts[j];
                near.Expand(.002f);
                for(int k=i+1;k<beds.Length;k++){
                    if(used[k] || !near.Intersects(beds[k]))continue;
                    if(Mathf.Abs(parts[j].max.y-beds[k].max.y)>.001f ||
                       Mathf.Abs(parts[j].min.y-beds[k].min.y)>.001f)continue;
                    used[k]=true;
                    parts.Add(beds[k]);
                }
            }
            Island(parts);
        }
    }
    static List<float> Edges(List<Bounds> parts,int axis){
        var edges=new List<float>(parts.Count*2);
        foreach(var b in parts){
            edges.Add(b.min[axis]);
            edges.Add(b.max[axis]);
        }
        edges.Sort();
        // Weld only edges split by the millimetre export rounding.
        int next=1;
        for(int j=1;j<edges.Count;j++){
            if(edges[j]-edges[next-1]>.001f)edges[next++]=edges[j];
        }
        edges.RemoveRange(next,edges.Count-next);
        return edges;
    }
    void Island(List<Bounds> parts){
        var xs=Edges(parts,0);
        var zs=Edges(parts,2);
        int w=xs.Count,d=zs.Count;
        var cells=new bool[w+1,d+1]; // empty border on all four sides
        float mid=parts[0].center.y,height=parts[0].size.y;
        for(int i=1;i<w;i++)for(int j=1;j<d;j++){
            var p=new Vector3((xs[i]+xs[i-1])*.5f,mid,(zs[j]+zs[j-1])*.5f);
            foreach(var b in parts)if(b.Contains(p)){cells[i,j]=true;break;}
        }
        // Sweep both the inside of the tree well and the outside of the
        // planter. A shared cut has foliage on neither of its hidden faces.
        void Walls(List<float> u,List<float> v,bool acrossX){
            for(int j=1;j<v.Count;j++)for(int sign=-1;sign<=1;sign+=2){
                bool Edge(int i){
                    return acrossX ? cells[i,j]&&!cells[i,j+sign] : cells[j,i]&&!cells[j+sign,i];
                }
                int i0=1;
                while(i0<u.Count){
                    if(!Edge(i0)){i0++;continue;}
                    int first=i0-1;
                    while(Edge(i0))i0++;
                    float along=.5f*(u[first]+u[i0-1]),side=v[sign>0?j:j-1];
                    var c=acrossX?new Vector3(along,mid,side):new Vector3(side,mid,along);
                    Face(c,(acrossX?Vector3.right:Vector3.back)*sign,Vector3.up,u[i0-1]-u[first],height);
                }
            }
        }
        Walls(xs,zs,true);
        Walls(zs,xs,false);
        for(int j=1;j<d;j++)for(int i=1;i<w;i++){
            if(!cells[i,j])continue;
            int limit=i;
            while(cells[limit,j])limit++;
            int end=j;
            while(end<d){
                int q=i;
                while(q<limit&&cells[q,end])q++;
                if(q<limit)break;
                for(int a=i;a<limit;a++)cells[a,end]=false;
                end++;
            }
            var top=new Vector3(.5f*(xs[i-1]+xs[limit-1]),parts[0].max.y,.5f*(zs[j-1]+zs[end-1]));
            Face(top,Vector3.right,Vector3.back,xs[limit-1]-xs[i-1],zs[end-1]-zs[j-1]);
        }
    }
    void Face(Vector3 c,Vector3 x,Vector3 y,float a,float b){
        int w=Mathf.Max(1,Mathf.RoundToInt(a/.385f)),h=Mathf.Max(1,Mathf.RoundToInt(b/.385f));
        var rot=Quaternion.LookRotation(Vector3.Cross(x,y),y);
        var rect=new Bounds(c,Vector3.zero);
        rect.Encapsulate(c+.5f*(x*a+y*b));
        rect.Encapsulate(c-.5f*(x*a+y*b));
        // Includes the longest folded tip and the retreat into the core.
        rect.Expand(.64f);
        strips.Add(new Strip{visible=rect,first=tiles.Count,limit=tiles.Count+w*h});
        float width=a/w,height=b/h;
        bool square=Mathf.Max(width,height)<1.29f*Mathf.Min(width,height);
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            var centre=c+x*(width*(i+.5f)-a*.5f)+y*(height*(j+.5f)-b*.5f);
            float bearing=pattern.Next(square?4:2)*(square?90f:180f)+14f*((float)pattern.NextDouble()-.5f);
            float flush=.5f+.5f*Mathf.Sin(4.23f*centre.x+3.57f*centre.z+2.1f*centre.y);
            float vigour=.79f+.24f*flush+.19f*(float)pattern.NextDouble();
            tiles.Add(Matrix4x4.TRS(centre,rot*Quaternion.Euler(0,0,bearing),new Vector3(width,height,vigour)));
        }
    }
    static Mesh Spray(){
        var pos=new List<Vector3>(); var col=new List<Color32>(); var idx=new List<int>();
        var flex=new List<Vector4>();
        var rand=new System.Random(23741);
        float R(){return (float)rand.NextDouble();}
        Vector3 root=Vector3.zero;
        // TEXCOORD1 records the common branch pivot, bend and blade stations.
        // The shader uses the same pivot when retracting detail into the bed.
        void Point(Vector3 p,Color rgb,float shade,float node,float blade){
            pos.Add(p);
            Color32 q=rgb*shade;q.a=36;col.Add(q);
            flex.Add(new Vector4(root.x,root.y,node,blade));
        }
        void Tri(int a,int b,int c){idx.Add(a);idx.Add(b);idx.Add(c);}
        for(int i=0;i<24;i++){
            float angle=6.283185f*R();
            root=new Vector3((i%6+.14f+.72f*R())/6f-.5f,(i/6+.08f+.84f*R())/4f-.5f,-.021f);
            // Correlated flush across several nodes with occasional longer leaders.
            float flush=.5f+.5f*Mathf.Sin(7.2f*root.x+4.8f*root.y+1.1f*Mathf.Sin(8f*root.y));
            float h=.054f+.033f*flush+.034f*R()+(i%11==0?.022f:0f);
            Vector3 lean=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0)*(.035f+.053f*R());
            Vector3 end=root+lean+Vector3.forward*h;
            Vector3 joint=Vector3.Lerp(root,end,.52f)-lean*.13f;
            Color green=Color.Lerp(new Color(.17f,.259f,.102f),new Color(.374f,.472f,.193f),.23f*flush+.77f*R()*R());
            Color wood=Color.Lerp(new Color(.226f,.152f,.071f),green,.36f);
            int stem=pos.Count;
            for(int q=0;q<3;q++){
                float az=angle+q*2.0943951f;
                var edge=new Vector3(Mathf.Cos(az),Mathf.Sin(az),0f)*.0048f;
                Point(root+edge,wood,.69f,0,0);
                Point(joint+edge*.71f,wood,.91f,.31f,0);
            }
            Point(end,wood,1.09f,1,0);
            for(int q=0;q<3;q++){
                int a=stem+q*2,b=stem+(q*2+2)%6;
                Tri(a,b,a+1);Tri(a+1,b,b+1);Tri(a+1,b+1,stem+6);
            }
            // Two decussate pairs and an upright terminal bud. The two sides
            // roll in opposite directions about a raised, bowed midrib.
            for(int j=0;j<5;j++){
                bool lower=j<2,bud=j==4;
                Vector3 start=lower?joint:end;
                float bend=lower?.31f:1f;
                float t=angle+(j/2)*1.571f+(j%2)*Mathf.PI+.39f*(R()-.5f);
                var dir=new Vector3(Mathf.Cos(t),Mathf.Sin(t),0);
                float spread=(bud?.052f:lower?.138f:.115f)*(.82f+.41f*R());
                Vector3 tip=start+dir*spread+Vector3.forward*((bud?.043f:lower?.002f:.014f)+.021f*(R()-.35f));
                Color leaf=Color.Lerp(green,new Color(.427f,.517f,.201f),lower?.03f:bud?.52f:.16f+.16f*flush);
                Vector3 width=Vector3.Cross(Vector3.forward,dir)*((bud?.027f:.044f)*(.87f+.36f*R()));
                width.z=(R()-.5f)*.019f;
                var arch=Vector3.forward*(.006f+.005f*R());
                var low=Vector3.Lerp(start,tip,.31f)+arch*.18f;
                var high=Vector3.Lerp(start,tip,.72f)+arch*.25f;
                int v=pos.Count;
                Point(start,leaf,.64f,bend,0);
                Point(low-width*.86f,leaf,.77f,bend,.31f);
                Point(high-width,leaf,.93f,bend,.72f);
                Point(tip,leaf,bud?1.18f:1.11f,bend,1);
                Point(high+width*.94f,leaf,1.01f,bend,.72f);
                Point(low+width*.83f,leaf,.84f,bend,.31f);
                Point(Vector3.Lerp(start,tip,.51f)+arch,leaf,1.073f,bend,.51f);
                for(int q=0;q<6;q++)Tri(v+6,v+q,v+(q+1)%6);
            }
        }
        var mesh=new Mesh{name="修剪篱 · 对生枝与顶芽"};
        mesh.SetVertices(pos);mesh.SetColors(col);mesh.SetUVs(1,flex);mesh.SetTriangles(idx,0);
        var bounds=mesh.bounds;
        bounds.Expand(new Vector3(.31f,.31f,.09f));
        mesh.bounds=bounds;
        mesh.UploadMeshData(true);
        return mesh;
    }
    void LateUpdate(){
        if(!mesh||!walk||!walk.eye||walk.Quality==0)return;
        float radius=walk.Quality==2?24:13;
        var cam=walk.eye;
        GeometryUtility.CalculateFrustumPlanes(cam,planes);
        // Include neighbouring shoots that cast onto the visible face.
        for(int j=0;j<planes.Length;j++)planes[j].distance+=1.2f;
        int n=0;
        Vector3 eye=cam.transform.position;
        float range2=radius*radius;
        for(int j=0;j<strips.Count;j++){
            var strip=strips[j];
            if(strip.visible.SqrDistance(eye)>range2||!GeometryUtility.TestPlanesAABB(planes,strip.visible))continue;
            for(int k=strip.first;k<strip.limit;k++){
                var tile=tiles[k];
                // Shader retreat finishes one metre before the submission limit.
                var offset=new Vector3(tile.m03-eye.x,tile.m13-eye.y,tile.m23-eye.z);
                if(offset.sqrMagnitude>range2)continue;
                group[n++]=tile;
                if(n==group.Length){Draw(n);n=0;}
            }
        }
        if(n>0)Draw(n);
    }
    void Draw(int n){
        Graphics.DrawMeshInstanced(mesh,0,foliage,group,n,null,ShadowCastingMode.On,true,23,walk.eye,LightProbeUsage.Off,null);
    }
    void OnDestroy(){
        if(mesh)Destroy(mesh);
    }
}
