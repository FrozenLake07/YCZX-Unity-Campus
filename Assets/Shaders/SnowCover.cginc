#ifndef LUMING_SNOW_COVER
#define LUMING_SNOW_COVER
// R8 holds a three-metre inward distance to the edge of the exported drive.
// Markings occupy the same level as the tarmac and share the slush contour.
Texture2D _LMRoadEdge;

// Continuous, world-locked granular relief along the path of the snowplough.
// yz contain the gradient of the same height field used by the slush mask.
float3 lmCrust(float2 p,float pixel)
{
    float2 ij=floor(p);
    float2 uv=frac(p);
    float4 h=frac((dot(ij,float2(.05631,.09137))+float4(0.,.05631,.09137,.14768)));
    h=frac(h*(h+37.17)*(h+9.39));
    float2 u=uv*uv*(3.-2.*uv);
    float2 v=6.*uv*(1.-uv);
    float2 row=lerp(h.xz,h.yw,u.x);
    float2 gradient=v*float2(lerp(h.y-h.x,h.w-h.z,u.y),row.y-row.x);
    return (1.-smoothstep(.34,1.38,pixel))*float3(lerp(row.x,row.y,u.y)-.5,gradient);
}

void lmSnowCover(float3 p, float3 n, float3 v, float2 map, int kind, float exposure,
                 inout half3 pigment, inout half rough, inout float3 micro, inout half3 bounce)
{
    float deposit=smoothstep(.48,.94,n.y)*exposure;
    if(deposit<.001)return;
    float2 ground=p.xz;
    float footprint=max(length(ddx(ground)),length(ddy(ground)));
    // Use continuous mineral relief at three physical scales. The surface
    // maps are mip-filtered so a film camera doesn't produce sparkling dots.
    float2 rotated=float2(.863*ground.x+.505*ground.y,.863*ground.y-.505*ground.x);
    float fine=LM_WRAP(_Chips,rotated*.764).r-.508;
    float clump=LM_WRAP(_TarRough,ground*.435+float2(.17,.36)).r-.77;
    float drift=LM_WRAP(_MortarRough,rotated*.129+.31).r-.768;
    float grain=clamp(1.32*fine+1.89*clump+1.44*drift,-.66,.66);
    float edge=_LMRoadEdge.SampleLevel(lm_linear_clamp_sampler,map,0).r;
    bool road=kind==2 || kind==41 || (kind==0 && abs(p.y+.420)<.0002 && edge>0.);
    bool path=kind==3 || (kind>=20 && kind<=28);
    float cover=path?.915+.112*grain:.924+.084*grain;
    float wet=0.;
    float2 crustNormal=0.;
    float shadow=0.;
    if(road) {
        float shoulder=edge*3.;
        // Snow ploughed towards the kerb has a ragged edge. Graded shoulders
        // leave both wheel paths and most line paint visible.
        float3 chips=lmCrust(ground*41.3,footprint*41.3);
        float3 lumps=lmCrust(ground*14.1,footprint*14.1);
        float3 mounds=lmCrust(ground*4.72,footprint*4.72);
        float3 trail=lmCrust(ground*.941,footprint*.941);
        float apron=1.-smoothstep(.26,1.02,shoulder);
        float edgeThaw=smoothstep(.06,.45,shoulder);
        float clods=.55*chips.x+.72*lumps.x+.53*mounds.x;
        float ridge=.464+.08*sin(rotated.x*.81+drift*7.)+.266*grain+.235*trail.x+.127*mounds.x;
        float bank=1.-smoothstep(ridge-.086,ridge+.085,shoulder-.193*clods);
        float scraps=smoothstep(.159,.386,.425*grain+clods+.066*sin(shoulder*34.+drift*8.));
        cover=saturate(bank*(.867+.17*grain+.618*clods*edgeThaw)+scraps*(.013+.775*apron));
        crustNormal=apron*(.34*chips.yz+.46*lumps.yz+.197*mounds.yz);
        shadow=apron*saturate(-1.4*clods+.05);
        wet=deposit*(1.-cover)*.87;
    } else if(path) {
        float wear=1.-smoothstep(-.52,-.105,grain+.19*sin(rotated.y*1.82+drift*5.));
        cover=saturate(cover-.44*wear);
        wet=deposit*(1.-cover)*.61;
    }
    float snow=saturate(cover*deposit);
    half3 powder=half3(.851,.873,.893)*clamp(1.+.23*grain+.16*fine,.74,1.08);
    powder*=1.-.47*shadow;
    pigment=lerp(pigment*(1.-.49*wet),powder,snow);
    rough=lerp(lerp(rough,.308+.19*grain,wet),.871+.052*grain,snow);
    if(_LMTest17!=9.){
        float2 ridge=LM_WRAP(_PlasterNormal,ground*.732).rg-.5;
        float2 grainNormal=LM_WRAP(_TarNormal,ground*1.38).rg-.5;
        float2 slope=.23*ridge+lerp(.069,.24,road?1.:0.)*grainNormal+crustNormal;
        micro=normalize(lerp(micro,n+float3(slope.x,0.,slope.y),snow));
    }
    half fresnel=.019+.18*pow(1.-saturate(dot(n,v)),4.);
    bounce+=hazeTint()*wet*fresnel*(1.-.93*_LMNight);
}
#endif
