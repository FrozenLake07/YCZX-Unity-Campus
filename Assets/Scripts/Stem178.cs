using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Recover the two circular sections of each slender petiole instead of
// treating its three compass points as three long planes. The lighting
// program reconstructs the visible arc both in shadows and in colour.
// The original mesh remains the editable source and the fallback.
internal static class Stem178
{
    // 48 bytes, same full-precision attributes and colours as the source.
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    internal struct Packed {
        public Vector3 p;
        public Color32 rgb;
        public Vector4 uv,profile;
    }
    internal static bool Fit(Mesh model, List<int> old, List<Vector4> profiles,List<Color32> colors,
                            int anchor,int blades,out Crown179 pages) {
        pages=null;
        int start=anchor-2*blades, end=start+14*blades;
        if(blades==0||start<=0||end>model.vertexCount)return false;
        int n=0,other=old.Count-3*(end-start);
        var source=model.vertices;
        var uv=new List<Vector4>(source.Length);
        model.GetUVs(0,uv);
        if(uv.Count!=source.Length||other<0)return false;
        // Keep all other triangles byte-for-byte including incompletely
        // charted wood and leaf bases. Check topology before writing.
        var index=new int[other+(end-start)];
        int leaves=21*blades;
        int trunk=other-leaves;
        if(trunk<=0)return false;
        int count=0,leafCount=trunk;
        for(int k=0;k<old.Count;k+=3){
            int i=old[k];
            if(i>=start&&i<end){
                int baseIndex=(i-start)/6;
                if((uint)(old[k+1]-start-6*baseIndex)>5u||(uint)(old[k+2]-start-6*baseIndex)>5u)return false;
                n++;continue;
            }
            if(profiles[i].z>0f&&profiles[i].w>=0f){
                if(leafCount>=other)return false;
                index[leafCount++]=i;
                index[leafCount++]=old[k+1];
                index[leafCount++]=old[k+2];
                continue;
            }
            if(count>=trunk)return false;
            index[count++]=i;
            index[count++]=old[k+1];
            index[count++]=old[k+2];
        }
        if(count!=trunk||leafCount!=other||n!=end-start)return false;
        count=other;
        for(int i=start;i<end;i+=6) {
            Vector3 a=(source[i]+source[i+1]+source[i+2])*(1f/3f);
            Vector3 b=(source[i+3]+source[i+4]+source[i+5])*(1f/3f);
            Vector3 direction=b-a;
            float la=direction.magnitude;
            float ra=(source[i]-a).magnitude;
            float rb=(source[i+3]-b).magnitude;
            if(la<.0001f||ra<=0||rb<=0||ra>.006f||rb>.006f)return false;
            float seed=profiles[i].w< -1.5f?profiles[i].z:0;
            float species=profiles[i].w< -2.5f?1:0;
            direction/=la;
            for(int j=0;j<4;j++){
                int k=i+j;
                bool tip=j>1;
                int u=tip?i+3:i;
                source[k]=tip?b:a;
                uv[k]=new Vector4(direction.x,direction.y,direction.z,uv[u].w);
                // Preserve the measured endpoints and match projected mean
                // breadth of the triangular guide (3 sqrt(3) / 2 pi).
                float breadth=(tip?rb:ra)*.858f;
                profiles[k]=new Vector4((j&1)==0? -breadth:breadth,tip?la:0f,seed,species);
            }
            index[count++]=i;index[count++]=i+1;index[count++]=i+2;
            index[count++]=i+2;index[count++]=i+1;index[count++]=i+3;
        }
        if(count!=index.Length)throw new InvalidOperationException("Invalid stalk interval");
        Bounds box=model.bounds;
        const MeshUpdateFlags flags=MeshUpdateFlags.DontRecalculateBounds|MeshUpdateFlags.DontValidateIndices;
        int run=end-start;
        int removed=run/3;
        int length=source.Length;
        if(model.vertexAttributeCount==3 && model.HasVertexAttribute(VertexAttribute.Color)
           &&colors.Count==length &&profiles.Count==length && (run%6)==0
#if CAMPUS_QA
           && !Walk.HasArg("-rawGuide178")
#endif
        ){
            // Each six-control prism now needs four controls. Remap every
            // index, including all foliage beyond the range of the shoots.
            for(int j=0;j<index.Length;j++){
                int t=index[j];
                if(t<start)continue;
                if(t>=end){index[j]=t-removed;continue;}
                int delta=t-start;
                if(delta%6>=4||j<other)throw new System.IO.InvalidDataException("Stem remap crossed a bark or blade");
                index[j]=t-(delta/6)*2;
            }
            length-=removed;
            run-=removed;
            var buffer=new Packed[length];
            for(int j=0;j<length;j++){
                int t=j<start?j:(j>=start+run?j+removed:j+2*((j-start)/4));
                buffer[j]=new Packed{p=source[t],rgb=colors[t],uv=uv[t],profile=profiles[t]};
            }
            model.SetVertexBufferParams(length,
                new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),
                new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.UNorm8,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float32,4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float32,4));
#if CAMPUS_QA
            if(!Walk.HasArg("-plain179"))
#endif
            {
                pages=Crown179.Bind(model,buffer,index,trunk,start,run,blades,box);
                if(pages!=null)return true;
            }
            model.SetVertexBufferData(buffer,0,0,length,0,flags);
        }else{
            model.vertices=source;
            model.SetUVs(0,uv);
            model.SetUVs(1,profiles);
        }
        model.SetIndexBufferParams(index.Length,IndexFormat.UInt32);
        model.SetIndexBufferData(index,0,0,index.Length,flags);
        model.subMeshCount=3;
        model.SetSubMesh(0,new SubMeshDescriptor(0,trunk){firstVertex=0,vertexCount=length,bounds=box},flags);
        model.SetSubMesh(1,new SubMeshDescriptor(other,end-start){firstVertex=start,vertexCount=run,bounds=box},flags);
        model.SetSubMesh(2,new SubMeshDescriptor(trunk,leaves){firstVertex=0,vertexCount=length,bounds=box},flags);
        model.bounds=box;
        return true;
    }
}
