// Shared wrap sampler keeps the Direct3D 11 sampler budget below 16.
UNITY_DECLARE_TEX2D_NOSAMPLER(_MixBase);
UNITY_DECLARE_TEX2D_NOSAMPLER(_MixNormal);
UNITY_DECLARE_TEX2D_NOSAMPLER(_MixRough);
UNITY_DECLARE_TEX2D_NOSAMPLER(_SoilBase);
UNITY_DECLARE_TEX2D_NOSAMPLER(_SoilNormal);
UNITY_DECLARE_TEX2D_NOSAMPLER(_SoilRough);
UNITY_DECLARE_TEX2D_NOSAMPLER(_LeafBedBase);
UNITY_DECLARE_TEX2D_NOSAMPLER(_LeafBedNormal);
UNITY_DECLARE_TEX2D_NOSAMPLER(_LeafBedRough);
UNITY_DECLARE_TEX2D_NOSAMPLER(_GrainBase);
UNITY_DECLARE_TEX2D_NOSAMPLER(_GrainNormal);
UNITY_DECLARE_TEX2D_NOSAMPLER(_GrainRough);
UNITY_DECLARE_TEX2D_NOSAMPLER(_TarNormal);
UNITY_DECLARE_TEX2D_NOSAMPLER(_TarRough);
UNITY_DECLARE_TEX2D_NOSAMPLER(_MortarNormal);
UNITY_DECLARE_TEX2D_NOSAMPLER(_MortarRough);
UNITY_DECLARE_TEX2D_NOSAMPLER(_PaveNormal);
UNITY_DECLARE_TEX2D_NOSAMPLER(_PaveRough);
UNITY_DECLARE_TEX2D_NOSAMPLER(_Cliff);
UNITY_DECLARE_TEX2D_NOSAMPLER(_CliffNormal);
UNITY_DECLARE_TEX2D_NOSAMPLER(_CliffRough);
UNITY_DECLARE_TEX2D_NOSAMPLER(_Plaster);
UNITY_DECLARE_TEX2D_NOSAMPLER(_PlasterNormal);
UNITY_DECLARE_TEX2D_NOSAMPLER(_PlasterRough);
UNITY_DECLARE_TEX2D_NOSAMPLER(_Chips);
#define LM_WRAP(m,u) UNITY_SAMPLE_TEX2D_SAMPLER(m,_Grass,u)
Texture3D _DayCampus, _DayAtrium;
SamplerState lm_linear_clamp_sampler;
float _BounceReady;
half4 daylightGrid(float3 p,float3 n){
    float3 q=p.xzy;
    float3 coarse=(q+float3(174,307,2)+n.xzy*.68)/float3(464,464,34);
    if(_BounceReady<.5||any(coarse<0)||any(coarse>1))return half4(1,.89,.50,0);
    half4 sky=_DayCampus.SampleLevel(lm_linear_clamp_sampler,coarse,0);
    float3 margin=float3(68.-abs(q.x),60.-abs(q.y+4),13.-abs(q.z-12));
    float weight=saturate(min(margin.x,min(margin.y,margin.z))*.68);
    if(weight>0&&_LMQuality>.5){
       float3 fine=(q+float3(68.,64.,1.)+n.xzy*.223)/float3(136,120,26);
       sky=lerp(sky,_DayAtrium.SampleLevel(lm_linear_clamp_sampler,fine,0),weight);
    }
    return sky;
}
float3 relief(float3 n,float2 delta){
    float3 axis=abs(n);
    float3 bump=axis.y>max(axis.x,axis.z)?float3(delta.x,0,delta.y):(axis.x>axis.z?float3(0,delta.y,delta.x):float3(delta,0));
    return normalize(n+bump-n*dot(bump,n));
}
// A GGX lobe with height-correlated Smith masking. Intensity is calibrated to a diffuse white card.
half3 highlight(half3 n,half3 l,half3 v,half rough,half3 f0){
    half nl=saturate(dot(n,l));
    half nv=saturate(dot(n,v));
    half3 h=normalize(l+v);
    half nh=saturate(dot(n,h));
    float a=rough*rough;
    float a2=a*a;
    float k=nh*nh*(a2-1.)+1.;
    float d=a2/max(k*k,.000008);
    float mask=.50/max(.007,nl*sqrt(nv*nv*(1.-a2)+a2)+nv*sqrt(nl*nl*(1.-a2)+a2));
    half f=pow(1.-saturate(dot(v,h)),5.);
    return min(3.2,(f0+(1.-f0)*f)*mask*d*nl);
}
half3 indirectTint(half4 field,half up){
    half aperture=sqrt(saturate(field.x));
    half ambient=lerp(.448,1.016,aperture)*lerp(.42,1.055,smoothstep(.04,.88,field.y));
    half taint=field.z-.5;
    half3 bounce=half3(1.+taint*.233,1.-taint*.046,1.-taint*.418);
    return ambient*bounce*lerp(half3(1.12,1.015,.937),half3(.931,.992,1.042),aperture);
}
