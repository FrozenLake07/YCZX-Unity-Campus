#ifndef LM_SKY_180
#define LM_SKY_180
// Indirect sky and bounce, in scene-linear light, exclusive of the direct disk.
// field.x = sky aperture. field.y = near-field accessibility. The existing
// daylight probe, indirectTint, indoor lighting and contact terms follow.
float _LMFlatSky180;
half3 lmSky180(half3 prior,half3 sky,float3 n,float3 light,half4 field,half shadow){
    half view=saturate(field.x*1.27);
    half side=saturate(1.-abs(n.y));
    half open=lerp(.32,1.,saturate(.22*field.y+.91*view));
    half w=(1.-_LMNight)*(1.-_LMFlatSky180);
    // The sky is a little richer away from the solar disk in clear weather.
    // A soft horizon lobe is visible on west-facing walls before sunset.
    half horizontal=dot(n.xz,light.xz);
    half sunny=1.-.91*_LMCloud;
    half rim=horizontal*sunny*(.056+.137*_Dusk);
    half3 dome=sky*lerp(half3(.913,.993,1.043),half3(1.065,1.043,.983),_LMCloud);
    dome+=rim*half3(.483,.269,.122);
    // Reflected daylight from warm pavement and grass. Snow reflects a
    // larger, cooler share. Wet pavement absorbs some of the low lobe.
    half groundSun=saturate(light.y*1.58)*sunny;
    half3 pavement=half3(.171,.159,.139)*(1.+.165*groundSun-.166*_LMWet);
    half3 lower=lerp(pavement,half3(.304,.322,.356),_LMSnow);
    lower*=lerp(half3(.87,.907,.967),half3(1.083,1.033,.961),field.z);
    half cup=saturate(.553+.485*n.y+.048*side*view);
    half3 fill=lerp(lower,dome,cup);
    // Full exposure outside, a small fraction underneath overhangs. Dark
    // cavities retain their probe colour, and shadowed corners stay dark.
    half visibility=lerp(.83,1.,max(view,saturate(shadow)));
    half gate=w*open*(.48+.44*side);
    return lerp(prior,fill*visibility,gate);
}
#endif
