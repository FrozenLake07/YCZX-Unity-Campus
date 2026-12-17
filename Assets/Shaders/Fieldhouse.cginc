#ifndef LUMING_FIELDHOUSE
#define LUMING_FIELDHOUSE

// Virtual images of the 6 x 6 pendant lights. The plate is at 17.339 m,
// spacing from the original hangers. Broad footprints conserve peak energy
// as the reflection recedes from the viewer. This is local to the court.
half lmRoofLobe(float3 p,float3 dir,float broadening)
{
    float2 hit=p.xz+(17.339-p.y)*dir.xz/max(.055,dir.y);
    float2 spacing=float2(5.896,7.92);
    float2 index=clamp(round((hit-float2(88.779,-212.297))/spacing),0.,5.);
    float2 offset=hit-(float2(88.779,-212.297)+index*spacing);
    float3 proj=float3(offset.x,0.,offset.y);
    float slant=dot(dir,proj);
    float r2=max(0.,dot(proj,proj)-slant*slant);
    float radius=.265+broadening*(17.339-p.y)/max(.12,dir.y);
    return smoothstep(.18,.51,dir.y)*exp2(-1.47*r2/(radius*radius))*.64/(radius*radius+.29);
}

half lmDoorGlint(float3 p,float3 dir,float spread)
{
    // Glazed return behind the southern gallery. Clip the reflected light
    // to its two real openings and the 2.508 m door head.
    float d=(-207.26-p.z)/min(-.08,dir.z);
    float2 q=p.xy+d*dir.xy;
    float dx=abs(abs(q.x-105.)-6.54);
    float blur=.12+spread*d;
    float aperture=(1.-smoothstep(1.07-blur,1.07+blur,dx))
                   *(1.-smoothstep(6.68-blur,6.68+blur,q.y));
    return aperture*smoothstep(.13,.55,-dir.z)*smoothstep(4.15,4.37,q.y)/(1.+blur*.86);
}
half3 lmHallFinish(float3 p,half3 n,half3 micro,half3 v,half rough,half3 light,int k)
{
    float3 ray=reflect(-v,normalize(lerp(n,micro,.36)));
    half edge=pow(1.-saturate(dot(v,n)),4.);
    if(k==180){
        // Rounded moulded plastic seat pans and backs, with a weak rim.
        half lamps=lmRoofLobe(p,ray,.091);
        return light*.93+half3(.94,.961,1.)*(.074*lamps+.019*edge);
    }
    half3 glossy=light*half3(.674,.635,.561);
    if(n.y<.96)return glossy;
    half bulbs=lmRoofLobe(p,ray,.034+.044*rough);
    half portal=lmDoorGlint(p,ray,.039+.026*rough);
    half film=.063+.405*edge;
    glossy+=half3(.903,.939,1.)*film*portal*(.57-.43*_LMNight);
    glossy+=half3(1.,.957,.868)*.13*bulbs;
    return glossy;
}
#endif
