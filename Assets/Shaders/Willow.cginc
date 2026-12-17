#ifndef LM_WILLOW_INCLUDED
#define LM_WILLOW_INCLUDED
// Normalized cross-blade and petiole-to-tip coordinates, plus original colour group.
// These are vertex attributes, never sRGB data. The four colours below are in sRGB.
half4 lmWillow(float3 p,float3 n,half3 v,half3 l,half sh,half3 uvSlot,float dist)
{
    clip(2.5-_LMSeason);
    int test=(int)(_LMTest17+.5);
    float2 uv=uvSlot.xy;
    float2 du=ddx(uv),dv=ddy(uv);
    float det=du.x*dv.y-du.y*dv.x;
    float3 dx=ddx(p),dy=ddy(p);
    // XYZ -> XZY in the exporter changes handedness. Geometric n faces
    // the camera on this two-sided surface. Lower surfaces are paler.
    half underside=step(0.,dot(cross(dx,dy),n)*det);
    half3 tone=uvSlot.z<.1667?half3(92.,123.,61.):uvSlot.z<.5?half3(81.,130.,66.):
               uvSlot.z<.8333?half3(69.,112.,56.):half3(118.,144.,74.);
    float spread=abs(uv.x-.5)*2.;
    float profile=saturate(1.-spread);
    float width=max(.001,abs(du.x)+abs(dv.x));
    float ribbon=max(.001,abs(du.y)+abs(dv.y));
    float q=uv.y;
    float vein=1.-smoothstep(.012,.048+width,abs(uv.x-.5));
    vein*=saturate(.023/width)*(1.-smoothstep(.69,1.,q));
    float cycle=(q-.052*spread-.018*spread*spread)*(18.+6.*uvSlot.b);
    float edge=abs(frac(cycle+.5)-.5);
    float secondary=(1.-smoothstep(.005,.075,edge))*saturate(1.-ribbon*39.);
    float petiole=1.-smoothstep(.038,.066,q);
    half3 b=GammaToLinearSpace(tone/255.);
    b=foliage(b,.08+.19*uvSlot.z,.91);
    b=lerp(b,b*half3(1.19,1.13,1.53)+half3(.026,.019,.022),underside*.89);
    b*=1.+.08*profile-.047*spread+.10*secondary;
    b=lerp(b,b*half3(1.31,1.17,1.13)+half3(.052,.036,.009),max(vein,petiole));
    half rough=test==10?.5:clamp(.557+.162*underside+.068*secondary-.18*_LMWet,.32,.82);
    if(test==8){
        float2 cell=floor(uv*float2(4.,20.));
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
        n=normalize(n+axis*(uv.x-.5)*(.055+.39*vein)*(1.-2.*underside));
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
    half through=saturate(-nl)*(.47+.12*underside)*(1.-.38*vein);
    half3 sun=_LightColor0.rgb*sh;
    half3 light=b*((.229+.071*n.y)*(1.-.88*_LMNight)+sun*(.116+.781*saturate(nl)));
    light+=sun*b*half3(1.12,1.08,.88)*through;
    float3 h=l+v;
    h*=rsqrt(max(.00001,dot(h,h)));
    light+=sun*pow(saturate(dot(n,h)),lerp(72.,9.,rough))*(.09-.078*rough)*saturate(nl);
    return half4(aerial(light,p),1.);
}
#endif
