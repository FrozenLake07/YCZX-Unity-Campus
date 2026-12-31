#ifndef LM_LAKE_LIGHTS_INCLUDED
#define LM_LAKE_LIGHTS_INCLUDED
// Opal glass at the water's edge. Geometry selects the fitting. The same
// lake clock drives the diffuser, its indirect spill, and the mirror pass.
half4 lmLakeLamp(float3 p, half3 n, half3 l, half sh, half3 b)
{
    int mode=(int)(_LMTest17+.5);
    if(mode==3)return half4(b,1.);
    if(mode==4)return half4(.29,.29,.29,1.);
    if(mode==5)return half4(.5+.5*n,1.);
    if(mode==6||mode==7)return half4(0.,0.,0.,1.);
    if(mode==8){
        half v=lerp(.12,.77,frac(dot(floor(p*10.),float3(.5,.5,.5)))*2.);
        return half4(v.xxx,1.);
    }
    if(mode==11 || mode==12 || mode==13)
        return lmGeometryTest(mode,n,saturate(dot(n,l)),sh);
    half3 base=lerp(b,half3(.804,.745,.643),.64);
    UNITY_BRANCH if(_LMQuality>.5 && distance(_WorldSpaceCameraPos,p)<8.){
        float2 glass=(abs(n.y)>.66?p.xz:(abs(n.x)>.66?p.zy:p.xy));
        half dispersion=LM_WRAP(_Chips,glass*2.211).r-.507;
        base*=1.+dispersion*.225*(1.-smoothstep(3.,8.,distance(_WorldSpaceCameraPos,p)));
    }
    half power=smoothstep(.135,.84,_LMLit);
    if(mode==1){base=.38;power=0.;}
    half sky=.184+.167*saturate(.5+.5*n.y);
    half3 c=base*(sky*(1.-.917*_LMNight)+_LightColor0.rgb*(.074+.76*saturate(dot(n,l)))*sh);
    // Pin lights are set into paving. The higher linear fixtures illuminate
    // the pavilion fascia and the gym portico with a warmer spectrum.
    half brightness=p.y<0. ? 1.482 : p.y<.76 ? 1.94 : p.y<4.1 ? 2.693 : 3.214;
    if(p.z>0.)c+=half3(1.,.497,.114)*7.9*power;
    else c+=half3(1.,.457,.085)*brightness*power;
    return half4(aerial(c,p),1.);
}

float lmSpill(float3 offset, half3 n, float radius)
{
    float d2=dot(offset,offset);
    float incidence=saturate(dot(n,offset)*rsqrt(d2+.0002));
    float t=1.-saturate(d2/(radius*radius));
    return (.21+.79*incidence)*t*t/(1.+13.*d2/(radius*radius));
}

half lmPortico(float3 p)
{
    float2 d=abs(p.xz-float2(75.94,-192.25));
    return (1.-smoothstep(4.32,6.18,d.x))*(1.-smoothstep(26.27,28.4,d.y))
           *smoothstep(.64,1.04,p.y);
}

half3 lmLakeBounce(float3 p, half3 n)
{
    half warm=0.;
    UNITY_BRANCH if(p.x>63. && p.x<81. && p.z> -222. && p.z< -161. && p.y<5.){
        float3 diffuser=float3(73.502,3.641,clamp(p.z,-218.484,-166.033));
        warm+=.52*lmSpill(diffuser-p,n,3.3);
        float z=clamp(p.z,-217.54,-169.452);
        warm+=.689*lmSpill(float3(66.622,-.151,z)-p,n,1.26);
        // Nearest of four recessed lights at the nosings.
        float j=clamp(floor((p.x-69.48)/.436+.5),0.,3.);
        warm+=.46*lmSpill(float3(69.451+.436*j,.29+.114*j,z)-p,n,.813);
        float az=clamp(p.z,-217.65,-167.53);
        float x=abs(az-(-214.15+clamp(floor((az+214.15)/12.+.5),0.,3.)*12.));
        float band=1.-smoothstep(3.4,5.2,min(x,abs(az+171.03)));
        warm+=.78*band*lmSpill(float3(76.10,3.667,az)-p,n,5.65);
    }
    UNITY_BRANCH if(p.x>34. && p.x<51. && p.z> -236. && p.z< -223. && p.y>2.){
        float2 q=p.xz-float2(42.5,-229.7);
        float2 span=float2(5.108,3.528);
        float2 r=clamp(q,-span,span);
        if(abs(q.x)-span.x>abs(q.y)-span.y)r.x=span.x*sign(q.x);
        else r.y=span.y*sign(q.y);
        float v=abs(r.x)<5.108 ? span.x-abs(r.x) : span.y-abs(r.y);
        float h=4.7+.995*exp(-1.67*v);
        warm+=.716*lmSpill(float3(r.x-q.x,h-p.y,r.y-q.y),n,2.2);
    }
    return half3(1.,.515,.168)*warm*smoothstep(.08,.71,_LMLit);
}
#endif
