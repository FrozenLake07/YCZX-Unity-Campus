#ifndef LUMING_MANTLE_180
#define LUMING_MANTLE_180
#include "Wind180.cginc"
// The fine leaves, welded twigs and cut bed all move in the same frame.
// Use undeformed metric positions: the back edge joins the lettered wall.
bool lmSouthBed180(float3 p){
    return abs(p.x)>8.58 && abs(p.x)<37.19 && p.z> -292.519 && p.z< -282.245 &&
           p.y>-.37 && p.y<1.012;
}
float3 lmMantle180(float3 p,float qa,float wet,float snow){
    float h=saturate((p.y+.085)*2.02);
    float w=h*(1.45-.45*h);
    float swell=sin(dot(p,float3(3.27,.82,1.64)));
    float lobe=sin(dot(p,float3(-2.93,1.08,6.37)));
    float2 air=lmSprig180(p.xz,.5,qa)*(1.-.17*wet-.39*snow);
    float2 push=w*(.019*air+.012*lobe*float2(.89442719,.4472136));
    return float3(push.x,w*(.023*swell+.011*lobe-.005*dot(air,air)),push.y);
}
#endif
