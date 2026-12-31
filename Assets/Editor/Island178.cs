using System;
using System.IO;
using System.Collections.Generic;

// Spatial partition at import. A joint, a ring of vein normals and every
// triangle touching the same point stay in one draw. Never split by centroid
// across a continuous surface. No new vertices and no geometry filtering.
static class Island178 {
    internal sealed class Part {
        internal string name;
        internal byte[] points, color, arc, indices;
        internal int ordinary;
        internal int vertices, faces;
        internal int mask;
    }
    static int Root(int[] parent,int v) {
        while (parent[v]!=v) {
            parent[v]=parent[parent[v]];
            v=parent[v];
        }
        return v;
    }
    // Exact calendar in LotusSeason.cginc, including foliage, stalks and
    // falling petals. A material without a calendar always stays present.
    static int Season(byte tag,byte id) {
        switch(tag) {
        case 185:
            if ((id>=16&&id<=23)||id==28||id==29) return 2;
            if (id==24||id==35||id==36) return 3;
            if ((id>=25&&id<=27)||id==34||id==37) return 6;
            return 7;
        case 192: return id>=168?15:7;
        case 183: case 187: case 193: case 196: case 198: return 7;
        case 188: case 34: case 195: case 197: return 1;
        case 189: return 4;
        case 200: return 6;
        default:return 15;
        }
    }
    internal static Part[] Split(string name,byte[] p,byte[] rgba,byte[] arcs,byte[] raw,int ordinary,bool falls){
        int nv=p.Length/12,nf=raw.Length/12;
        int[] parent=new int[nv];
        for(int j=0;j<nv;j++)parent[j]=j;
        int[] t=new int[nf*3];
        Buffer.BlockCopy(raw,0,t,0,raw.Length);
        for(int j=0;j<t.Length;j+=3){
            int a=Root(parent,t[j]),b=Root(parent,t[j+1]),c=Root(parent,t[j+2]);
            int first=Math.Min(a,Math.Min(b,c));
            parent[a]=parent[b]=parent[c]=first;
        }
        for(int j=0;j<nv;j++)parent[j]=Root(parent,j);
        var lookup=new Dictionary<long,int>();
        var blocks=new List<Part>();
        int[] index=new int[nv];
        var rawPos=new float[nv*3];
        Buffer.BlockCopy(p,0,rawPos,0,p.Length);
        // Small seasonal patches share a draw inside each bed. Substantial
        // meshes use more precise bounds in both the light and the eye frustum.
        float width=nf>1000000?6.5f:9f;
        for(int j=0;j<nv;j++){
            int start=parent[j];
            int mask=Season(rgba[4*j+3],rgba[4*j+2]);
            int b;
            if(start==j){
                int cellX=(int)Math.Floor(rawPos[start*3]/width);
                int cellZ=(int)Math.Floor(rawPos[start*3+2]/width);
                bool litter=rgba[4*j+3]==188||rgba[4*j+3]==189;
                long key=((long)cellX+65536L)*0x1000000L+((long)cellZ+65536L)*32L+mask+(litter?16:0);
                // Keep colour, visibility and shadows on the original layer.
                // A willow blade never runs the general wall and furniture path.
                int tag=rgba[4*j+3];
                int family=(tag==198 && rgba[4*j+2]>=244)?6:tag==187?1:tag==183?2:tag==185?3:(tag==197||tag==198||tag==200)?4:tag==199?5:0;
                key|=((long)family<<48);
                // All fountain faces must stay paired with the ordinary
                // opaque subset on one mesh. Only peel off the vegetation.
                if(falls&&family==0)key=0L;
                // Leave all non-tree surfaces of the two small D02 cells as-is.
                if(nf<=175000 && family!=6 && family!=5)key=0L;
                if(!lookup.TryGetValue(key,out b)){
                    b=blocks.Count;lookup.Add(key,b);
                    blocks.Add(new Part{mask=mask});
                }
            }else b=parent[start];
            parent[j]=b;
            var piece=blocks[b];
            // Include any mixed calendars conservatively. Never mask a face
            // unless the vertex programs suppress its entire connected island.
            piece.mask|=mask;
            index[j]=piece.vertices++;
        }
        for(int j=0;j<nf;j++){
            int part=parent[t[j*3]];
            if(part!=parent[t[j*3+1]]||part!=parent[t[j*3+2]])throw new InvalidDataException("Lost connectivity "+name);
            var piece=blocks[part];piece.faces++;
            if(j<ordinary)piece.ordinary++;
        }
        int partId=0;
        foreach(var piece in blocks){
            piece.name=name+"~"+(partId++).ToString("D3")+"~"+piece.mask;
            piece.points=new byte[piece.vertices*12];
            piece.color=new byte[piece.vertices*4];
            if(arcs!=null)piece.arc=new byte[piece.vertices*4];
            piece.indices=new byte[piece.faces*12];
        }
        // Stable remap of each original stream, same winding and face order.
        for(int j=0;j<nv;){
            int end=j+1,b=parent[j];
            while(end<nv && parent[end]==b)end++;
            var piece=blocks[b];
            Buffer.BlockCopy(p,12*j,piece.points,12*index[j],12*(end-j));
            Buffer.BlockCopy(rgba,4*j,piece.color,4*index[j],4*(end-j));
            if(arcs!=null)Buffer.BlockCopy(arcs,4*j,piece.arc,4*index[j],4*(end-j));
            j=end;
        }
        int[] at=new int[blocks.Count];
        for(int j=0;j<t.Length;){
            int b=parent[t[j]],first=j;
            do {
                t[j]=index[t[j]];t[j+1]=index[t[j+1]];t[j+2]=index[t[j+2]];
                j+=3;
            } while (j<t.Length&&parent[t[j]]==b);
            Buffer.BlockCopy(t,4*first,blocks[b].indices,at[b],4*(j-first));
            at[b]+=4*(j-first);
        }
        int vf=0,tf=0;
        for(int j=0;j<blocks.Count;j++){
            var piece=blocks[j];
            if(at[j]!=piece.indices.Length)throw new InvalidDataException("Index range "+name);
            vf+=piece.vertices;tf+=piece.faces;
        }
        if(vf!=nv||tf!=nf)throw new InvalidDataException("Vegetation topology "+name);
        if(falls){
            if(!lookup.TryGetValue(0L,out int main) || blocks[main].ordinary<=0 ||
               blocks[main].faces-blocks[main].ordinary!=nf-ordinary)
                throw new InvalidDataException("Fountain face partition "+name);
        }
        blocks.RemoveAll(b=>b.faces==0);
        return blocks.ToArray();
    }
}
