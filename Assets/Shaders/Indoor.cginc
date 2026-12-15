// Recessed fixtures sampled from the exported mesh. Fluorescent spill and
// stage lighting are local analytic area approximations, independent of the sun.
half footprint(float3 p,half3 n,float3 centre,float falloff){
    float3 dir=centre-p;
    float d2=dot(dir,dir);
    half t=saturate(1.-falloff*d2);
    return t*t*(.135+.865*saturate(dot(n,dir)*rsqrt(d2+.025)));
}
half3 roomLight(float3 p,float3 n,half3 v,half3 b,int k){
    half3 added=0;
    if(p.x> -113.2&&p.x< -79.72&&p.z> -235.1&&p.z< -190.9&&p.y<15.2){
        float x=p.x+96.475;
        float z=p.z+229.55;
        half walls=1.-smoothstep(14.48,16.61,abs(x));
        half stage=(1.-smoothstep(3.21,5.9,abs(z)))*(1.-smoothstep(10.78,13.8,abs(x)));
        if(abs(x)<8.5 && abs(p.z+233.069)<.015 && p.y>2.44 && p.y<9.41 && b.b>b.r*2.)added+=b*1.026;
        float area=exp2(-.033*x*x-.123*(z+2.7)*(z+2.7));
        added+=b*area*half3(.106,.196,.524);
        float3 cone=float3(abs(x)-5.63,(p.y-1.56)*.183,z-.84-(p.y-1.56)*.25);
        float white=saturate(.4+.61*dot(n,normalize(float3(.047,.87,.47))));
        half soft=exp2(-.082*dot(cone,cone))+.825*exp2(-.118*(x*x+(z-.53)*(z-.53)));
        added+=stage*b*soft*white*half3(1.219,.841,.524);
        // Velvet pile and rippled highlights run parallel with the curtain.
        if(stage>.01 && b.r>b.g*2.6 && b.r>.10 && b.b<b.r*.66){
           float highlight=.5+.5*cos(32.*x+sin(x*3.21));
           added+=b*half3(1.13,.791,.482)*stage*(.085+.29*highlight)*(.83+.42*abs(n.x));
        }
        half floorMask=walls*smoothstep(2.89,7.,z)*(1.-smoothstep(31.6,38.5,z));
        half aisle=.32+.23*cos(x*1.19);
        added+=b*half3(.188,.164,.145)*floorMask*(.39+.61*saturate(n.y))*(1.+aisle);
    }
    if(p.y>-.49&&p.y<3.03&&p.x>41.&&p.x<66.5&&p.z> -82.&&p.z< -57.){
        float3 axis=float3(1.97,0.,1.97);
        float3 rel=p-float3(50.71,2.76,-72.07);
        float i=clamp(floor(dot(axis,rel)/dot(axis,axis)+.5),0.,4.);
        float3 lamp=float3(50.71,2.76,-72.07)+i*axis;
        half light=footprint(p,n,lamp,.048);
        if(i>0)light+=footprint(p,n,lamp-axis,.048);
        if(i<4)light+=footprint(p,n,lamp+axis,.048);
        half wall=exp2(-.144*pow(abs(rel.x-rel.z+3.16),2.))*(1.-smoothstep(4.6,8.57,abs(rel.z-3.98)));
        half diffuse=.084+.368*light+.116*wall;
        float3 h=normalize(v+normalize(lamp-p));
        half reflection=pow(saturate(dot(h,n)),49.)*light;
        added+=half3(1.,.826,.584)*(b*diffuse+.073*reflection)*smoothstep(41.,44.,p.x)*(1.-smoothstep(61.,66.,p.x))*(1.-smoothstep(2.78,3.,p.y));
    }
    if(p.y>3.78&&p.y<7.77&&abs(p.x)<15.3&&p.z> -59.56&&p.z< -44.8){
        float lx=clamp(round((p.x-1.17)/4.62),-3.,3.)*4.62+1.17;
        float lz=round(clamp((p.z+47.93)/4.32,-2.,0.))*4.32-47.93;
        half local=footprint(p,n,float3(lx,7.67,lz),.044);
        half spill=smoothstep(-59.5,-55.7,p.z)*(1.-smoothstep(-47.96,-44.8,p.z))*(1.-smoothstep(12.88,15.3,abs(p.x)));
        added+=b*half3(.995,.878,.689)*(.094+.276*local)*spill;
    }
    return added;
}
