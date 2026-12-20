using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Schematic off-site scenery from the project's original aerial shoot.
// Open streets and gardens below the existing skyline. No colliders or
// changes to the walkable area. This is not surveyed campus geometry.
internal static class DistantGround
{
    public static void Install(Transform parent, Material mat)
    {
        var root=new GameObject("校外 · 鸟瞰背景（示意）");
        root.transform.SetParent(parent,false);
        var points=new List<Vector3>();
        var tint=new List<Color32>();
        var tris=new List<int>();
        var rand=new System.Random(71803);
        float Pick(float a,float b)=>Mathf.Lerp(a,b,(float)rand.NextDouble());
        Color32 C(int r,int g,int b,int k=0)=>new Color32((byte)r,(byte)g,(byte)b,(byte)k);
        void V(float x,float y,float z,Color32 c){points.Add(new Vector3(x,y,z));tint.Add(c);}
        void T(int a,int b,int c){tris.Add(a);tris.Add(b);tris.Add(c);}
        void Plane(float a,float b,float z,float w,float h,Color32 c)
        {
            int n=points.Count;
            V(a,h,z,c);V(a,h,w,c);V(b,h,w,c);V(b,h,z,c);
            T(n,n+1,n+2);T(n,n+2,n+3);
        }
        void Commit(string title,bool shadows)
        {
            var m=new Mesh{name=title,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            m.SetVertices(points);m.SetColors(tint);m.SetTriangles(tris,0);m.RecalculateBounds();
            m.RecalculateNormals();
            var o=new GameObject(title);o.transform.SetParent(root.transform,false);o.layer=8;
            o.AddComponent<MeshFilter>().sharedMesh=m;
            var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
            r.shadowCastingMode=shadows?UnityEngine.Rendering.ShadowCastingMode.TwoSided:UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows=true;
            r.lightProbeUsage=LightProbeUsage.Off;
            r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            points.Clear();tint.Clear();tris.Clear();
        }
        var asphalt=C(85,88,88,2);var walkStone=C(156,153,141,3);
        var lawn=C(85,107,73,1);var dash=C(172,173,159,9);
        // Four skirts lie below the existing street, pavement, river and lawns.
        // There is no geometry in the campus interior.
        var baseTint=C(109,121,96,9);
        Plane(-1480,1510,73,1540,-1.13f,baseTint);
        Plane(-1480,1510,-1610,-291,-1.13f,baseTint);
        Plane(-1480,-164.9f,-291,73,-1.13f,baseTint);
        Plane(318.9f,1510,-291,73,-1.13f,baseTint);
        // The low suburban courtyards are slightly different from one another.
        void Courts(float a,float b,float z,float w)
        {
            for(float x=a;x<b;){
                float X=Mathf.Min(b,x+Pick(50,98));
                for(float t=z;t<w;){
                    float Z=Mathf.Min(w,t+Pick(31,59));
                    int k=rand.Next(-7,8);
                    Plane(x,X,t,Z,-1.065f,C(119+k,128+k,106+k,9));
                    if(X-x>17 && Z-t>18){
                        Plane(x+1,X-1,t+1,Z-1,-1.015f,C(144+k,143+k,132+k,3));
                        Plane(x+4,X-Pick(6,11),t+4,Z-5,-.967f,lawn);
                        Plane(x+7,X-6,t+9,t+12,-.940f,walkStone);
                    }
                    t=Z;
                }
                x=X;
            }
        }
        Courts(-570,705,84,520);
        Courts(-570,705,-620,-307);
        Courts(-570,-254,-307,84);
        Courts(389,705,-307,84);
        void Road(bool ns,float u,float a,float b,float half)
        {
            void Strip(float l,float r,float s,float t,float h,Color32 c)
            {
                if(ns)Plane(u+l,u+r,s,t,h,c);else Plane(s,t,u+l,u+r,h,c);
            }
            float y=ns?-.805f:-.892f;
            Strip(-half-1.65f,half+1.65f,a,b,y,walkStone);
            Strip(-half,half,a,b,y+.028f,asphalt);
            for(float s=a+7;s<b-9;s+=9)Strip(-.086f,.086f,s,s+3.1f,y+.055f,dash);
        }
        // Continue the existing road axes only beyond their modelled ends.
        Road(false,94.3f,-567,700,3.67f);
        Road(false,148,-567,700,4.15f);
        Road(false,-302.2f,319,700,4.25f);
        Road(false,-302.2f,-567,-251,4.25f);
        Road(false,-402,-567,700,5);
        Road(true,-181.25f,69,501,12.4f);
        Road(true,327.65f,73,501,6.89f);
        Road(true,-274,-609,511,5.65f);
        Road(true,455,-609,511,5.18f);
        Plane(-164.6f,319,83.43f,87.89f,-.846f,lawn);
        // The far side of Luming Road and its planting strips are authored in city176.
        Plane(389,406,-291,72,-.864f,lawn);
        Plane(-267,-254,-291,69,-.867f,lawn);
        Commit("Off-site courts and verges",false);

        // Modest distant crowns. The collision mesh also contains the skyline blocks.
        Physics.SyncTransforms();
        bool Occupied(float x,float z)
        {
            return Physics.Raycast(new Vector3(x,123,z),Vector3.down,out var hit,124.35f,
                1<<15,QueryTriggerInteraction.Ignore) && hit.point.y>-.23f;
        }
        void Crown(float x,float y,float z,float r,float height,int shade)
        {
            const int N=7;
            float yaw=Pick(0,6.28f);
            int start=points.Count;
            for(int ring=0;ring<3;ring++)
            {
                int k=shade+ring*13;
                for(int j=0;j<N;j++){
                    float a=yaw+j*6.283185f/N+ring*.31f;
                    float radius=r*Pick(.83f,1.12f)*(ring==1?1f:.67f);
                    int c=k+rand.Next(-5,6);
                    V(x+radius*Mathf.Cos(a),y+height*((ring-1)*.55f+Pick(-.16f,.16f)),
                      z+radius*Mathf.Sin(a),C(49+c,71+c,39+c));
                }
            }
            int tip=points.Count;V(x,y+height*.88f,z,C(83+shade,106+shade,68+shade));
            for(int j=0;j<N;j++){
                int a=start+j,b=start+(j+1)%N;
                for(int k=0;k<2;k++){T(a,a+N,b);T(b,a+N,b+N);a+=N;b+=N;}
                T(a,tip,b);
            }
        }
        int trees=0;
        void Row(bool ns,float line,float s,float end,float spacing)
        {
            for(float u=s+2;u<end-2;u+=spacing*Pick(.83f,1.22f)){
                float x=ns?line+Pick(-.58f,.58f):u,z=ns?u:line+Pick(-.58f,.58f);
                if(rand.NextDouble()<.095)continue;
                if(!ns && (Mathf.Abs(x+181.25f)<17 || Mathf.Abs(x-327.65f)<12 ||
                    Mathf.Abs(x+274)<11 || Mathf.Abs(x-455)<11))continue;
                if(ns && (Mathf.Abs(z-94.3f)<9 || Mathf.Abs(z-148)<9 || Mathf.Abs(z+302)<10))continue;
                float r=Pick(1.92f,3.03f);
                if(Occupied(x,z)||Occupied(x-r,z)||Occupied(x+r,z)||Occupied(x,z+r)||Occupied(x,z-r))continue;
                float y=Pick(2.15f,3.65f);
                int hue=rand.Next(-8,15);
                int p=points.Count;
                for(int i=0;i<5;i++){
                    float a=i*1.256637f;
                    V(x+.17f*Mathf.Cos(a),-1.16f,z+.17f*Mathf.Sin(a),C(74,68,57));
                }
                V(x,y+.2f,z,C(76,73,62));
                for(int i=0;i<5;i++)T(p+i,p+5,p+(i+1)%5);
                Crown(x,y,z,r*.91f,r,hue);
                for(int i=0;i<3;i++){
                    float a=2.094f*i+Pick(-.62f,.62f);
                    Crown(x+r*.64f*Mathf.Cos(a),y+Pick(-.60f,.36f),z+r*.64f*Mathf.Sin(a),
                          r*.61f,r*.73f,hue+rand.Next(-8,7));
                }
                trees++;
            }
        }
        // River verges 86 and 101.4 are shared native trees in river_trees176.
        // Preserve Random(71803) for later streets. Occupancy before the transfer:
        // 64 + 67 accepted sites, 7 + 17 early exclusions, 11 occupied.
        const int riverRowDraws = (64+67)*271 + (7+17)*3 + 11*4;
        for(int i=0;i<riverRowDraws;i++)rand.NextDouble();
        Row(false,138,-264,451,6.8f);
        Row(false,157,-262,451,8);
        // These two rows are now instanced native crowns in the campus mesh.
        // Keep all later streets on the original seed-71803 sequence. The 17.5
        // rows had 62+49 accepted sites, 10+8 exclusions before occupancy.
        // Per accepted tree: 4 site draws, 2 stem, 4*(1+21*3) crown, 3*3 lobes.
        const int southRowDraws = (62+49)*271 + (10+8)*3;
        for(int i=0;i<southRowDraws;i++)rand.NextDouble();
        Row(false,-391,-106,446,8.5f);
        Row(true,393.4f,-290,85,7.3f);
        Row(true,-260.5f,-288,87,6.8f);
        Row(true,342.5f,75,247,7.5f);
        Row(true,-204.2f,71,220,7.2f);
        Commit("Off-site avenues",true);
        Debug.Log("AERIAL backdrop trees "+trees);
    }
}
