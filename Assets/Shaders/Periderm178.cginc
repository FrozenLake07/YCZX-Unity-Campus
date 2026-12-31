#ifndef LM_PRUNUS_INCLUDED
#define LM_PRUNUS_INCLUDED
// U runs from the claw to the notched edge. V is signed width, with the
// centre of the blade at .5. Filter veins before they become subpixel.
half4 lmPrunus(float3 p,float3 geom,float3 smoothN,half3 eye,half3 light,
               half shadow,half3 tint,bool leaf) {
    float2 uv=tint.rg;
    float u=uv.x, v=uv.y*2.-1., q=tint.b;
    float du=max(.00005,length(ddx(uv))+length(ddy(uv)));
    float3 n=smoothN*rsqrt(max(dot(smoothN,smoothN),1.e-9));
    n=dot(n,n)<.5?geom:(dot(n,eye)<0.?-n:n);
    float3 dx=ddx(p),dy=ddy(p);
    float2 a=ddx(uv),b=ddy(uv);
    float3 side=a.x*dy-b.x*dx;
    side*=rsqrt(max(1.e-16,dot(side,side)))*sign(a.x*b.y-a.y*b.x);
    float vein,warp;
    half3 pigment,glow;
    half rough,trans;
    if(leaf) {
        float theta=(u-.241*abs(v)+.052*v*v)*8.+q*.52;
        float veins=lmLotusLine(theta,du*6.8,.024);
        float rib=1.-smoothstep(.011,.022+du*1.85,abs(v));
        vein=(veins*.29+rib*.72)*saturate(1.-du*6.6);
        warp=(.016*sin(6.283*theta)+.084*sign(v)*rib)*saturate(1.-du*18.);
        pigment=lerp(half3(88.,124.,41.),half3(168.,188.,68.),saturate(.24+q*.72-.34*abs(v)));
        pigment=lerp(pigment,half3(157.,113.,63.),smoothstep(.847,.97,q)*.72);
        pigment=lerp(pigment,half3(202.,206.,117.),vein);
        if(_LMSeason>1.5)pigment=lerp(pigment,half3(193.,113.,49.),.63);
        glow=half3(1.045,1.113,.672);trans=.38;rough=.57;
    }else{
        bool pink=q>.375;
        float hue=pink?saturate((q-.412)*1.92):saturate(q*3.22);
        float fan=v/(.135+1.76*u)+.011*sin(13.2*u+q*24.+v*3.);
        float radial=fan*7.2+q*3.93+.082*sin(22.*u+17.*q);
        float primary=lmLotusLine(radial,du*7.3,.035);
        float fork=lmLotusLine(2.12*radial+.67*u,du*17.,.021)*smoothstep(.35,.65,u);
        float atten=(1.-smoothstep(.011,.056,du))*smoothstep(.05,.32,u);
        vein=(primary+.52*fork)*atten;
        warp=atten*(.03*sin(6.283*radial)+.014*sin(18.*radial+q*2.));
        half3 tip=pink?lerp(half3(255.,235.,242.),half3(255.,152.,189.),hue):
                        lerp(half3(255.,252.,237.),half3(255.,228.,230.),hue);
        half3 centre=pink?half3(177.,63.,93.):half3(207.,138.,123.);
        float dilute=smoothstep(.025,.572,u+.062*abs(v)+.024*sin(radial*4.)*atten);
        pigment=lerp(centre,tip,.182+.818*dilute);
        pigment=lerp(pigment,half3(255.,249.,239.),smoothstep(.67,.98,u)*(.155+.056*hue));
        pigment-=vein*half3(3.,10.,7.)*(1.18-.48*u);
        glow=half3(1.108,1.036,.982);
        trans=.34+.32*dilute+.036*abs(v)-.066*vein;rough=.793;
    }
    half3 base=GammaToLinearSpace(saturate(pigment/255.));
    int test=(int)(_LMTest17+.5);
    if(test!=9)n=normalize(n+warp*side);
    if(test==1)base=.38;
    if(test==3)return half4(base,1.);
    if(test==4)return half4(rough.xxx,1.);
    if(test==5)return half4(.5+.5*n,1.);
    if(test==6||test==7)return half4(0.,0.,0.,1.);
    if(test==8)return half4(uv,.35,1.);
    if(test==10)rough=.5;
    if(test==11)return half4((.18*(.28+.72*saturate(dot(geom,light))*shadow)).xxx,1.);
    if(test==12||test==13){
        half lamp=saturate(dot(n,half3(test==12?-.8660254:.8660254,.30,-.40)));
        return half4(lamp.xxx,1.);
    }
    half nl=dot(n,light),up=.5+.5*n.y;
    half3 sky=lerp(half3(.219,.218,.204),half3(.332,.351,.373),up);
    // Wide-angle diffuse transmission through an optically thin lamina.
    half wrap=saturate(.25+.75*nl);
    half forward=saturate(-dot(light,eye));
    half3 through=glow*trans*(saturate(.24-.76*nl)+.112*forward*forward);
    half3 illum=sky*(1.-.917*_LMNight)+_LightColor0.rgb*(.87*wrap+through)*shadow;
    half3 h=light+eye;h*=rsqrt(max(1.e-5,dot(h,h)));
    half sheen=pow(saturate(dot(n,h)),lerp(48.,8.,rough))*(leaf?.019:.006)*shadow;
    return half4(aerial(base*illum+sheen*_LightColor0.rgb,p),1.);
}
// Mottled cherry bark with fine transverse lenticels and interrupted vertical
// grain. Face the interpolated normal toward the viewer for the twig undersides.
float lmCherryHash(float2 cell) {
    float3 h=frac(cell.xyx*float3(.1031,.1030,.0973));
    h+=dot(h,h.yzx+33.33);
    return frac((h.x+h.y)*h.z);
}
float lmCherryNoise(float2 uv) {
    float2 cell=floor(uv);
    float2 f=frac(uv);
    f=f*f*(3.-2.*f);
    float p=lerp(lmCherryHash(cell),lmCherryHash(cell+float2(1,0)),f.x);
    float q=lerp(lmCherryHash(cell+float2(0,1)),lmCherryHash(cell+1.),f.x);
    return lerp(p,q,f.y)-.5;
}
sampler2D _LM178Bark;
half4 lmPrunusBark(float3 p,float3 geom,float3 smoothN,half3 eye,half3 light,
                    half shadow,half3 b,float dist) {
    float3 n=smoothN*rsqrt(max(dot(smoothN,smoothN),1.e-9));
    n=dot(n,n)<.5?geom:(dot(n,eye)<0.?-n:n);
    float2 plane=float2(p.x*.714+p.z*.699,p.y+.033*p.z);
    half m=LM_WRAP(_Chips,plane*1.09).r-.505;
    half grain=LM_WRAP(_Chips,p.zy*float2(3.71,.85)+p.x*float2(3.08,.05)).g-.51;
    float mm=max(length(ddx(p)),length(ddy(p)));
    float filterFine=1.-smoothstep(.0012,.007,mm);
    float filterCoarse=1.-smoothstep(.01,.038,mm);
    float2 across=float2(p.x*.853-p.z*.522,p.y-.06*p.z);
    float blot=lmCherryNoise(plane*float2(13.,10.))*filterCoarse;
    float cracks=lmCherryNoise(across*float2(66.,16.)+blot*.59)*filterCoarse;
    float flakes=lmCherryNoise(plane*float2(103.,270.)+cracks)*filterFine;
    float2 q=plane*float2(14.7,44.)+m*.24+float2(blot*.12,cracks*.16);
    q.x+=lmCherryHash(float2(floor(q.y),1.));
    float2 band=floor(q);
    float h=lmCherryHash(band);
    q.y+=(h-.5)*.43;
    float2 loc=frac(q)-.5;
    float2 delta=max(.0002,fwidth(q));
    float width=abs(loc.y+loc.x*(h-.5)*.39);
    half pore=(1.-smoothstep(.021,.047+delta.y,width))*(1.-smoothstep(.04,.17,abs(loc.x)));
    pore*=saturate(1.-delta.y*1.5)*smoothstep(.34,.78,h);
    float bite=smoothstep(.176,.417,cracks-.29*flakes);
    half3 base=b*half3(.985,1.057,1.115)*clamp(1.18+.76*m+1.31*grain+.61*blot+.66*flakes-.39*bite,.54,1.93);
    base=lerp(base,half3(.286,.217,.158),pore*(.61+.31*flakes));
    if(_LMTest17!=9.)n=normalize(n+float3(grain*.27+.183*cracks,.22*m-.151*pore+.093*flakes,grain*.138-.132*cracks));
    // Cork pores, lifted scales and old growth follow two tangent
    // directions. Use continuously weighted projections even at a fork.
    float3 q178=p*1.468;
    float3 axial=abs(n); axial*=axial; axial*=axial;
    axial/=max(.001,dot(axial,float3(1.,1.,1.)));
    half4 x178=tex2D(_LM178Bark,q178.zy+float2(.131,.231));
    half4 y178=tex2D(_LM178Bark,q178.xz+.347);
    half4 z178=tex2D(_LM178Bark,q178.xy);
    half4 sap=axial.x*x178+axial.y*y178+axial.z*z178;
    half tissue=sap.b-.428;
    half moss=1.-smoothstep(.12,.85,p.y);
    half old=saturate(.4+.75*blot+.43*m+1.14*tissue);
    base=lerp(base*half3(.956,1.101,1.197),base*half3(1.106,.967,.867),old);
    base*=clamp(1.+1.37*tissue,.50,1.57);
    base=lerp(base,half3(.216,.181,.137),.57*smoothstep(.582,.791,sap.b));
    base=lerp(base,half3(.054,.059,.035),moss*(.181+.175*old));
    float3 relief=float3(0.,x178.g-.5,x178.r-.5)*axial.x
                 +float3(y178.r-.5,0.,y178.g-.5)*axial.y
                 +float3(z178.r-.5,z178.g-.5,0.)*axial.z;
    if(_LMTest17!=9.)n=normalize(n+1.256*relief);
    half dry=clamp(.74-.37*(sap.a-.44)+.077*old-.295*_LMWet,.258,.91);
    if(_LMTest17==10.)dry=.5;
    int test=(int)(_LMTest17+.5);
    if(test==1)base=.38;
    if(test==3)return half4(base,1.);
    if(test==4)return half4(dry.xxx,1.);
    if(test==5)return half4(.5+.5*n,1.);
    if(test==6||test==7)return half4(0.,0.,0.,1.);
    if(test==8)return half4(frac(plane),.25,1.);
    if(test==11)return half4((.18*(.28+.72*saturate(dot(geom,light))*shadow)).xxx,1.);
    if(test==12||test==13){
        half lamp=saturate(dot(n,half3(test==12?-.8660254:.8660254,.30,-.40)));
        return half4(lamp.xxx,1.);
    }
    half3 sky=lerp(half3(.198,.19,.172),half3(.336,.358,.394),.5+.5*n.y);
    half direct=saturate(.145+.855*dot(n,light))*shadow;
    float3 hv=normalize(light+eye);
    half soft=pow(saturate(dot(hv,n)),lerp(93.,7.,dry));
    half edge=1.-saturate(dot(n,eye));
    half gloss=(.023+.077*_LMWet)*soft*(1.-.625*dry)*direct;
    half3 daylight=sky*(1.-.92*_LMNight);
    half3 finish=base*(1.-.216*_LMWet)*(daylight+_LightColor0.rgb*direct);
    finish+=daylight*(edge*edge)*(.010+.014*_LMWet)+_LightColor0.rgb*gloss;
    return half4(aerial(finish,p),1.);
}
#endif