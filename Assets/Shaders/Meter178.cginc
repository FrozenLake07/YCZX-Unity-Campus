#ifndef LUMING_METER_178
#define LUMING_METER_178
sampler2D _LMShutter178;
float _LMAdapt178;

// Keep this meter in scene-linear units. The centre of the composition
// counts more than a bright sky in the upper corners, with soft highlight
// rejection, so sun discs, lamp filaments and very dark window frames
// cannot drive big changes in exposure by themselves.
half2 lmReadMeter(float2 uv){
    float3 c=tex2Dlod(_MainTex,float4(uv,0.,0.)).rgb;
    float y=max(0.,dot(c,float3(.2126,.7152,.0722)));
    float w=.28+.72*exp2(-6.4*dot(uv-.5,uv-.5));
    w*=1.-.35*smoothstep(.46,1.95,y);
    return half2(w*log2(clamp(y+.0024,.009,1.45)),w);
}
half4 Meter178(v2f_img i):SV_Target{
    float2 d=float2(.279,.152)/64.;
    half2 pair=lmReadMeter(i.uv+d)+lmReadMeter(i.uv-d);
    pair+=lmReadMeter(i.uv+float2(-d.y,d.x))+lmReadMeter(i.uv+float2(d.y,-d.x));
    return half4(pair*.25,0.,1.);
}
// 64x64 -> 8x8 -> 1x1. A bilinear lookup at each pair of texel centres
// covers a 2x2 footprint, thus the whole frame is integrated on the GPU.
half2 lmMeterMean(float2 uv){
    float2 sum=0.;
    [unroll]for(int j=0;j<4;j++){
        [unroll]for(int k=0;k<4;k++){
            float2 v=uv+(float2(k,j)*2.-3.)*abs(_MainTex_TexelSize.xy);
            sum+=tex2Dlod(_MainTex,float4(v,0.,0.)).rg;
        }
    }
    return sum*(1./16.);
}
half4 Mean178(v2f_img i):SV_Target{return half4(lmMeterMean(i.uv),0.,1.);}
half4 Shutter178(v2f_img i):SV_Target{
    float2 pair=lmMeterMean(.5);
    float meanLog=pair.x/max(.0001,pair.y);
    float stops=clamp((log2(.151)-meanLog)*.878,-.048,1.46);
    // Respect the light level authored for evening, fog, rain and night.
    stops*=(1.-.48*_LMCloud)*(1.-.53*_Dusk)*(1.-_LMNight);
    float previous=tex2Dlod(_LMShutter178,float4(.5,.5,0,0)).r;
    float alpha=_LMAdapt178>=1.?1.:1.-exp2(-_LMAdapt178*(stops<previous?5.3:3.25));
    return half4(lerp(previous,stops,alpha),0.,0.,1.);
}
half3 lmExpose178(half3 c){
    float ev=tex2Dlod(_LMShutter178,float4(.5,.5,0,0)).r;
    float y=dot(c,float3(.2126,.7152,.0722));
    float gain=(exp2(ev)-1.)*rcp(1.+1.12*max(0.,y));
    return c*(1.+gain);
}
#endif
