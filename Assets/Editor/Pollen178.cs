using System;
using UnityEngine;

// Micro-surfaces are already fully modelled. Share a shading normal inside
// each leaf blade or overlapping petal, without rounding the wood behind it.
internal static class Pollen178 {
    static byte Encode(float c){
        return unchecked((byte)Mathf.RoundToInt(Mathf.Clamp(c,-1f,1f)*127f));
    }
    static Vector3 Point(byte[] points,int k) {
        return new Vector3(BitConverter.ToSingle(points,12*k),BitConverter.ToSingle(points,12*k+4),BitConverter.ToSingle(points,12*k+8));
    }
    static void Add(Vector3[] bank,int index,Vector3 normal,float angle) {
        // Thin sheets can face either way, especially next to the rolled
        // underside of the lip. Orient locally so opposing normals do not cancel.
        bank[index]+=normal*(Vector3.Dot(bank[index],normal)<0?-angle:angle);
    }
    internal static byte[] Make(byte[] points,byte[] colors,byte[] triangles,bool narrow=false) {
        if(narrow){
            for(int j=3;j<colors.Length;j+=4)if(colors[j]!=183&&colors[j]!=187)return null;
        }else{
        if(colors.Length==0||(colors[3]!=34&&colors[3]!=192))return null;
        for(int j=3;j<colors.Length;j+=4)if(colors[j]!=34&&colors[j]!=192)return null;
        }
        var bank=new Vector3[points.Length/12];
        var data=new byte[colors.Length];
        for(int j=0;j<triangles.Length;j+=12) {
            int a=BitConverter.ToInt32(triangles,j),b=BitConverter.ToInt32(triangles,j+4),c=BitConverter.ToInt32(triangles,j+8);
            Vector3 u=Point(points,a),v=Point(points,b),w=Point(points,c);
            Vector3 uv=v-u,uw=w-u,vw=w-v;
            Vector3 normal=Vector3.Cross(uv,uw);
            float norm=normal.magnitude;
            if(norm<1e-11f)continue;
            float alpha=Mathf.Atan2(norm,Vector3.Dot(uw,uv)),beta=Mathf.Atan2(norm,Vector3.Dot(vw,-uv));
            normal/=norm;
            Add(bank,a,normal,alpha);
            Add(bank,b,normal,beta);
            Add(bank,c,normal,Mathf.Max(0,Mathf.PI-alpha-beta));
        }
        for(int j=0;j<bank.Length;j++) {
            Vector3 h=bank[j].normalized;
            data[j*4]=Encode(h.x);data[j*4+1]=Encode(h.y);data[j*4+2]=Encode(h.z);data[j*4+3]=127;
        }
        return data;
    }
}
