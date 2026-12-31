using System;
using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

// Mesh assets share one compact source. File axes and front faces are already converted.
[ScriptedImporter(23,"lum")]
public class CampusImporter : ScriptedImporter {
    static bool Drift(byte tag) => tag==188 || tag==189;
    // The gate jets and five pavilion falls share otherwise opaque groups. Keep the lake,
    // pool floor and brass nozzle in their own, existing passes. The tuple
    // includes the finish tag so other objects of similar colour are unaffected.
    public static bool Fountain(Color32 c) =>
        (c.a==0 && ((c.r==184 && c.g==213 && c.b==219) ||
                    (c.r==230 && c.g==242 && c.b==248))) ||
        (c.a==8 && c.r==104 && c.g==120 && c.b==114) ||
        (c.a==30 && ((c.r==139 && c.g==157 && c.b==147) ||
                     (c.r==179 && c.g==202 && c.b==199) ||
                     (c.r==217 && c.g==226 && c.b==217)));
    static bool IsWater(byte[] rgba,int alpha) =>
        Fountain(new Color32(rgba[alpha-3],rgba[alpha-2],rgba[alpha-1],rgba[alpha]));
    // Stable index partition. Each face is emitted exactly once. Existing
    // vertex buffers, smooth normals, transform keys and colliders stay shared.
    static int Partition(ref byte[] indices,byte[] rgba,int faces,bool water){
        if(rgba==null)return faces;
        bool Separate(int j) => water ? IsWater(rgba,j) : Drift(rgba[j]);
        int main=0;
        for(int i=0;i<indices.Length;i+=12){
            int a=BitConverter.ToInt32(indices,i)*4+3;
            int b=BitConverter.ToInt32(indices,i+4)*4+3;
            int c=BitConverter.ToInt32(indices,i+8)*4+3;
            bool cut=Separate(a);
            if(cut!=Separate(b)||cut!=Separate(c))
                throw new InvalidDataException("Surface tag crosses a face");
            if(!cut)main++;
        }
        if(main==0 || main==faces)return main;
        var sorted=new byte[indices.Length];
        int wall=0,leaf=main*12;
        for(int start=0;start<indices.Length;){
            bool cut=Separate(BitConverter.ToInt32(indices,start)*4+3);
            int until=start+12;
            while(until<indices.Length && cut==Separate(BitConverter.ToInt32(indices,until)*4+3))until+=12;
            int length=until-start;
            Buffer.BlockCopy(indices,start,sorted,cut?leaf:wall,length);
            if(cut)leaf+=length;else wall+=length;
            start=until;
        }
        if(wall!=main*12 || leaf!=sorted.Length)throw new InvalidDataException("Surface index count");
        indices=sorted;
        return main;
    }
    // Retain all original vertices, indices and atlas slots. On beds with measured
    // leaves only, cache the common rest frame of each attached group. A second
    // stream avoids reinterpreting any unrelated colour or tangent semantics.
    static Vector4[] LeafCoordinates1710(string name,int n,byte[] points,byte[] rgba,byte[] cards){
        if(!name.StartsWith("06_",StringComparison.Ordinal))return null;
        Vector4[] frames=null;
        Vector3 Point(int i) => new Vector3(BitConverter.ToSingle(points,12*i),BitConverter.ToSingle(points,12*i+4),BitConverter.ToSingle(points,12*i+8));
        for(int k=0;k<n;k++){
            int plant=rgba[4*k+3],slot=rgba[4*k+2];
            if((plant!=6&&plant!=7)||slot<17||slot>20)continue;
            if(k+12>n)throw new InvalidDataException("Incomplete bed "+name);
            int top=slot==17?43:slot==20?45:44;
            for(int v=0;v<12;v++)if(rgba[(k+v)*4+2]!=(v<8?slot:top)||rgba[(k+v)*4+3]!=plant)
                throw new InvalidDataException("Misaligned bed "+name);
            // +X of the original Blender clump lies along its primary baseline.
            Vector3 left=Point(k),right=Point(k+1),up=Point(k+2);
            Vector3 axis=(right-left).normalized,side=new Vector3(-axis.z,0,axis.x);
            float sx=(right-left).magnitude*(.913f/.994f);
            float sy=(Point(k+5)-Point(k+4)).magnitude*(.913f/(.994f*.958f));
            float sz=(up.y-left.y)*(.913f/.996f);
            Vector3 centre=(left+up)*.5f-side*((.132f+.039f*axis.x)*.19f*sz);
            if(Mathf.Min(sx,sy,sz)<.01f||(centre+Vector3.up*(sz*.117f)-(Point(k+8)+Point(k+10))*.5f).sqrMagnitude>.000001f)
                throw new InvalidDataException("Bed anchor differs "+name);
            if(frames==null)frames=new Vector4[2*n];
            for(int v=0;v<12;v++){
                int t=(k+v)*2;
                frames[t]=new Vector4(centre.x,centre.y,centre.z,sx);
                frames[t+1]=new Vector4(axis.x,axis.z,sy,sz);
                // The original top projection shares slot 44. Its exact source
                // index is encoded in an unused component of the new attribute.
                if(v>=8)frames[t].w=-sx;
                if(slot==19)frames[t+1].w=-sz;
            }
            k+=11;
        }
        return frames;
    }

    static void WriteMesh(AssetImportContext ctx,string name,int nv,int nf,bool physics,bool foliage,int components,
        byte[] points,byte[] rgba,byte[] cards,byte[] arcs,byte[] raw,int ordinary,bool curved){
        var frame1710=LeafCoordinates1710(name,nv,points,rgba,cards);
        var m=new Mesh{name=name};
        var pos=new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3,0);
        var color=new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4,1);
        var uv=new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,components,2);
        var arc=new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.SNorm8,4,2);
        var fl=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
        if(physics)m.SetVertexBufferParams(nv,pos);
        else if(frame1710!=null)m.SetVertexBufferParams(nv,pos,color,uv,
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4,3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2,VertexAttributeFormat.Float32,4,3));
        else if(foliage)m.SetVertexBufferParams(nv,pos,color,uv);
        else if(arcs!=null)m.SetVertexBufferParams(nv,pos,color,arc);
        else m.SetVertexBufferParams(nv,pos,color);
        m.SetVertexBufferData(points,0,0,nv*12,0,fl);
        if(foliage)m.SetVertexBufferData(cards,0,0,nv*components*4,2,fl);
        if(arcs!=null){

            m.SetVertexBufferData(arcs,0,0,arcs.Length,2,fl);
        }
        if(frame1710!=null)m.SetVertexBufferData(frame1710,0,0,frame1710.Length,3,fl);
        if(!physics)m.SetVertexBufferData(rgba,0,0,nv*4,1,fl);
        if(nv<65535){
            var idx=new ushort[nf*3];
            for(int k=0;k<idx.Length;k++)idx[k]=BitConverter.ToUInt16(raw,k*4);
            m.SetIndexBufferParams(idx.Length,IndexFormat.UInt16);m.SetIndexBufferData(idx,0,0,idx.Length,fl);
        }else {
            m.SetIndexBufferParams(nf*3,IndexFormat.UInt32);m.SetIndexBufferData(raw,0,0,raw.Length,fl);
        }
        if(ordinary>0 && ordinary<nf){
            m.subMeshCount=2;
            m.SetSubMesh(0,new SubMeshDescriptor(0,ordinary*3){vertexCount=nv});
            m.SetSubMesh(1,new SubMeshDescriptor(ordinary*3,(nf-ordinary)*3){vertexCount=nv});
        }else{
            m.subMeshCount=1;
            m.SetSubMesh(0,new SubMeshDescriptor(0,nf*3){vertexCount=nv});
        }
        if(curved)m.RecalculateNormals();
        m.RecalculateBounds();
        if(frame1710!=null){Bounds spatial=m.bounds;spatial.Expand(.36f);m.bounds=spatial;}
        if(name.StartsWith("27_",StringComparison.Ordinal))Column178.Prepare(m);
        ctx.AddObjectToAsset(name,m);
    }
    public override void OnImportAsset(AssetImportContext ctx) {
        using (var f = new BinaryReader(File.OpenRead(ctx.assetPath))) {
            int version=f.ReadInt32(); if(version!=11&&version!=12) throw new InvalidDataException("Unsupported campus file version");
            var charts1710=new RoomCharts1710(ctx);
            int count=f.ReadInt32();
            var meta=new TextAsset("鹿鸣路 11  /  "+count+"  mesh groups");
            ctx.AddObjectToAsset("Index",meta); ctx.SetMainObject(meta);
            int arcGroups=0,arcVertices=0,arcBytes=0;
            for(int i=0;i<count;i++){
                int layer=f.ReadInt32(), nv=f.ReadInt32(), nf=f.ReadInt32(), copies=f.ReadInt32();
                bool foliage=layer==5||layer==6||layer==26, physics=layer==7;
                int components=version>=12&&(layer==5||layer==26)?4:2;
                string name=layer.ToString("D2")+"_"+i.ToString("D5");
                byte[] points=f.ReadBytes(nv*12), rgba=null;
                bool curved = false;
                bool fountain=false, chart179=false;
                byte[] partition=null;
                if(!physics){
                    rgba=f.ReadBytes(nv*4);
                    if(layer<=2)for(int j=3;j<rgba.Length;j+=4){
                        if(Drift(rgba[j])){partition=rgba;break;}
                    }
                    if(layer==1 || layer==2)for(int j=3;j<rgba.Length;j+=4){
                        if(!IsWater(rgba,j))continue;
                        if(partition!=null)throw new InvalidDataException("Mixed leaf litter and fountain "+name);
                        fountain=true;partition=rgba;break;
                    }
                    if(layer==21 || layer==23) for(int j=3;j<rgba.Length;j+=4){
                        if(rgba[j]==243 || rgba[j]==244 || rgba[j]==248){curved=true;break;}
                    }
                    // Lake plants and cherry blossom meshes have shared vertices. Keep
                    // their smooth surface normals across the individual faces.
                    if(layer==1) for(int j=3;j<rgba.Length;j+=4) {
                        if(rgba[j]==185 || rgba[j]==197 || rgba[j]==198 || rgba[j]==199 || rgba[j]==200){curved=true;break;}
                    }
                }
                byte[] cards=foliage?f.ReadBytes(nv*components*4):null;
                byte[] raw=f.ReadBytes(nf*12);
                if(charts1710.Import(ctx,name,layer,nv,nf,copies,points,rgba,raw)){
                    var placed=new TextAsset(Convert.ToBase64String(f.ReadBytes(48*copies))){name="T"+name};
                    ctx.AddObjectToAsset("T"+name,placed);
                    continue;
                }
                int changed=0;
                var arcs=physics||foliage?null:ArcNormals177.Build(layer,points,rgba,raw,out changed);
                if(arcs!=null){arcGroups++;arcVertices+=changed;arcBytes+=arcs.Length;}
                if(layer==1&&arcs==null)arcs=Pollen178.Make(points,rgba,raw);
                int ordinary=Partition(ref raw,partition,nf,fountain);
                if(fountain&&layer==1)Weir177.Bake(points,rgba,raw,ordinary);
                // D02 is grouped with two small architectural cells. The
                // large flower-bed threshold does not apply to its seasonal cards.
                if(layer==1 && nf<=175000 && copies==0 && curved){
                    for(int j=3;j<rgba.Length;j+=4)if(rgba[j]==198&&rgba[j-1]>=244){chart179=true;break;}
                }
                if(layer==1&&(nf>175000||chart179)&&copies==0){
                    var pieces=Island178.Split(name,points,rgba,arcs,raw,ordinary,fountain);
                    foreach(var q in pieces){
                        bool narrow=q.color[3]==187||q.color[3]==183;
                        byte[] shape=narrow?Pollen178.Make(q.points,q.color,q.indices,true):null;
                        if(shape!=null)q.arc=shape;
                        WriteMesh(ctx,q.name,q.vertices,q.faces,false,false,components,q.points,q.color,null,q.arc,q.indices,q.ordinary,curved&&shape==null);
                    }
                    Debug.Log("LM178 intact "+name+" parts="+pieces.Length+" vertices="+nv+" faces="+nf);
                }else {
                    WriteMesh(ctx,name,nv,nf,physics,foliage,components,points,rgba,cards,arcs,raw,ordinary,curved);
                }
                if(copies>0){
                    var transforms=new TextAsset(Convert.ToBase64String(f.ReadBytes(48*copies))){name="T"+name};
                    ctx.AddObjectToAsset("T"+name,transforms);
                }
            }
            charts1710.Report();
            Debug.Log("LM177 arc groups "+arcGroups+" vertices "+arcVertices+" bytes "+arcBytes);
            if(f.BaseStream.Position!=f.BaseStream.Length) throw new InvalidDataException("Trailing geometry");
        }
    }
}
