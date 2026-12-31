using System;
using System.Collections.Generic;
using UnityEngine;

// A tighter reject test only. The original renderer still submits the same
// three complete submeshes when ANY piece might contribute. In particular,
// this is independent of density, distance to the player and pixel size.
public static class Volume178 {
    // Built once on the imported species, before opening the player.
    // The extra small tree and pines are read from their original byte streams.
    public static Bounds[] Describe(Mesh mesh) {
        if(!mesh.isReadable||mesh.vertexCount<60000 || mesh.subMeshCount!=1)return null;
        const int width=5;
        int size=width*width*width;
        var low=new Vector3[size];
        var high=new Vector3[size];
        var mass=new int[size];
        var p=mesh.vertices;
        var t=mesh.GetIndices(0);
        Vector3 scale=mesh.bounds.size;
        if(scale.x<=0f||scale.y<=0f||scale.z<=0f)return null;
        scale=new Vector3(width/(3f*scale.x),width/(3f*scale.y),width/(3f*scale.z));
        Vector3 origin=mesh.bounds.min*3f;
        for(int i=0;i<t.Length;i+=3){
            Vector3 a=p[t[i]],b=p[t[i+1]],c=p[t[i+2]];
            Vector3 m=a+b+c-origin;
            int x=Mathf.Clamp((int)(m.x*scale.x),0,width-1);
            int y=Mathf.Clamp((int)(m.y*scale.y),0,width-1);
            int z=Mathf.Clamp((int)(m.z*scale.z),0,width-1);
            int j=(y*width+z)*width+x;
            // Accumulate all three corners, rather than a centre or a sample.
            Vector3 l=Vector3.Min(Vector3.Min(a,b),c),h=Vector3.Max(Vector3.Max(a,b),c);
            if(mass[j]++==0){low[j]=l;high[j]=h;}
            else {low[j]=Vector3.Min(low[j],l);high[j]=Vector3.Max(high[j],h);}
        }
        var cells=new List<Bounds>(size);
        var order=new int[size];
        for(int i=0;i<size;i++)order[i]=i;
        Array.Sort(order,(a,b)=>mass[b].CompareTo(mass[a]));
        foreach(int i in order){
            if(mass[i]==0)break;
            var bounds=new Bounds();
            bounds.SetMinMax(low[i],high[i]);
            cells.Add(bounds);
        }
        return cells.ToArray();
    }
    public static void Project(Bounds[] template,Bounds[] world,int index,Matrix4x4 m,bool west,Bounds whole,bool woody) {
        Vector3 x=new Vector3(Mathf.Abs(m.m00),Mathf.Abs(m.m01),Mathf.Abs(m.m02));
        Vector3 y=new Vector3(Mathf.Abs(m.m10),Mathf.Abs(m.m11),Mathf.Abs(m.m12));
        Vector3 z=new Vector3(Mathf.Abs(m.m20),Mathf.Abs(m.m21),Mathf.Abs(m.m22));
        // Reserve both wind extrema, shoulder growth and the tapered stalk width.
        float skin=.258f+.011f*(x.magnitude+y.magnitude+z.magnitude);
        bool onBank=Mathf.Abs(m.m03-27.559f)<.004f&&Mathf.Abs(m.m23+217.034f)<.004f;
        for(int j=0;j<template.Length;j++){
            Bounds l=template[j];
            Vector3 c=m.MultiplyPoint3x4(l.center);
            Vector3 a=l.extents;
            Vector3 e=new Vector3(Vector3.Dot(x,a),Vector3.Dot(y,a),Vector3.Dot(z,a));
            // Trunk fluting at the foot. Upper growth does not use this term.
            if(woody&&l.min.y<=Mathf.Lerp(whole.min.y,whole.max.y,.17f)){
                e.x+=.16f*(Mathf.Abs(c.x-m.m03)+e.x);
                e.z+=.16f*(Mathf.Abs(c.z-m.m23)+e.z);
            }
            if(west&&c.y+e.y>6.195f){
                float side=m.m23> -155f?-1f:1f;
                if(side*(c.z-m.m23)+e.z>1.39f){c.z+=side*1.38f;e.z+=1.38f;}
            }
            if(onBank){c.y-=.256f;e.y+=.256f;}
            e+=new Vector3(skin,.094f,.082f);
            world[index*template.Length+j]=new Bounds(c,e*2);
        }
    }
    // Only reject a crown when a separating plane exists for every cell.
    // Everything is pre-sized and this test makes no allocations per frame.
    public static bool MayDraw(Plane[] planes,Grove.Form f,int index){
        if(f.world178==null)return true;
        int n=f.hull178.Length;
        for(int j=index*n,end=j+n;j<end;j++)
            if(GeometryUtility.TestPlanesAABB(planes,f.world178[j]))return true;
        return false;
    }
}
