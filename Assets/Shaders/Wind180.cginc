#ifndef LUMING_WIND_180
#define LUMING_WIND_180
// Two travelling gusts in world metres. A leaf on another mesh and its shadow
// have exactly the same time base. The only input from Unity is scaled time.
float2 lmWaves180(float2 rootXZ){
    return _Time.y*float2(2.13,5.21)-float2(dot(rootXZ,float2(.654,.327)),
                                               dot(rootXZ,float2(1.436,1.077)));
}
// Damped harmonic response to pressure. Coefficients are precomputed for
// zeta=.44, r=omega/w0: gain=1/length(1-r*r,2*zeta*r), lag=atan2(2*zeta*r,1-r*r).
// The x and z components are a mean flow and a variable transverse load.
float2 lmFlex180(float2 rootXZ,float seed01,float qa,float2 gain,float2 lag){
    if(qa>1.5)return 0.;
    float2 wind=sin(lmWaves180(rootXZ)-lag-float2(.043,.23)*(seed01-.5))*gain;
    float force=.48+dot(float2(.346,.192),wind);
    float crosswind=.096*wind.y-.061*wind.x;
    return float2(.89442719,.4472136)*force+float2(-.4472136,.89442719)*crosswind;
}
float2 lmWind180(float2 rootXZ,float seed01,float qa){
    return lmFlex180(rootXZ,seed01,qa,float2(1.05386,1.25746),float2(.27792,.92850));
}
float2 lmGrass180(float2 rootXZ,float seed01,float qa){
    return lmFlex180(rootXZ,seed01,qa,float2(1.03524,1.19742),float2(.21979,.66473));
}
float2 lmSprig180(float2 rootXZ,float seed01,float qa){
    return lmFlex180(rootXZ,seed01,qa,float2(1.07029,1.26035),float2(.32408,1.16103));
}
// Heavy branches oscillate around a deflected resting axis. Their allowed
// drift is strictly lateral under eaves and between tightly spaced arcades.
float lmCrown180(float3 p,float qa){
    if(qa>1.5)return 0.;
    float2 waves=sin(lmWaves180(p.xz)-float2(.65363,2.24929)-p.y*float2(.034,.25));
    return .249+dot(waves,float2(.548,.186));
}
#endif
