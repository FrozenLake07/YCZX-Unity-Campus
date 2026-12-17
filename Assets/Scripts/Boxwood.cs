using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

// Metric beds gathered during scene assembly. Leaves can be culled independently
// from each trimmed core, which continues to cast the hedge shadow.
public sealed class Boxwood : MonoBehaviour {
    public Walk walk;
    public Material foliage;
    public Bounds[] beds;
    Mesh mesh;
    readonly List<Matrix4x4> tiles=new List<Matrix4x4>(6000);
    readonly List<int> ends=new List<int>();
    readonly Matrix4x4[] group=new Matrix4x4[512];
    readonly Plane[] planes=new Plane[6];

    void Awake(){
        if(!SystemInfo.supportsInstancing)return;
        mesh=Spray();
        foreach(var bed in beds){
            var z=bed.size;var c=bed.center;
            Face(c+Vector3.up*(.5f*z.y),Vector3.right,Vector3.back,z.x,z.z);
            for(int sign=-1;sign<=1;sign+=2){
                Face(c+Vector3.forward*(.5f*z.z*sign),Vector3.right*sign,Vector3.up,z.x,z.y);
                Face(c+Vector3.right*(.5f*z.x*sign),Vector3.back*sign,Vector3.up,z.z,z.y);
            }
            ends.Add(tiles.Count);
        }
    }
    void Face(Vector3 c,Vector3 x,Vector3 y,float a,float b){
        int w=Mathf.Max(1,Mathf.RoundToInt(a/.385f)),h=Mathf.Max(1,Mathf.RoundToInt(b/.385f));
        var rot=Quaternion.LookRotation(Vector3.Cross(x,y),y);
        for(int j=0;j<h;j++)for(int i=0;i<w;i++){
            var centre=c+x*(a*((i+.5f)/w-.5f))+y*(b*((j+.5f)/h-.5f));
            int turn=(tiles.Count*37+i*13+j*23)%7;
            // The clipping plane remains straight. Offset only the terminal
            // shoots within their individual patches to break the tiled seam.
            float bearing=(turn>=3?180f:0f)+2.9f*(turn-3);
            tiles.Add(Matrix4x4.TRS(centre,rot*Quaternion.Euler(0,0,bearing),new Vector3(a/w,b/h,.84f+.067f*turn)));
        }
    }
    static Mesh Spray(){
        var pos=new List<Vector3>();var col=new List<Color32>();var idx=new List<int>();
        var rand=new System.Random(23741);
        float R(){return (float)rand.NextDouble();}
        void Point(Vector3 p,Color rgb,float s){
            pos.Add(p);Color32 q=rgb*s;q.a=36;col.Add(q);
        }
        void Face3(int a,int b,int c){idx.Add(a);idx.Add(b);idx.Add(c);}
        void Stem(Vector3 root,Vector3 end,Color tint){
            int first=pos.Count;
            for(int j=0;j<3;j++){
                float a=j*2.0943951f;
                var offset=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0f)*.0037f;
                Point(root+offset,tint,.67f);
                Point(end+offset*.61f,tint,.94f);
            }
            for(int j=0;j<3;j++){
                int a=first+2*j,b=first+(2*j+2)%6;
                Face3(a,b,a+1);
                Face3(a+1,b,b+1);
            }
        }
        for(int i=0;i<40;i++){
            float t=6.283185f*R();
            Vector3 c=new Vector3((i%8+R())/8f-.5f,(i/8+R())/5f-.5f,-.016f);
            float h=.018f+.038f*R()+(i%17==0?.029f:0f);
            Color green=Color.Lerp(new Color(.15f,.24f,.088f),new Color(.445f,.53f,.211f),Mathf.Pow(R(),1.65f));
            var top=c+new Vector3(.018f*Mathf.Cos(t),.012f*Mathf.Sin(t),h*.79f+.009f);
            Stem(c,top,Color.Lerp(new Color(.235f,.15f,.067f),green,.37f));
            for(int j=0;j<4;j++){
                // Two opposing pairs at staggered nodes. Keep the original
                // sequence of draws so the 40 recorded root patches repeat.
                float angle=t+(j/2)*1.571f+(j%2)*Mathf.PI+.23f*(R()-.5f);
                Vector3 start=Vector3.Lerp(c,top,j<2?.47f:.94f);
                Vector3 dir=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                Vector3 side=Vector3.Cross(Vector3.forward,dir)*(.029f+.019f*R());
                Vector3 tip=start+dir*(.091f+.063f*R())+Vector3.forward*h*(.31f+.34f*R());
                Vector3 bow=Vector3.forward*(.006f+.003f*Mathf.Sin(angle*3f));
                Vector3 shoulder=Vector3.Lerp(start,tip,.27f)+bow*.75f;
                Vector3 mid=Vector3.Lerp(start,tip,.535f)+bow;
                Vector3 end=Vector3.Lerp(start,tip,.794f)+bow*.57f;
                int v=pos.Count;
                Point(start,green,.57f);
                Point(shoulder-side*.74f,green,.76f);
                Point(mid-side,green,.89f);
                Point(end-side*.76f,green,.98f);
                Point(tip,green,1.18f);
                Point(end+side*.71f,green,1.06f);
                Point(mid+side*.94f,green,.94f);
                Point(shoulder+side*.77f,green,.81f);
                Point(mid+Vector3.forward*.0023f,green,1.135f);
                for(int q=0;q<8;q++)Face3(v+8,v+q,v+(q+1)%8);
            }
        }
        var mesh=new Mesh{name="修剪篱 · 叶簇"};
        mesh.SetVertices(pos);mesh.SetColors(col);mesh.SetTriangles(idx,0);mesh.RecalculateBounds();mesh.UploadMeshData(true);return mesh;
    }
    void LateUpdate(){
        if(!mesh||!walk||!walk.eye||walk.Quality==0)return;
        float radius=walk.Quality==2?24:13;
        var cam=walk.eye;
        GeometryUtility.CalculateFrustumPlanes(cam,planes);
        int n=0;
        for(int j=0;j<beds.Length;j++){
            var b=beds[j];b.Expand(.36f);
            if(b.SqrDistance(cam.transform.position)>radius*radius||!GeometryUtility.TestPlanesAABB(planes,b))continue;
            for(int k=j==0?0:ends[j-1];k<ends[j];k++){
                group[n++]=tiles[k];
                if(n==group.Length){Draw(n);n=0;}
            }
        }
        if(n>0)Draw(n);
    }
    void Draw(int n){
        Graphics.DrawMeshInstanced(mesh,0,foliage,group,n,null,ShadowCastingMode.Off,true,23,walk.eye,LightProbeUsage.Off,null);
    }
    void OnDestroy(){
        if(mesh)Destroy(mesh);
    }
}
