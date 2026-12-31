#ifndef LUMING_TIP180
#define LUMING_TIP180
// The under-canopy still casts and receives the existing physical shadow.
// The dense clipped growth resolves between those surfaces. Texture axes
// are east, north, height. Each texel contains directional moments * opacity.
#if defined(SHADER_API_D3D11)
Texture3D<float4> _LMTipVolume1710;
float _LMTipOn1710;
void lmTips1710(float3 p,half3 n,half3 v,half dist,inout half3 base,inout half2 slope,inout half rough){
    float zone=smoothstep(.22,.75,n.y)*(1.-smoothstep(-284.72,-284.06,p.z))*
        (1.-smoothstep(.295,.472,p.y));
    float end=_LMQuality<.5?9.:(_LMQuality<1.5?16.:22.);
    zone*=1.-smoothstep(.61*end,end,dist);
    UNITY_BRANCH if(zone<=.001 || _LMTipOn1710<.5)return;
    float3 bound=p-lmMantle180(p,_LMTest17,_LMWet,_LMSnow);
    float2 terrain=bound.xz+float2(.031,.027)*sin(float2(
        bound.z*4.7+bound.x*.84,bound.x*5.24+bound.z*.95));
    float2 flow=lmSprig180(bound.xz,.5,_LMTest17)*(.009-.004*_LMSnow);
    float oblique=rcp(max(.265,dot(n,v)));
    float2 reach=.096*oblique*v.xz;
    float size=max(.0002,dist/max(1.,_ScreenParams.y*.5*abs(UNITY_MATRIX_P._m11)));
    float lod=clamp(log2(size*.33e3)+.21*(oblique-1.),0.,2.85);
    // Fade from the individually modelled surface to the moment field.
    // The moments describe shade inside the clipped growth as well as colour.
    // Identical quadrature through the distance fade. Only the opacity
    // in a traversed interval contributes, and an opaque path ends early.
    int taps=_LMQuality<.5?6:(_LMQuality<1.5?9:14);
    float stepLen=rcp((float)taps);
    float stride=28.*stepLen*min(1.79,oblique);
    float3 sum=0.;
    float trans=1.;
    float peak=0.;
    [loop]for(int j=0;j<taps;j++){
        float d=(j+.5)*stepLen;
        float2 xz=terrain-reach*(d-.16)-flow*(1.-d)*(1.-d);
        float4 sampleLeaf=_LMTipVolume1710.SampleLevel(sampler_Grass,float3(xz*(1./.768),lerp(.953,.047,d)),lod);
        float a=1.-exp2(-sampleLeaf.a*stride);
        float w=a*trans;
        float3 m=float3((sampleLeaf.xy-128./255.)*(255./127.),sampleLeaf.b)/max(.024,sampleLeaf.a);
        sum+=m*w;
        peak+=(1.-d)*w;
        trans*=1.-a;
        if(trans<.035)break;
    }
    float age=saturate(.68*peak+.61*(sum.z+.16*trans));
    // Occupied paths choose a warm sun-facing tip. A deep or empty path
    // shows the older, cool leaf beneath it, not the same planar grain.
    float coverage=1.-trans;
    float layer=saturate((peak-.22*coverage)*1.79+.05*coverage);
    float green=saturate(1.33*(sum.z-.13*coverage));
    float young=saturate(.28*green+.72*layer);
    float vigour=saturate(base.g*3.47+.144);
    float3 ageHue=lerp(float3(.037,.089,.017),float3(.133,.295,.042),young*young);
    float3 floorTint=base*float3(.54,.58,.62);
    float3 tipTint=ageHue*(.41+.59*vigour)+base*float3(.296,.244,.441);
    float fall=1.-smoothstep(1.41,2.72,lod);
    float3 pigment=lerp(floorTint,tipTint,saturate(.45*coverage+.62*young));
    base=lerp(base,pigment,zone*(.66+.34*fall));
    rough=lerp(rough,clamp(rough+.058-.143*age,.36,.897),zone);
    slope=lerp(slope,slope*.26+sum.xy*(1.043-.24*young),zone*coverage);
}
#endif
#endif
