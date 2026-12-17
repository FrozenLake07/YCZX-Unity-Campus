#ifndef LM_SKIFF_INCLUDED
#define LM_SKIFF_INCLUDED
// Reeds, cane hoops and carpentry of the moored boat. The crossing strips,
// bindings and plank joints are real geometry. The wood map supplies grain.
half4 lmSkiff(float3 p, float3 geom, half3 eye, half3 sun, half shadow, half3 colour, float dist)
{
    int mode=(int)(_LMTest17+.5);
    const float2 across=float2(-.852629,-.522516);
    const float2 fore=float2(.522516,-.852629);
    float2 delta=p.xz-float2(39.823,-193.391);
    float x=dot(delta,across),y=dot(delta,fore),height=p.y+.322;
    half3 code=round(LinearToGammaSpace(colour)*255.);
    bool outer=abs(code.r-160.)<1.8;
    bool rim=abs(code.r-177.)<1.8 && code.g<130.;
    bool plank=abs(code.r-205.)<1.8;
    bool reed=code.r>175. && code.g>131. && !plank;
    bool upper=height>.215 && abs(y)<.615;
    float angle=atan2((height-.227)*.6875,x);
    float arc=.61*angle;
    float2 uv=upper?float2(arc,y):float2(y,abs(geom.y)>.62?x:height);
    if(plank)uv=float2(x,y);
    float2 q=uv*(reed?float2(1.73,5.3):float2(.73,2.61));
    float2 dx=ddx(q),dy=ddy(q);
    float fibre=tex2Dgrad(_Wood,q,dx,dy).g;
    float change=tex2Dgrad(_Wood,q+float2(0.,.0022),dx,dy).g-fibre;
    float variation=clamp((fibre-.129)*1.892,-.224,.232);
    half3 albedo=colour*(1.+variation*(reed?.57:1.));
    float dry=outer?smoothstep(.008,.078,height):1.;
    half rough=outer?.56:rim?.428:plank?.512:reed?.55:.62;
    if(reed)rough+=clamp((194.-code.r)*.002,-.022,.052);
    if(abs(code.r-193.)<1.8)rough=.46;
    if(code.r<117. && code.g>79.)rough=.68;
    rough=lerp(.251,rough,dry);
    albedo*=lerp(.415,1.,dry);
    half3 n=geom;
    float3 u=float3(fore.x,0,fore.y);
    if(upper)u=float3(-across.x*sin(angle),cos(angle),-across.y*sin(angle));
    else if(plank)u=float3(across.x,0,across.y);
    float3 w=cross(u,geom);
    if(mode!=9)n=normalize(geom+w*change*(reed?.64:.482));
    half openAir=saturate(geom.y+.58);
    half wet=_LMWet*openAir;
    rough=lerp(rough,.197,.71*wet);
    albedo*=1.-.187*wet;
    half sky=saturate(.5+.5*n.y);
    half3 ambient=lerp(half3(.183,.218,.185),half3(.313,.356,.383),sky);
    half3 bounce=ambient*albedo*(1.-.939*_LMNight);
    if(_LMSnow>.01){
        float3 normal=n;
        lmSnowCover(p,geom,eye,mapUV(p),182,upper || abs(y)>.611?1.:0.,albedo,rough,normal,bounce);
        n=normal;
    }
    if(mode==10)rough=.5;
    if(mode==1){albedo=.38;bounce=.38*ambient*(1.-.939*_LMNight);}
    if(mode==3)return half4(albedo,1.);
    if(mode==4)return half4(rough.xxx,1.);
    if(mode==5)return half4(.5+.5*n,1.);
    if(mode==6||mode==7)return half4(0.,0.,0.,1.);
    if(mode==8){
        half v=lerp(.12,.77,frac(dot(floor(uv*10.),float2(.5,.5)))*2.);
        return half4(v.xxx,1.);
    }
    if(mode==11){
        half v=.18*(.28+.72*saturate(dot(geom,sun))*shadow);
        return half4(v.xxx,1.);
    }
    if(mode==12||mode==13){
        half v=saturate(dot(n,half3(mode==12?-.8660254:.8660254,.30,-.40)));
        return half4(v.xxx,1.);
    }
    half3 h=eye+sun;
    h*=rsqrt(max(dot(h,h),1.e-6));
    half nl=saturate(dot(n,sun));
    half varnish=(outer||rim)?.138:reed?.058:.081;
    half fresnel=pow(saturate(1.-dot(eye,h)),5.);
    half tight=lerp(167.,8.,rough);
    half spec=pow(saturate(dot(n,h)),tight)*lerp(varnish,.73,fresnel)*(1.-.77*rough);
    half3 incoming=_LightColor0.rgb*shadow;
    half3 energy=bounce+incoming*(albedo*(.108+.811*nl)+spec*nl);
    // Soft overcast irradiance from the unobstructed hemisphere above the lake.
    half covered=smoothstep(.12,.61,_LMCloud)*(1.-.76*_LMWet);
    half lift=covered*(1.-_LMNight)*(1.-.64*_Dusk);
    energy+=albedo*half3(.326,.287,.233)*(.46+.54*sky)*_LMCloud*(1.-_LMNight);
    energy*=1.+lift*(.095+.535*smoothstep(.61,.98,sky));
    energy+=half3(.088,.069,.058)*lift*(.135+.865*sky*sky)*dry;
    return half4(aerial(energy,p),1.);
}
#endif
