using System;
using UnityEngine;
using UnityEngine.Rendering;

// Reorder only complete, disconnected shoots. Split on their longest
// occupied axis. 16-bit indices are resolved relative to each page. No
// element of a fan or a stem may be shared by two pages.
internal sealed class Crown179
{
    internal readonly int firstBlade;
    internal readonly Bounds[] local;
    internal Bounds[] world;
    const MeshUpdateFlags Flags=MeshUpdateFlags.DontRecalculateBounds |
                                MeshUpdateFlags.DontValidateIndices;
    Crown179(Bounds[] bounds, int split){
        local=bounds; firstBlade=split;
    }

    // Equal populations keep the index range bounded even on an asymmetric
    // tree. Sorting needs only the instance-independent authoring positions.
    static void Divide(Stem178.Packed[] vertex,int[] order,float[] key,int lo,int count,
                       int parts){
        if(parts==1)return;
        int end=lo+count;
        var a=vertex[order[lo]].p;
        var b=a;
        for(int i=lo+1;i<end;i++){
            var p=vertex[order[i]].p;
            a=Vector3.Min(a,p);
            b=Vector3.Max(b,p);
        }
        var extent=b-a;
        int axis=extent.y>extent.x?1:0;
        if(extent.z>extent[axis])axis=2;
        for(int i=lo;i<end;i++)key[i]=vertex[order[i]].p[axis];
        Array.Sort(key,order,lo,count);
        int left=parts/2;
        int take=count*left/parts;
        Divide(vertex,order,key,lo,take,left);
        Divide(vertex,order,key,lo+take,count-take,parts-left);
    }
    internal static Crown179 Bind(Mesh mesh,Stem178.Packed[] src,int[] triangles,
                 int trunk,int start,int run,int blades,Bounds total){
        // Non-standard trees retain their entire original mesh.
        int wood=src.Length-run-9*blades;
        if(start<0||run%4!=0||blades<1000||wood<3||wood>65534||
           start+run>src.Length||trunk+6*(run/4)+21*blades!=triangles.Length)return null;
        int leaf=src.Length;
        for(int i=trunk;i<trunk+21*blades;i++)leaf=Math.Min(leaf,triangles[i]);
        if(leaf<0||leaf+9*blades>src.Length||
           (leaf<start+run&&leaf+9*blades>start))return null;
        int shaftN=run/4;
        int shaftParts=shaftN>30000?8:2;
        int leafParts=blades>12000?8:2;
        if(((shaftN+shaftParts-1)/shaftParts)*4>=65535 ||
           ((blades+leafParts-1)/leafParts)*9>=65535)return null;
        var map=new int[src.Length];
        var dst=new Stem178.Packed[src.Length];
        // The older catalogue has an extra knot and bark collar outside
        // both packet ranges. Rebuild a dense remap, preserving all of it.
        int end=0;
        for(int i=0;i<src.Length;i++){
            if((uint)(i-start)<(uint)run||(uint)(i-leaf)<(uint)(9*blades))continue;
            map[i]=end+1;
            dst[end++]=src[i];
        }
        if(end!=wood)return null;
        var ix=new ushort[triangles.Length];
        for(int i=0;i<trunk;i++){
            int mapped=map[triangles[i]];
            if(mapped==0)return null;
            ix[i]=(ushort)(mapped-1);
        }
        var local=new Bounds[1+shaftParts+leafParts];
        var pages=new SubMeshDescriptor[local.Length];
        local[0]=total;
        pages[0]=new SubMeshDescriptor(0,trunk){firstVertex=0,vertexCount=wood,bounds=total};
        int nextIndex=trunk,vertex=wood,page=1;
        int n=Math.Max(shaftN,blades);
        var keys=new float[n];
        var order=new int[n];
        for(int set=0;set<2;set++){
            int width=set==0?4:9;
            int count=set==0?shaftN:blades;
            int first=set==0?start:leaf;
            int triangleStart=set==0?trunk+21*blades:trunk;
            int packet=set==0?6:21;
            int parts=set==0?shaftParts:leafParts;
            // No assumptions about the importer ordering the leaf triangles;
            // collect an inverse for the actual start of each packet.
            for(int j=0;j<count;j++){
                int tri=triangleStart+j*packet;
                int item=triangles[tri]-first;
                if((uint)item>=(uint)(count*width))return null;
                int at=first+item/width*width;
                if(map[at]!=0)return null;
                for(int k=0;k<packet;k++)if((uint)(triangles[tri+k]-at)>=(uint)width)return null;
                map[at]=tri;
                order[j]=at;
            }
            Divide(src,order,keys,0,count,parts);
            for(int sector=0;sector<parts;sector++){
                int lo=count*sector/parts,hi=count*(sector+1)/parts;
                int baseVertex=vertex,offset=nextIndex;
                var a=src[order[lo]].p;
                var b=a;
                for(int u=lo;u<hi;u++){
                    int at=order[u];
                    for(int k=0;k<packet;k++)
                        ix[nextIndex++]=(ushort)(triangles[map[at]+k]-at+vertex-baseVertex);
                    for(int k=0;k<width;k++){
                        var item=src[at+k];
                        a=Vector3.Min(a,item.p); b=Vector3.Max(b,item.p);
                        dst[vertex++]=item;
                    }
                }
                local[page].SetMinMax(a,b);
                pages[page]=new SubMeshDescriptor(offset,nextIndex-offset){
                    baseVertex=baseVertex,firstVertex=baseVertex,vertexCount=vertex-baseVertex,
                    bounds=local[page]};
                page++;
            }
        }
        if(page!=pages.Length||vertex!=src.Length||nextIndex!=triangles.Length)
            throw new InvalidOperationException("Crown page layout");
        mesh.SetVertexBufferData(dst,0,0,dst.Length,0,Flags);
        mesh.SetIndexBufferParams(ix.Length,IndexFormat.UInt16);
        mesh.SetIndexBufferData(ix,0,0,ix.Length,Flags);
        mesh.subMeshCount=pages.Length;
        for(int i=0;i<pages.Length;i++)mesh.SetSubMesh(i,pages[i],Flags);
        mesh.bounds=total;
        return new Crown179(local,shaftParts+1);
    }
}
