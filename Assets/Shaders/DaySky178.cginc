#ifndef LM_SKY_CAMPUS178
#define LM_SKY_CAMPUS178
// Retain the measured layers, cloud motion and sun. Recover the clear
// portion of the summer sky before the highlight shoulder of the camera.
// All terms are linear, and shared by water, exterior glass and sky rays.
half3 lmDay178(float3 d){
    half3 sky=SkyLight(d);
    half air=(1.-smoothstep(.13,.72,_LMCloud))*(1.-smoothstep(.12,.72,_LMMist));
    air*=saturate(1.-max(_After.x,max(_Dusk*1.24,_LMNight*1.8)));
    half up=smoothstep(.012,.428,d.y);
    half blue=(sky.b-sky.r)/max(.031,sky.b);
    half clear=smoothstep(.075,.43,blue);
    half thin=smoothstep(.137,.575,d.y);
    // Keep dense white flecks and their shaded rims near neutral. Warm
    // horizon light still scatters into the lower few degrees of the sky.
    half hue=air*up*(.177+.823*clear);
    half3 depth=lerp(half3(.612,.861,1.18),half3(.424,.746,1.29),thin);
    half3 film=sky*depth+half3(.006,.021,.083)*clear;
    return lerp(sky,film,hue);
}
#define SkyLight lmDay178
#endif
