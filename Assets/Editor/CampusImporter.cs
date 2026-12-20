using System;
using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;
using UnityEngine.Rendering;

// Mesh assets share one compact source. File axes and front faces are already converted.
[ScriptedImporter(9,"lum")]
public class CampusImporter : ScriptedImporter {
    public override void OnImportAsset(AssetImportContext ctx) {
        using (var f = new BinaryReader(File.OpenRead(ctx.assetPath))) {
            int version=f.ReadInt32(); if(version!=11&&version!=12) throw new InvalidDataException("Unsupported campus file version");
            int count=f.ReadInt32();
            var meta=new TextAsset("鹿鸣路 11  /  "+count+"  mesh groups");
            ctx.AddObjectToAsset("Index",meta); ctx.SetMainObject(meta);
            for(int i=0;i<count;i++){
                int layer=f.ReadInt32(), nv=f.ReadInt32(), nf=f.ReadInt32(), copies=f.ReadInt32();
                bool foliage=layer==5||layer==6||layer==26, physics=layer==7;
                int components=version>=12&&(layer==5||layer==26)?4:2;
                string name=layer.ToString("D2")+"_"+i.ToString("D5");
                var m=new Mesh{name=name};
                var pos=new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3,0);
                var color=new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4,1);
                var uv=new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,components,2);
                if(physics)m.SetVertexBufferParams(nv,pos);
                else if(foliage)m.SetVertexBufferParams(nv,pos,color,uv);
                else m.SetVertexBufferParams(nv,pos,color);
                var fl=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
                m.SetVertexBufferData(f.ReadBytes(nv*12),0,0,nv*12,0,fl);
                bool curved = false;
                if(!physics){
                    var rgba=f.ReadBytes(nv*4);
                    m.SetVertexBufferData(rgba,0,0,nv*4,1,fl);
                    if(layer==21 || layer==23) for(int j=3;j<rgba.Length;j+=4){
                        if(rgba[j]==243 || rgba[j]==244 || rgba[j]==248){curved=true;break;}
                    }
                    // Lake plants and cherry blossom meshes have shared vertices. Keep
                    // their smooth surface normals across the individual faces.
                    if(layer==1) for(int j=3;j<rgba.Length;j+=4) {
                        if(rgba[j]==185 || rgba[j]==197 || rgba[j]==198 || rgba[j]==199 || rgba[j]==200){curved=true;break;}
                    }
                }
                if(foliage)m.SetVertexBufferData(f.ReadBytes(nv*components*4),0,0,nv*components*4,2,fl);
                byte[] raw=f.ReadBytes(nf*12);
                if(nv<65535){
                    var idx=new ushort[nf*3];
                    for(int k=0;k<idx.Length;k++)idx[k]=BitConverter.ToUInt16(raw,k*4);
                    m.SetIndexBufferParams(idx.Length,IndexFormat.UInt16);m.SetIndexBufferData(idx,0,0,idx.Length,fl);
                }else {
                    m.SetIndexBufferParams(nf*3,IndexFormat.UInt32);m.SetIndexBufferData(raw,0,0,raw.Length,fl);
                }
                m.subMeshCount=1;m.SetSubMesh(0,new SubMeshDescriptor(0,nf*3){vertexCount=nv});
                if(curved)m.RecalculateNormals();
                m.RecalculateBounds();
                ctx.AddObjectToAsset(name,m);
                if(copies>0){
                    var transforms=new TextAsset(Convert.ToBase64String(f.ReadBytes(48*copies))){name="T"+name};
                    ctx.AddObjectToAsset("T"+name,transforms);
                }
            }
            if(f.BaseStream.Position!=f.BaseStream.Length) throw new InvalidDataException("Trailing geometry");
        }
    }
}
