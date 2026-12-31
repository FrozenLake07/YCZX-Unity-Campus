using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;
using UnityEditor.AssetImporters;

// A chart belongs to one exact local vertex/color/triangle sequence. All 40
// placements reuse these eight meshes. A user remodeling one room in Blender
// keeps the regular campus surface until its lighting is regenerated.
internal sealed class RoomCharts1710 {
    const string Tables="Assets/Editor/LM1710Rooms.bytes";
    sealed class Patch {
        public int source,triangles;
        public string key;
        public int[] remap,indices;
        public Vector3[] normal;
        public Vector4[] atlas;
        public Color32[] paint;
        public void Read(BinaryReader br){
            source=br.ReadInt32();triangles=br.ReadInt32();
            int n=br.ReadInt32();
            if(source<=0||triangles<=0||source>65535||triangles>100000||n<=0||n>=65536)throw new InvalidDataException(Tables);
            key=BitConverter.ToString(br.ReadBytes(32));
            remap=new int[n];indices=new int[3*triangles];
            normal=new Vector3[n];atlas=new Vector4[n];paint=new Color32[n];
            for(int i=0;i<n;i++){
                remap[i]=br.ReadInt32();
                normal[i]=new Vector3(br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
                atlas[i]=new Vector4(br.ReadSingle(),br.ReadSingle(),br.ReadSingle(),br.ReadSingle());
                paint[i]=new Color32(br.ReadByte(),br.ReadByte(),br.ReadByte(),br.ReadByte());
                if((uint)remap[i]>=source||Mathf.Abs(normal[i].sqrMagnitude-1f)>.004f ||
                    !(atlas[i].x>=0&&atlas[i].x<=1&&atlas[i].y>=0&&atlas[i].y<=1))
                    throw new InvalidDataException("Bad washroom vertex");
            }
            for(int t=0;t<indices.Length;t++){
                indices[t]=br.ReadUInt16();
                if(indices[t]>=n)throw new InvalidDataException("Bad chart corner");
            }
        }
    }
    readonly List<Patch> patches=new List<Patch>();
    int matched;
    public RoomCharts1710(AssetImportContext ctx){
        ctx.DependsOnSourceAsset(Tables);
        if(!File.Exists(Tables))return;
        using(var br=new BinaryReader(File.OpenRead(Tables))){
            if(System.Text.Encoding.ASCII.GetString(br.ReadBytes(8))!="LM17WR02"||br.ReadInt32()!=8)
                throw new InvalidDataException("Incorrect irradiance table");
            for(int j=0;j<8;j++){
                Patch p=new Patch();p.Read(br);patches.Add(p);
            }
            if(br.BaseStream.Position!=br.BaseStream.Length)throw new InvalidDataException("Trailing data in "+Tables);
        }
    }
    public bool Import(AssetImportContext ctx,string name,int layer,int nv,int nf,int copies,byte[] xyz,byte[] rgba,byte[] triangles){
        if((layer!=23&&layer!=24)||(copies!=5&&copies!=15))return false;
        foreach(Patch r in patches){
            if(r.source!=nv||r.triangles!=nf)continue;
            string key;
            using(var hash=SHA256.Create()){
                hash.TransformBlock(xyz,0,xyz.Length,xyz,0);
                hash.TransformBlock(rgba,0,rgba.Length,rgba,0);
                hash.TransformFinalBlock(triangles,0,triangles.Length);
                key=BitConverter.ToString(hash.Hash);
            }
            if(r.key!=key)continue;
            Vector3[] v=new Vector3[r.remap.Length];
            for(int i=0;i<v.Length;i++){
                int off=r.remap[i]*12;
                v[i]=new Vector3(BitConverter.ToSingle(xyz,off),BitConverter.ToSingle(xyz,off+4),BitConverter.ToSingle(xyz,off+8));
            }
            for(int i=0;i<r.indices.Length;i++)
                if(BitConverter.ToInt32(triangles,4*i)!=r.remap[r.indices[i]])throw new InvalidDataException(name+" corner order changed");
            Mesh mesh=new Mesh{name=name,vertices=v,normals=r.normal,colors32=r.paint};
            mesh.SetUVs(2,new List<Vector4>(r.atlas));
            mesh.triangles=r.indices;mesh.RecalculateBounds();
            ctx.AddObjectToAsset(name,mesh);
            matched++;
            return true;
        }
        return false;
    }
    public void Report(){
        if(matched==8)Debug.Log("LM1710 radiance 8 distinct local meshes; all triangles preserved");
        else Debug.LogWarning("LM1710 fresh charts "+matched+"/8. Edited meshes use the campus surface.");
    }
}
