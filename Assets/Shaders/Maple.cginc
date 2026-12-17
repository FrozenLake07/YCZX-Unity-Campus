#ifndef LM_MAPLE_INCLUDED
#define LM_MAPLE_INCLUDED
// P13 shows red, bronze and green within the lakeside group. The RGB byte
// layout stores normalized fan coordinates and a four-colour palette index.
half4 lmMaple(float3 p,float3 n,half3 v,half3 l,half sh,half3 chart,float dist)
{
    clip(2.5-_LMSeason);
    int test=(int)(_LMTest17+.5);
    float2 uv=chart.xy;
    float2 q=(uv-float2(.5,.236))/float2(.584,.749);
    float2 du=ddx(q),dv=ddy(q);
    float det=du.x*dv.y-du.y*dv.x;
    float3 dx=ddx(p),dy=ddy(p);
    half underside=step(0.,dot(cross(dx,dy),n)*det);
    float2 a=float2(abs(q.x),q.y);
    // Distances to the seven rays measured from the petiole junction.
    float rayDistance=min(a.x,abs(dot(a,float2(.85717,-.51504))));
    rayDistance=min(rayDistance,abs(dot(a,float2(.43837,-.89879))));
    rayDistance=min(rayDistance,abs(dot(a,float2(-.15643,-.98769))));
    float fade=saturate(1.-dist*.123);
    float stem=1.-smoothstep(-.037,.004,a.y);
    float vein=(1.-smoothstep(.002,.022,rayDistance))*fade;
    float secondary=abs(frac(length(q)*17.4-2.7*rayDistance+.5)-.5);
    secondary=(1.-smoothstep(.008,.095,secondary))*fade*saturate(1.-dot(abs(du)+abs(dv),float2(9.,9.)));
    half3 tone=chart.z<.1667?half3(120.,47.,45.):chart.z<.5?half3(152.,64.,42.):
               chart.z<.8333?half3(98.,61.,37.):half3(78.,91.,46.);
    half3 b=GammaToLinearSpace(tone/255.);
    if(_LMSeason<.5)b*=half3(1.17,1.18,1.11);
    else if(_LMSeason>1.5)b=lerp(b,b.r*half3(1.30,.243,.065)+half3(.032,.009,.002),.58);
    half3 lighter=b*half3(1.10,1.16,1.20)+half3(.017,.015,.014);
    b=lerp(b,lighter,underside);
    b*=1.02-.072*length(q)+.063*secondary;
    b=lerp(b,b*1.16+half3(.043,.025,.009),max(vein,stem));
    half rough=test==10?.5:clamp(.565+.132*underside+.048*secondary-.19*_LMWet,.30,.82);
    if(test==8){
        float2 cell=floor(uv*float2(10.,10.));
        half toneCheck=lerp(.15,.64,frac((cell.x+cell.y)*.5)*2.);
        return half4(toneCheck.xxx,1.);
    }
    if(test==11){
        half grey=.18*(.28+.72*saturate(dot(n,l))*sh);
        return half4(grey.xxx,1.);
    }
    if(test!=9){
        float3 axis=(dx*dv.y-dy*du.y)*sign(det);
        axis*=rsqrt(max(1.e-22,dot(axis,axis)));
        n=normalize(n+axis*(q.x*.034+.102*vein*sign(q.x))*(1.-2.*underside));
    }
    if(test==12||test==13){
        half lamp=saturate(dot(n,half3(test==12?-.8660254:.8660254,.30,-.40)));
        return half4(lamp.xxx,1.);
    }
    if(test==3)return half4(b,1.);
    if(test==4)return half4(rough.xxx,1.);
    if(test==5)return half4(n*.5+.5,1.);
    if(test==6||test==7)return half4(0.,0.,0.,1.);
    if(test==1)b=.38;
    float nl=dot(n,l);
    half through=saturate(-nl)*(.45+.14*underside)*(1.-.31*vein);
    half3 sun=_LightColor0.rgb*sh;
    half3 lit=b*((.224+.073*n.y)*(1.-.88*_LMNight)+sun*(.124+.778*saturate(nl)));
    lit+=sun*b*half3(1.21,1.04,.85)*through;
    float3 h=l+v;
    h*=rsqrt(max(.00001,dot(h,h)));
    lit+=sun*pow(saturate(dot(n,h)),lerp(68.,10.,rough))*(.082-.068*rough)*saturate(nl);
    return half4(aerial(lit,p),1.);
}
#endif
