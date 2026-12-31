using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The grass is attached to the measured surface in Blender. Each record is a root
// matrix, including its local slope. Never expand these records into scene objects.
public sealed class Meadow : MonoBehaviour
{
    const float Cell = 5f;
    const int Limit = 500;
    const int MaxForms = 32;
    struct Sample
    {
        public Matrix4x4 xf;
        public int type;
        public float weight;
    }
    sealed class Tile
    {
        public Bounds box;
        public readonly List<Sample> clumps = new List<Sample>(48);
    }
    sealed class Form
    {
        public Mesh model;
        public int live, triangles;
        public float reach179;
        public readonly Matrix4x4[] copies = new Matrix4x4[Limit];
    }
    readonly Plane[] planes = new Plane[6];
    readonly Dictionary<int,Tile> tiles = new Dictionary<int,Tile>(1800);
    Walk owner;
    Material sprig;
    Form[] forms;
    static readonly int Limits = Shader.PropertyToID("_LMGrassRange");
    static int Id(int x,int z){return (x<<16) | (z&65535);}
    static int Grid(float v){return Mathf.FloorToInt(v/Cell);}
    public int Visible {get;private set;}
    public int Batches {get;private set;}
    public int Total {get;private set;}
    public int TriangleCount {get;private set;}
    // Keep the same subset when stepping down a quality tier or moving the camera.
    static float Fraction(int x)
    {
        unchecked {
            uint m=(uint)x+0xe3710893u;
            m^=m>>16; m*=0x7feb352du; m^=m>>15; m*=0x846ca68bu; m^=m>>16;
            return (m&0xffffff)/16777216f;
        }
    }
    // GR11 lawn forms 0..6 have a separate tip triangle above a two-face
    // lower section. Join only the two EXACT shared positions on its seam.
    // Keep all triangles, their winding, and the colours of both endpoints.
    static void Weld179(ref Vector3[] src,ref Color32[] green,List<Vector4> dry,int[] faces)
    {
        int n=src.Length;
        var seam=new Dictionary<Vector3,int>(n/3);
        for(int t=0;t<faces.Length;t+=3){
            int lows=0;
            for(int k=t;k<t+3;k++)if(src[faces[k]].y<=.007f)lows++;
            if(lows!=1)continue;
            for(int k=t;k<t+3;k++){
                int j=faces[k];
                if(src[j].y>.007f)seam[src[j]]=j;
            }
        }
        var parent=new int[n];
        for(int i=0;i<n;i++)parent[i]=i;
        for(int t=0;t<faces.Length;t+=3){
            int a=faces[t],b=faces[t+1],c=faces[t+2];
            if(src[a].y>src[c].y){int j=c;c=a;a=j;}
            if(src[b].y>src[c].y){int j=c;c=b;b=j;}
            if(src[a].y<=.007f||src[b].y<=.007f)continue;
            if(!seam.TryGetValue(src[a],out int left)||!seam.TryGetValue(src[b],out int right))continue;
            if(a==left||b==right||left==right)continue;
            parent[a]=left;parent[b]=right;
            green[left]=Color32.Lerp(green[left],green[a],.48f);
            green[right]=Color32.Lerp(green[right],green[b],.48f);
            dry[left]=Vector4.Lerp(dry[left],dry[a],.48f);
            dry[right]=Vector4.Lerp(dry[right],dry[b],.48f);
        }
        int count=0;
        var remap=new int[n];
        for(int i=0;i<n;i++)if(parent[i]==i){
            remap[i]=count;
            src[count]=src[i];green[count]=green[i];dry[count]=dry[i];
            count++;
        }
        for(int j=0;j<faces.Length;j++)faces[j]=remap[parent[faces[j]]];
        Array.Resize(ref src,count);
        Array.Resize(ref green,count);
        dry.RemoveRange(count,n-count);
    }

    // In GR11 the lower triangle runs right -> left -> shoulder. The cap
    // runs right shoulder -> left shoulder -> tip. Store both blade station
    // and lateral position in the existing pivot.w. No new vertex stream.
    const float Left=1f,Right=3f,Spine=5f;
    static Vector4 Pivot(Vector3 root,float code)
    {
        return new Vector4(root.x,root.y,root.z,code);
    }
    static void Roots179(Vector3[] src,int[] faces,List<Vector4> foot)
    {
        for(int t=0;t<faces.Length;t+=3){
            int a=faces[t],b=faces[t+1],c=faces[t+2];
            if(src[a].y>src[c].y){int j=a;a=b;b=c;c=j;}
            if(src[b].y>src[c].y){int j=b;b=a;a=c;c=j;}
            if(src[a].y>.007f||src[b].y>.007f)continue;
            var p=(src[a]+src[b])*.5f;
            foot[a]=Pivot(p,Right);foot[b]=Pivot(p,Left);foot[c]=Pivot(p,Spine+1f);
        }
        // Recurve only the welded pair. Both shoulders rotate about the
        // same centre so the V does not separate under the wind load.
        for(int t=0;t<faces.Length;t+=3){
            int a=faces[t],b=faces[t+1],c=faces[t+2];
            if(src[a].y>src[c].y){int j=a;a=b;b=c;c=j;}
            if(src[b].y>src[c].y){int j=b;b=a;a=c;c=j;}
            if(src[a].y<=.007f||src[b].y<=.007f)continue;
            if(foot[a].w<.5f&&foot[b].w<.5f)continue;
            Vector3 p=foot[a].w>.5f?foot[a]:foot[b];
            Vector3 mid=.5f*(src[a]+src[b]),edge=.5f*(src[a]-src[b]);
            Vector3 axis=src[c]-p;
            float station=Mathf.Clamp((mid.y-p.y)/axis.y,.3f,.77f);
            float turn=Fraction(c+397)*2f-1f;
            // Vary the shoulder height along the existing arc and turn the
            // upper portion of the ribbon away from its basal plane.
            mid=Vector3.Lerp(mid,p+axis*station,.16f+.12f*turn);
            mid.y+=axis.y*(.035f+.026f*turn);
            edge=edge*(1.11f-.09f*turn)+Vector3.Cross(Vector3.up,edge)*(.46f*turn);
            src[a]=mid+edge;src[b]=mid-edge;
            foot[a]=Pivot(p,Right+station);foot[b]=Pivot(p,Left+station);
            foot[c]=Pivot(p,Spine+1f);
        }
    }

    // A conservative transformed box includes the mesh's wind allowance.
    // The component-wise absolute matrix also works on mirrored banks.
    static Vector3 Extents179(Matrix4x4 m,Vector3 e)
    {
        return new Vector3(
            Mathf.Abs(m.m00)*e.x+Mathf.Abs(m.m01)*e.y+Mathf.Abs(m.m02)*e.z,
            Mathf.Abs(m.m10)*e.x+Mathf.Abs(m.m11)*e.y+Mathf.Abs(m.m12)*e.z,
            Mathf.Abs(m.m20)*e.x+Mathf.Abs(m.m21)*e.y+Mathf.Abs(m.m22)*e.z);
    }

    // Fold only isolated living blades whose basal pair sits at ground level.
    // Stalks, connected plants, flowers and fallen leaves retain their topology.
    // The existing endpoints are retained. Extra vertices model the arched
    // cross-section, so the ridge catches side light without moving the root.
    static Mesh Blades(string name,Vector3[] src,Color32[] green,List<Vector4> autumn,int[] faces,bool lawn=false)
    {
        if(lawn)Weld179(ref src,ref green,autumn,faces);
        var color=new List<Color32>(green);
        var dry=new List<Vector4>(autumn);
        var foot=new List<Vector4>(src.Length*2);
        var idx=new List<int>(faces.Length*3);
        var use=new int[src.Length];
        for(int i=0;i<src.Length;i++)foot.Add(Vector4.zero);
        if(lawn)Roots179(src,faces,foot);
        var pos=new List<Vector3>(src);
        foreach(int j in faces)use[j]++;
        void Face(int a,int b,int c){idx.Add(a);idx.Add(b);idx.Add(c);}
        int Add(int low,int high,Vector3 p,Vector4 origin,float side){
            int j=pos.Count;
            pos.Add(p);
            color.Add(Color32.Lerp(green[low],green[high],.52f));
            dry.Add(Vector4.Lerp(autumn[low],autumn[high],.52f));
            origin.w=side;
            foot.Add(origin);
            return j;
        }
        for(int i=0;i<faces.Length;i+=3){
            int a=faces[i],b=faces[i+1],tip=faces[i+2];
            if(src[a].y>src[tip].y){int j=a;a=b;b=tip;tip=j;}
            if(src[b].y>src[tip].y){int j=b;b=a;a=tip;tip=j;}
            if(use[a]!=1||use[b]!=1||use[tip]!=1||autumn[a].w>.5f||
               Mathf.Max(src[a].y,src[b].y)>.007f||src[tip].y<.012f){
                Face(a,b,tip);continue;
            }
            Vector3 edge=src[b]-src[a];
            Vector3 centre=(src[a]+src[b])*.5f;
            Vector3 axis=src[tip]-centre;
            if(edge.sqrMagnitude<.00000001f||edge.sqrMagnitude>.00045f){
                Face(a,b,tip);continue;
            }
            var origin=Pivot(centre,Left);
            foot[a]=origin;foot[b]=Pivot(centre,Right);foot[tip]=Pivot(centre,Spine+1f);
            float size=edge.magnitude;
            Vector3 fold=Vector3.Cross(axis,edge).normalized*size;
            float turn=2f*Fraction(tip+73)-1f;
            float station=.49f+.078f*turn;
            Vector3 mid=centre+axis*(station-.09f)+Vector3.up*axis.y*(.19f+.05f*turn);
            Vector3 half=edge*(.36f-.031f*turn)+fold*(.104f*turn);
            int left=Add(a,tip,mid-half,origin,Left+station);
            int right=Add(b,tip,mid+half,origin,Right+station);
            int rib=Add(a,tip,mid+fold*(.213f-.048f*turn),origin,Spine+station);
            Face(a,b,rib);Face(a,rib,left);Face(b,right,rib);
            Face(left,rib,tip);Face(rib,right,tip);
        }
        var mesh=new Mesh{name=name};
        if(pos.Count>65535)mesh.indexFormat=IndexFormat.UInt32;
        mesh.SetVertices(pos);mesh.SetColors(color);mesh.SetUVs(0,dry);mesh.SetUVs(1,foot);
        mesh.SetTriangles(idx,0);
        var bounds=mesh.bounds;bounds.Expand(.21f);mesh.bounds=bounds;
        mesh.UploadMeshData(true);
        return mesh;
    }
    static Mesh Plant(BinaryReader br,int index,int n,int t)
    {
        var pos = new Vector3[n];
        var main = new Color32[n];
        var dried = new List<Vector4>(n);
        var tris = new int[t*3];
        for(int j=0;j<n;++j) pos[j]=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
        for(int j=0;j<n;++j) main[j]=new Color32(br.ReadByte(),br.ReadByte(),br.ReadByte(),br.ReadByte());
        for(int j=0;j<n;++j){
            byte r=br.ReadByte(),g=br.ReadByte(),b=br.ReadByte(),fall=br.ReadByte();
            dried.Add(new Vector4(r/255f,g/255f,b/255f,fall));
        }
        for(int j=0;j<tris.Length;++j){
            int a=br.ReadUInt16();
            if(a>=n)throw new InvalidDataException("Grass vertex index");
            tris[j]=a;
        }
        return Blades("林下 · "+index.ToString("D2"),pos,main,dried,tris,index<7);
    }
    // Only extend the eight lawn faces if the exported root positions and
    // normals match the mirror pool profile. No walkable surface is changed.
    const float PoolZ=-108.765f, Inner=9.235416f, Outer=11.027136f, PathHalf=.939f;
    const float Crest=.676f, Drop=.961f, Run=Outer-Inner;
    const float Strip=(Inner-PathHalf)/5.5f;
    int supportedFaces;
    Form[] bankForms;
    readonly List<Bounds> bankBounds179=new List<Bounds>(48);
    readonly List<Sample> bank=new List<Sample>(48);
    static Vector3 Outward(int side)
    {
        return side==0?Vector3.right:side==1?Vector3.left:side==2?Vector3.forward:Vector3.back;
    }
    void CheckBank(Vector3 root,Matrix4x4 m)
    {
        float x=root.x,z=root.z-PoolZ,r=Mathf.Max(Mathf.Abs(x),Mathf.Abs(z));
        if(r<Inner||r>Outer||Mathf.Min(Mathf.Abs(x),Mathf.Abs(z))<PathHalf)return;
        float depth=Crest-(r-Inner)*Drop/Run-root.y;
        if(depth<-.001f||depth>.018f)return;
        bool eastWest=Mathf.Abs(x)>Mathf.Abs(z);
        int side=eastWest?(x>0?0:1):(z>0?2:3);
        var normal=(Outward(side)*Drop+Vector3.up*Run).normalized;
        if(Vector3.Dot(normal,new Vector3(m.m01,m.m11,m.m21).normalized)<.9999f)return;
        supportedFaces|=1<<(side*2+((eastWest?z:x)>0?1:0));
    }
    // A small library of three rectangular meshes and one wedge is shared by
    // all banks. Sample by sloping area, including the mitre cuts, then
    // gather neighbouring stems without crossing a strip edge.
    static Form GrassStrip(int shape,float length)
    {
        bool wedge=shape==3;
        float lo=wedge?Strip*.5f:Strip,extra=wedge?Run:0f;
        int nt=Mathf.RoundToInt((lo+.5f*extra)*length*1950f);
        int n=nt*3;
        var pos=new Vector3[n];
        var color=new Color32[n];
        var autumn=new List<Vector4>(n);
        var indices=new int[n];
        for(int b=0;b<nt;b++){
            int s=(shape+1)*100000+b*10;
            float t=Fraction(s);
            // Area below t is proportional to t*(lo+extra*t/2).
            if(wedge)t=(Mathf.Sqrt(lo*lo+extra*(2f*lo+extra)*t)-lo)/extra;
            t=.008f+.984f*t;
            float width=lo+t*extra;
            float lateral=Fraction(s+1)*(width-(wedge?.028f:0f));
            float drift=Mathf.Sin(19f*lateral+7.4f*t+shape)*Mathf.Sin(33f*t-6f*lateral);
            lateral+=.023f*drift*Mathf.Clamp01(Mathf.Min(lateral,width-(wedge?.028f:0f)-lateral)*23f);
            float u=lateral-.5f*(lo+.5f*extra),w=(t-.5f)*length;
            float angle=Fraction(s+2)*Mathf.PI;
            float halfWidth=.0023f+.0025f*Fraction(s+3);
            var edge=new Vector3(Mathf.Cos(angle)*halfWidth,0,Mathf.Sin(angle)*halfWidth);
            float height=(.027f+.038f*Fraction(s+4))*(1f+.132f*drift);
            var foot=new Vector3(u,-.0016f,w);
            var tip=new Vector3(u+.028f*(Fraction(s+5)-.5f),height,w+height*(.56f*Fraction(s+6)-.52f));
            float value=.82f+.32f*Fraction(s+7);
            float dry=Fraction(s+8);
            int i=3*b;
            pos[i]=foot-edge;pos[i+1]=foot+edge;pos[i+2]=tip;
            for(int j=0;j<3;j++){
                float f=value*(j==2?1f:.61f);
                // Alpha distinguishes these strips from ordinary tuft meshes.
                color[i+j]=new Color32((byte)((99+33*dry)*f),(byte)((143+11*dry)*f),(byte)((71-12*dry)*f),255);
                autumn.Add(new Vector4(.61f*f,.507f*f,.249f*f,0));
                indices[i+j]=i+j;
            }
        }
        var m=Blades("镜池 · 坡面细草 "+shape,pos,color,autumn,indices);
        return new Form{model=m,triangles=(int)m.GetIndexCount(0)/3};
    }
    void PlantBank()
    {
        if(supportedFaces!=255)return;
        float length=Mathf.Sqrt(Run*Run+Drop*Drop);
        bankForms=new Form[4];
        for(int i=0;i<4;i++)bankForms[i]=GrassStrip(i,length);
        for(int side=0;side<4;side++)for(int sign=-1;sign<=1;sign+=2){
            Vector3 radial=Outward(side),across=(side<2?Vector3.forward:Vector3.right)*sign;
            Vector3 up=(radial*Drop+Vector3.up*Run)/length;
            Vector3 down=(radial*Run-Vector3.up*Drop)/length;
            Vector3 center=new Vector3(0,Crest-Drop*.5f,PoolZ)+radial*(Inner+.5f*Run);
            for(int j=0;j<6;j++){
                float span=j<5?Strip:.5f*(Run+Strip);
                Vector3 root=center+across*(PathHalf+Strip*j+.5f*span);
                var m=Matrix4x4.identity;
                m.SetColumn(0,across);m.SetColumn(1,up);m.SetColumn(2,down);
                m.SetColumn(3,new Vector4(root.x,root.y,root.z,1));
                int type=j==5?3:(side*2+sign+1+j)%3;
                bank.Add(new Sample{xf=m,type=type});
                var local179=bankForms[type].model.bounds;
                bankBounds179.Add(new Bounds(m.MultiplyPoint3x4(local179.center),
                                             2f*Extents179(m,local179.extents)));
            }
        }
    }
    public void Bind(Walk player,Material source)
    {
        owner=player;
        if(!SystemInfo.supportsInstancing||!source||!source.shader.isSupported){enabled=false;return;}
        sprig=new Material(source){enableInstancing=true};
        var data=Resources.Load<TextAsset>("LMMeadow");
        if(!data)throw new InvalidDataException("Missing grass records");
        using(var stream=new MemoryStream(data.bytes,false))
        using(var br=new BinaryReader(stream)){
            if(br.ReadUInt32()!=0x31315247u)throw new InvalidDataException("Grass revision");
            int count=br.ReadInt32(),total=br.ReadInt32();
            if(count<1||count>MaxForms||total<1||total>1200000)throw new InvalidDataException("Grass header");
            forms=new Form[count];
            for(int i=0;i<count;i++){
                int n=br.ReadInt32(),t=br.ReadInt32(),copies=br.ReadInt32();
                if(n<=0||n>=65536||t<1||t>250000||copies<0||copies>total-Total)throw new InvalidDataException("Grass dimensions");
                var plant=Plant(br,i,n,t);
                forms[i]=new Form{model=plant,triangles=(int)plant.GetIndexCount(0)/3};
                // Maximum transformed radius for this form. Only 15
                // values persist, with no added storage per instance.
                var local179=plant.bounds;
                var extent179=Vector3.Max(local179.max,-local179.min);
                float reachSquared179=0f;
                for(int j=0;j<copies;j++){
                    Matrix4x4 m=Matrix4x4.identity;
                    for(int r=0;r<3;r++)for(int c=0;c<4;c++)m[r,c]=br.ReadSingle();
                    Vector3 root=m.GetColumn(3);
                    reachSquared179=Mathf.Max(reachSquared179,Extents179(m,extent179).sqrMagnitude);
                    CheckBank(root,m);
                    int key=Id(Grid(root.x),Grid(root.z));
                    if(!tiles.TryGetValue(key,out Tile cell)){
                        cell=new Tile{box=new Bounds(root,Vector3.zero)};
                        tiles.Add(key,cell);
                    }
                    cell.box.Encapsulate(root);
                    cell.clumps.Add(new Sample{xf=m,type=i,weight=Fraction(Total++)});
                }
                forms[i].reach179=Mathf.Sqrt(reachSquared179)+.04f;
            }
            if(stream.Position!=stream.Length||Total!=total)throw new InvalidDataException("Grass byte count");
        }
        foreach(var cell in tiles.Values)cell.box.Expand(new Vector3(1.55f,.86f,1.55f));
        Resources.UnloadAsset(data);
        PlantBank();
    }
    void Draw(Form form)
    {
        // Limit draw calls and upload no more than 500 matrices per batch.
        Graphics.DrawMeshInstanced(form.model,0,sprig,form.copies,form.live,null,
            ShadowCastingMode.Off,true,14,owner.eye,LightProbeUsage.Off,null);
        Visible+=form.live;Batches++;TriangleCount+=form.live*form.triangles;form.live=0;
    }
    void LateUpdate()
    {
        Visible=Batches=TriangleCount=0;
        if(forms==null||!owner||!owner.eye||!sprig)return;
        Camera eye=owner.eye;
        int q=owner.Quality;
        float far=q==2?22f:q==1?13.25f:5.2f;
        Vector3 p=eye.transform.position;
        if(p.y>far+1.75f||p.y< -far-1.0f)return;
        GeometryUtility.CalculateFrustumPlanes(eye,planes);
        sprig.SetVector(Limits,new Vector4(far*.59f,far,1f/(far*.41f),q));
        float sqr=(far+.55f)*(far+.55f);
        int xmax=Grid(p.x+far+.5f),zmax=Grid(p.z+far+.5f),zmin=Grid(p.z-far-.5f);
        for(int x=Grid(p.x-far-.5f);x<=xmax;x++)
        for(int z=zmin;z<=zmax;z++){
            if(!tiles.TryGetValue(Id(x,z),out Tile cell))continue;
            if(cell.box.SqrDistance(p)>sqr||!GeometryUtility.TestPlanesAABB(planes,cell.box))continue;
            foreach(Sample root in cell.clumps){
                var m=root.xf;float dx=m.m03-p.x,dy=m.m13-p.y,dz=m.m23-p.z;
                float d=dx*dx+dy*dy+dz*dz;
                if(d>sqr)continue;
                if(q<2){
                    float keep=q==0?(root.type<5?.28f:.49f):(root.type<5?.69f:.84f);
                    if(root.weight>keep)continue;
                }
                // A visible five-metre cell can straddle either side of
                // the frustum. Exclude only a wholly exterior clump, including
                // its wind envelope. Keep the same distance and tier masks.
                var f=forms[root.type];
                float margin179=-f.reach179;
                var at179=new Vector3(m.m03,m.m13,m.m23);
                if(planes[0].GetDistanceToPoint(at179)<margin179 ||
                   planes[1].GetDistanceToPoint(at179)<margin179 ||
                   planes[2].GetDistanceToPoint(at179)<margin179 ||
                   planes[3].GetDistanceToPoint(at179)<margin179)continue;
                f.copies[f.live++]=m;
                if(f.live==Limit)Draw(f);
            }
        }
        foreach(var f in forms)if(f.live!=0)Draw(f);
        if(q<1||bankForms==null||Mathf.Abs(p.z-PoolZ)>Outer+far||Mathf.Abs(p.x)>Outer+far)return;
        float radius=far+2.05f;
        for(int j=0;j<bank.Count;j++){
            Sample patch=bank[j];
            var m=patch.xf;
            Vector3 root=m.GetColumn(3);
            if((root-p).sqrMagnitude>radius*radius)continue;
            var bounds=bankBounds179[j];
            if(!GeometryUtility.TestPlanesAABB(planes,bounds))continue;
            var f=bankForms[patch.type];f.copies[f.live++]=m;
        }
        foreach(var f in bankForms)if(f.live!=0)Draw(f);
    }
    void OnDestroy()
    {
        if(forms!=null)foreach(var f in forms)if(f!=null&&f.model)Destroy(f.model);
        if(bankForms!=null)foreach(var f in bankForms)if(f!=null&&f.model)Destroy(f.model);
        if(sprig)Destroy(sprig);
    }
}

