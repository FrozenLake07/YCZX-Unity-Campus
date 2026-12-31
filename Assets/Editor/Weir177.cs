using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Existing triangles only. Use the waterfall's uniform colour bytes to carry
// a sheet-edge fade or a droplet-local position. The disk format, submesh
// indices and vertex count stay unchanged. Other materials keep every byte.
internal static class Weir177
{
    const byte FallTag = 30;
    public static bool Encoded(Color32 c) => c.a == FallTag && c.r < 192;
    public static void Bake(byte[] xyz, byte[] rgba, byte[] sorted, int firstFace)
    {
        // The source is split at UV/normal seams. Merge coincident locations
        // for this calculation only, never weld the actual mesh.
        var source = new Dictionary<int,int>();
        var nodes = new Dictionary<(Vector3,int),int>();
        var points = new List<Vector3>();
        var roots = new List<int>();
        var kind = new List<int>();
        var edges = new Dictionary<ulong,int>();
        int Node(int offset)
        {
            int id=BitConverter.ToInt32(sorted,offset);
            if (source.TryGetValue(id,out int known)) return known;
            int a=id*4, j=id*12;
            if (rgba[a+3]!=FallTag)throw new InvalidDataException("Unexpected layer 1 water tag");
            int role=rgba[a]==139 ? 0 : rgba[a]==179 ? 1 : rgba[a]==217 ? 2 : -1;
            if(role<0) throw new InvalidDataException("Unknown cascade pigment");
            var v=new Vector3(BitConverter.ToSingle(xyz,j), BitConverter.ToSingle(xyz,j+4), BitConverter.ToSingle(xyz,j+8));
            if(!nodes.TryGetValue((v,role),out int n))
            {
                n=roots.Count;
                nodes.Add((v,role),n);roots.Add(n);points.Add(v);kind.Add(role);
            }
            source.Add(id,n);
            return n;
        }
        int Root(int i)
        {
            while(i!=roots[i]){roots[i]=roots[roots[i]];i=roots[i];}
            return i;
        }
        void Pair(int a,int b)
        {
            if (kind[a]!=kind[b])throw new InvalidDataException("Mixed weir primitive");
            int u=Root(a),v=Root(b);
            if (u!=v) roots[Math.Max(u,v)]=Math.Min(u,v);
            ulong key=((ulong)(uint)Math.Min(a,b)<<32)|(uint)Math.Max(a,b);
            edges.TryGetValue(key,out int count);
            edges[key]=count+1;
        }
        for(int o=firstFace*12; o<sorted.Length; o+=12)
        {
            int a=Node(o),b=Node(o+4),c=Node(o+8);
            Pair(a,b); Pair(b,c); Pair(c,a);
        }
        var boundary=new bool[roots.Count];
        foreach(var edge in edges)if(edge.Value==1){
            boundary[(int)(edge.Key>>32)]=true;
            boundary[(int)(edge.Key&0xffffffffUL)]=true;
        }
        var bounds=new Bounds[roots.Count];
        int[] groups=new int[3];
        for(int i=0;i<roots.Count;i++)
        {
            int root=Root(i);
            if(root==i){bounds[i]=new Bounds(points[i],Vector3.zero);groups[kind[i]]++;}
            else bounds[root].Encapsulate(points[i]);
        }
        static float Local(float value,float size) => Mathf.Clamp01(.5f+value/Mathf.Max(size,.00001f));
        foreach(var pair in source)
        {
            int i=pair.Value,j=pair.Key*4;
            var span=bounds[Root(i)];
            var shift=points[i]-span.center;
            float z=kind[i]==2 ? Local(shift.z,span.size.z) : boundary[i]?0f:1f;
            rgba[j]=(byte)(kind[i]*64+Mathf.RoundToInt(63*z));
            rgba[j+1]=(byte)Mathf.RoundToInt(255*Local(shift.x,span.size.x));
            rgba[j+2]=(byte)Mathf.RoundToInt(255*Local(shift.y,span.size.y));
        }
        Debug.Log("WEIR fragments="+groups[0]+"/"+groups[1]+"/"+groups[2]+" existing vertices="+source.Count);
    }
}
