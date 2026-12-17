#ifndef LUMING_ROCK_PINE_178
#define LUMING_ROCK_PINE_178
// P16, the four sculpted pines beside the pavilion only. Identical
// botanical channels to the original mature-bark asset in LMPines.
// All three borrow the existing wrap sampler. No additional sampler state.
UNITY_DECLARE_TEX2D_NOSAMPLER(_LMPineBark);
UNITY_DECLARE_TEX2D_NOSAMPLER(_LMPineBarkN);
UNITY_DECLARE_TEX2D_NOSAMPLER(_LMPineBarkR);
float _LMPinesReady;

float3 lmPineMetric(float3 p){
    // Position-based registration across all branches. Horizontal scale
    // 0.73 m and vertical scale 1.04 m are material-fit estimates.
    return p*float3(1./.73,1./1.04,1./.73);
}
float3 lmPineWeights(float3 n){
    float3 w=n*n;w*=w;
    return w/max(.001,dot(w,float3(1.,1.,1.)));
}
float3 lmPineChecker(float2 q){
    float h=frac(dot(floor(q),float2(.5,.5)))*2.;
    float3 col=lerp(float3(.046,.067,.096),float3(.502,.585,.733),h);
    col.rg+=.214*frac(q);
    return col;
}
half3 lmPineCheck(float3 p,float3 n){
    float3 q=lmPineMetric(p),w=lmPineWeights(n);
    return w.x*lmPineChecker(q.zy)+w.y*lmPineChecker(q.xz)+w.z*lmPineChecker(q.xy);
}
void lmPineLayer(float2 uv,out half3 pigment,out float2 dn,out half rough){
    pigment=LM_WRAP(_LMPineBark,uv).rgb;
    float3 d=2.*LM_WRAP(_LMPineBarkN,uv).xyz-1.;
    dn=d.xy/max(.42,d.z);
    rough=LM_WRAP(_LMPineBarkR,uv).r;
}
void lmPineBark(float3 p,float3 n,inout half3 colour,out half rough,out half2 slope){
    // Seven IEC keys encode the dark plates, older scales, lateral wood and buds.
    // Reduce discontinuities in plate colours, retain all branch and bud hues.
    rough=.797;slope=0.;
    if(_LMPinesReady<.5)return;
    float3 q=lmPineMetric(p),w=lmPineWeights(n);
    half3 cx,cy,cz;float2 nx,ny,nz;half rx,ry,rz;
    lmPineLayer(q.zy,cx,nx,rx);
    lmPineLayer(q.xz,cy,ny,ry);
    lmPineLayer(q.xy,cz,nz,rz);
    half3 map=w.x*cx+w.y*cy+w.z*cz;
    // Divide by the measured linear mean, retaining the calibrated tint.
    half3 detail=clamp(map/half3(.0502355,.0402103,.0320928),.27,2.09);
    half bud=smoothstep(.119,.254,colour.r);
    colour=lerp(half3(.096,.067,.042),colour,.46+.54*bud);
    colour*=lerp(half3(1.,1.,1.),detail,.845-.52*bud);
    rough=clamp(dot(w,float3(rx,ry,rz))+.031-.103*bud,.54,.96);
    // Re-express the blended perturbation in the dominant projection used by
    // the shared lighting pass. The discarded component is parallel to n.
    float3 bump=w.x*float3(0.,nx.y,nx.x)+w.y*float3(ny.x,0.,ny.y)+w.z*float3(nz,0.);
    bump*=.664-.353*bud;
    float3 a=abs(n);
    if(a.y>max(a.x,a.z)+.004)slope=bump.xz-n.xz*(bump.y/n.y);
    else if(a.x>a.z+.006)slope=bump.zy-n.zy*(bump.x/n.x);
    else slope=bump.xy-n.xy*(bump.z/n.z);
}
#endif
