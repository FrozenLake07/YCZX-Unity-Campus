using System;
using UnityEditor;
using UnityEngine;

// Seeded stone chips in a continuous matrix, one repeat per 1.82 m.
// Wrap every chip rather than mirroring tiles or repeating a road photograph.
internal static class Aggregate {
    internal static Texture2D Make(){
        const string path="Assets/Art/Terrazzo.asset";
        var cached=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(cached)return cached;
        const int size=2048;
        var data=new byte[size*size];
        var rng=new System.Random(1927);
        for(int i=0;i<data.Length;i++)data[i]=(byte)rng.Next(112,144);
        for(int layer=0;layer<3;layer++){
            int count=new[]{11500,48000,135000}[layer];
            for(int j=0;j<count;j++){
                int x=rng.Next(size),y=rng.Next(size);
                float a=(float)rng.NextDouble()*6.283185f,u=Mathf.Cos(a),v=Mathf.Sin(a);
                float dx=(layer==0?6.1f:layer==1?3.1f:1.34f)*(.42f+(float)rng.NextDouble());
                float dy=dx*(.36f+.59f*(float)rng.NextDouble());
                int radius=Mathf.CeilToInt(dx+1);
                int tone=rng.Next(100)<31?rng.Next(26,96):rng.Next(132,211);
                float skew=.45f*(float)rng.NextDouble();
                for(int iy=-radius;iy<=radius;iy++)for(int ix=-radius;ix<=radius;ix++){
                    float p=(ix*u+iy*v)/dx,q=(iy*u-ix*v)/dy;
                    float cut=Mathf.Max(Mathf.Max(Mathf.Abs(p),Mathf.Abs(q)),Mathf.Max(Mathf.Abs(p+.69f*q),Mathf.Abs(q-p*.71f+skew)));
                    if(cut>=1.1f)continue;
                    int i=((x+ix)&(size-1))+size*((y+iy)&(size-1));
                    data[i]=(byte)Mathf.Lerp(data[i],tone,Mathf.Clamp01((1.1f-cut)*dy));
                }
            }
        }
        var texture=new Texture2D(size,size,TextureFormat.R8,true,true){name="水磨石骨料",wrapMode=TextureWrapMode.Repeat,anisoLevel=8,filterMode=FilterMode.Trilinear};
        texture.SetPixelData(data,0);texture.Apply(true,true);
        AssetDatabase.CreateAsset(texture,path);
        return texture;
    }
}
