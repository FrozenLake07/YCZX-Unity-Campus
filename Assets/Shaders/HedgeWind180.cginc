#ifndef LM_HEDGE_WIND_180
#define LM_HEDGE_WIND_180
#include "Mantle180.cginc"

// Shared by Surfaces' visible and shadow vertices. Only tag 36 uses
// Boxwood's object-space branch pivot. 208 is baked in campus coordinates.
void lmHedge180(inout float4 vertex,inout float4 color,float4 arc){
    float id=color.a*255.;
    // Rounded leaves embedded in mixed hardscape share the ordinary
    // foliage response. Only the four elastic grades are mobile. Decode
    // before interpolation, including on meshes also containing railings.
    UNITY_BRANCH if(id>211.5 && id<215.5){
        color.a=10./255.;
        float h=saturate((id-212.)*(1./3.));
        float3 base=mul(unity_ObjectToWorld,vertex).xyz;
        float2 site=base.xz;
        float nearWeight=1.-smoothstep(26.,42.,distance(base,_WorldSpaceCameraPos));
        float2 wave=lmSprig180(site,.61,_LMTest17);
        float load=h*h*nearWeight*(1.-.2*_LMWet-.46*_LMSnow);
        float reach=base.y>1.1?.0092:site.y< -280.?.0043:.0079;
        float2 offset=wave*(reach*load);
        float3 bend=float3(offset.x,-.094*dot(wave,offset),offset.y);
        vertex.xyz+=mul((float3x3)unity_WorldToObject,bend);
    }else if(abs(id-36.)<.45){
        float3 bed=unity_ObjectToWorld._m03_m13_m23;
        float reach=_LMQuality>1.5?23.:12.;
        float retreat=smoothstep(reach-5.,reach,distance(bed,_WorldSpaceCameraPos));
        float3 pivot=float3(arc.xy,-.021);
        float3 root=mul(unity_ObjectToWorld,float4(pivot,1.)).xyz;
        float3 arm=mul((float3x3)unity_ObjectToWorld,vertex.xyz-pivot);
        float seed=frac(dot(arc.xy,float2(9.143,6.718))+.731);
        float2 air=lmSprig180(root.xz,seed,_LMTest17)*(1.-.17*_LMWet-.39*_LMSnow);
        // The joint takes 31% of the bending load. A small additional
        // rotation follows the midrib and raises opposite tips differently.
        float blade=arc.w*arc.w;
        float2 swing=air*(.014*arc.z+.005*blade);
        float droop=-dot(air,arm.xz)*(.052*arc.z+.085*blade);
        float3 shift=float3(swing.x,droop,swing.y);
        vertex.xyz+=mul((float3x3)unity_WorldToObject,shift);
        // Collapse to the actual buried pivot, also at exposed strip ends.
        vertex.xyz=lerp(vertex.xyz,pivot,retreat);
    }else if(abs(id-208.)<.45 || abs(id-12.)<.45){
        float3 p=mul(unity_ObjectToWorld,vertex).xyz;
        if(lmSouthBed180(p)){
            vertex.xyz+=mul((float3x3)unity_WorldToObject,lmMantle180(p,_LMTest17,_LMWet,_LMSnow));
            return;
        }
        if(id<207.)return;
        bool south=p.z< -282.245 && p.z> -292.519 && abs(p.x)>8.58 && p.y<1.012 &&
               (abs(p.x)<37.19 || (abs(p.x)>37.3 && abs(p.z+290.117)<.87 && p.y<.321));
        bool ding=abs(p.x)<4.29 && abs(p.z+174.39)<2.934 && p.y<.62;
        if(south||ding){
            // Lower stems sheltered by the curb. Continuous spatial phase
            // keeps shared vertices together on these older welded shoots.
            float edge=abs(p.x)>37.3?-.29:ding?-.03:.135;
            float crown=ding?.46:abs(p.x)>37.3?.19:p.z< -284.59?.49:.89;
            float weight=smoothstep(edge,crown,p.y);
            float2 air=lmSprig180(p.xz,.42,_LMTest17)*(1.-.17*_LMWet-.39*_LMSnow);
            float2 bend=air*(.014*weight*weight);
            vertex.xyz+=mul((float3x3)unity_WorldToObject,float3(bend.x,-.19*dot(air,bend),bend.y));
        }
    }
}
#endif
