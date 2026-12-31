using System;
using System.IO;
using UnityEngine;

// A dedicated group contains only regular shafts and collars. Recover the
// *existing* rim dimensions in double precision, prior to mesh optimization.
// Store the cylinder centre and negative radius once per source vertex.
// Upper and lower radii may differ on the flared collars.
internal static class Column178 {
    internal static void Prepare(Mesh mesh) {
        var points=mesh.vertices;
        var axes=new Vector4[points.Length];
        var flare=new Vector2[points.Length];
        int low=0;
        float room=0;
        while(low<points.Length){
            int high=low+1;
            float a=points[low].y;
            while(high<points.Length && Mathf.Abs(points[high].y-a)<.00003f)high++;
            int count=high-low;
            int end=high+count;
            if(count<16||count>80||end>points.Length)throw new InvalidDataException(mesh.name+" rim");
            float b=points[high].y;
            double x=0,z=0;
            for(int i=low;i<high;i++){
                var p=points[i];
                x+=p.x;z+=p.z;
            }
            x/=count;z/=count;
            double sum=0;
            for(int i=low;i<high;i++){
                double u=points[i].x-x,v=points[i].z-z;
                sum+=Math.Sqrt(u*u+v*v);
            }
            double far=0;
            for(int i=high;i<end;i++){
                double u=points[i].x-x,v=points[i].z-z;
                far+=Math.Sqrt(u*u+v*v);
            }
            double r0=sum/count, r1=far/count;
            float radius=(float)(.5*(r0+r1));
            float slope=Math.Abs(r1-r0)<.000074?0:(float)((r1-r0)/(b-a));
            float padding=(float)(1.0012/Math.Cos(Math.PI/count));
            var profile=new Vector2(slope,padding);
            var pivot=new Vector4((float)x,(a+b)*.5f,(float)z,-radius);
            for(int i=low;i<end;i++){
                var v=points[i];
                double d=Math.Sqrt((v.x-x)*(v.x-x)+(v.z-z)*(v.z-z));
                if(Math.Abs((i<high?r0:r1)-d)>.0001||Mathf.Abs(v.y-(i<high?a:b))>.00006f)
                    throw new InvalidDataException(mesh.name+" cylinder");
                axes[i]=pivot;flare[i]=profile;
            }
            room=Mathf.Max(room,radius*.056f);
            low=end;
        }
        mesh.SetUVs(2,axes);
        mesh.SetUVs(3,flare);
        var bounds=mesh.bounds;
        bounds.Expand(new Vector3(room+.001f,0,room+.001f));
        mesh.bounds=bounds;
    }
}
