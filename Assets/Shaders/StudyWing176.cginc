#ifndef LM_READING_COURT_1710
#define LM_READING_COURT_1710
Texture2D _LMReadingCourt;
#endif
// Clamp to the last texel centre before scaling. This is the original
// clamp behaviour at the shared edge, even for probes outside the wing.
float4 lmReadingSample1710(float2 uv){
    uv.x=clamp(uv.x,.5/1024.,1023.5/1024.)*(1024./2560.);
    return _LMReadingCourt.SampleLevel(lm_linear_clamp_sampler,uv,0);
}
// 8 x 8 atlas of 128 x 256 probes at 5cm height intervals. Sample
// into the air on the visible side of the surface.
half lmReadingProbe(float2 xy,float h,half3 dir){
    float2 ab=(xy+dir.xz*.096+float2(3.5,5.30))/float2(8.,16.);
    ab=clamp(ab,float2(.5/128.,.5/256.),float2(1.-.5/128.,1.-.5/256.));
    float j=clamp((h+dir.y*.081)*20.-.5,0.,62.999);
    float z=floor(j);
    float2 i0=float2(frac(z*.125),floor(z*.125)*.125);
    float2 i1=float2(frac((z+1.)*.125),floor((z+1.)*.125)*.125);
    half front=lmReadingSample1710(i0+ab*.125).a;
    half nextSlice=lmReadingSample1710(i1+ab*.125).a;
    return lerp(front,nextSlice,frac(j));
}
// East diagonal bay. Local glare and indirect light follow the actual
// suspended slots and the glazed end. All distances are in metres.
half3 lmReadingRoom(float3 p,half3 n,half3 v,half3 b,int k,half3 radiance,half rough,half contact){
    float h=p.y-12.164;
    float2 q=lmStudyPlan(p);
    if(q.y< -8.22 || q.y>10.20 || q.x< -3.361 || q.x>7.197 || h<-.012 || h>2.943)return radiance;
    bool lobby=q.x>4.216 || q.y< -5.;
    float2 normal=lmStudyAxes(n.xz);
    half up=saturate(n.y);
    half day=(1.-_LMNight)*(1.-.467*_LMCloud);
    half window=smoothstep(1.36,10.,q.y);
    half nearWall=1.-smoothstep(.002,.43,h);
    half farSides=min(q.x+3.219,(lobby?7.13:4.12)-q.x);
    half sideLight=.71+.29*smoothstep(.016,1.09,farSides);
    half sideAO=1.-smoothstep(.003,.33,farSides);
    half lateral=1.-smoothstep(.019,.35,min(abs(q.y+4.9),abs(q.x-4.12)));
    half join=lerp(nearWall,max(sideAO,lateral),up);
    half zenith=.537+.366*up-.234*saturate(-n.y);
    // The grid of shallow fixtures casts a broad lobe over polished oak.
    half ax=min(abs(q.x+1.2545),abs(q.x-2.204));
    half az=abs(frac((q.y-1.285)/2.058+.5)-.5);
    half soft=lobby?.89:1.-.036*ax-.136*az;
    half nearTop=1.-smoothstep(.008,.26,abs(2.795-h));
    half3 fill=half3(.844,.878,.956)*(zenith*sideLight*soft)*(.91+.09*_LMLit);
    fill+=half3(.103,.147,.237)*window*(day+.15)*saturate(1.+normal.y);
    fill+=half3(.103,.096,.087)*(.82+.18*day);
    fill*=1.-.33*contact-.214*join;
    fill*=1.-.26*nearTop;
    radiance=radiance*half3(.42,.437,.48)+b*fill*(lobby?1.35:1.12);
    float3 r=reflect(-v,n);
    float2 view=lmStudyAxes(r.xz);
    float travel=(2.785-h)/max(.15,r.y);
    float2 hit=q+view*travel;
    half slotX=min(abs(hit.x+1.2545),abs(hit.x-2.204));
    half slotY=2.058*abs(frac((hit.y-1.285)/2.058+.5)-.5);
    float2 axis=max(float2(0.,0.),float2(slotX-.716,slotY-.034));
    float blur=clamp(rough*rough*(travel+.85),.073,1.572);
    half lobe=exp2(-1.65*dot(axis,axis)/(blur*blur))*smoothstep(.1,.47,r.y);
    half clipLamp=(1.-smoothstep(9.8,10.14,hit.y))*smoothstep(-4.96,-4.31,hit.y);
    half fres=pow(1.-saturate(dot(n,v)),3.3);
    half oak=k==247?1.:k==248?.43:.23;
    radiance+=half3(.957,.982,1.)*(.043+.106*fres)*lobe*clipLamp*oak;
    float dist=(9.93-q.y)/max(.091,view.y);
    float2 win=float2(q.x+dist*view.x,h+r.y*dist);
    half slab=smoothstep(-.45,1.16,win.y)*(1.-smoothstep(2.12,3.38,win.y));
    half band=1.-smoothstep(2.88,5.07,abs(win.x-.36));
    radiance+=half3(.016,.022,.032)*day*(.29+1.69*fres)*slab*band*smoothstep(.075,.39,view.y);
    if(k==9 && h<.021 && up>.96){
        float2 u=abs(frac(q/1.206+.5)-.5);
        half fine=LM_WRAP(_Chips,q*.845).r-.501;
        half2 noise=LM_ROUGH(5,q*.632).rg-.49;
        half joint=1.-smoothstep(.00021,.0034+.72*fwidth(q.x),min(u.x,u.y));
        radiance*=half3(.87,.891,.911)*(.982+fine*.684+.392*noise.x-.122*joint);
        radiance+=.026*day*slab*band*smoothstep(.15,.71,view.y);
    }
    if(!lobby){
        // Match lamp intensity to the clear sealed oak. Nighttime camera
        // exposure already compensates for the change in ambient light.
        half desk=k==247?1.:0.;
        half shelf=(k==245 || k==246)?1.:0.;
        half screen=(k==6 || k==224) && b.g<.043?1.:0.;
        half lightOff=1.074-.296*_LMNight;
        half wood=1.-.215*shelf-desk*(.234+.018*up);
        wood*=1.+desk*(.038+.412*day)+shelf*(.161+.439*day);
        half fabric=k==248?1.:0.;
        wood*=1.+.326*fabric;
        half room=lerp(.946,1.,up);
        half below=(1.-smoothstep(.32,.742,h))*smoothstep(.008,.22,h);
        half grain=.0;
        half contactMask=0.;
        if(_LMEdgesReady>.5){
            half3 gate=lmReadingSample1710((q+float2(3.5,5.3))/float2(8.,16.)).rgb;
            grain=lmReadingProbe(q,h,float3(normal.x,n.y,normal.y));
            half match=1.-smoothstep(.007,.036,abs(h-1.512*gate.b));
            contactMask=(h<.013?gate.r:gate.g*match)*up;
            // Only the wood represents the .75m chart. Loose paper, caulk
            // and tablets above it must never receive their own shadow.
            if(abs(h-.750)<.052 && (k!=247 || abs(h-.75)>.0023))contactMask=0.;
            if(h>.75 && k==224)contactMask*=.18;
            // Fade where the raised solid wall of the lobby meets the sill.
            half span=smoothstep(.03,.32,min(q.x+3.5,4.5-q.x));
            grain*=span;
        }
        half floorAO=k==9 && h<.021 && up>.96?1.:0.;
        half shade=lerp(.146,.203,up);
        grain=max(0.,grain-shade);
        half occ=exp2(-grain*(1.330+1.01*below)-contactMask*lerp(1.442,2.89,floorAO));
        half under=saturate(-n.y);
        radiance*=lerp(half3(1.,1.,1.),half3(.776,.769,.768),floorAO);
        radiance*=max(.053,wood*lightOff*room*occ*(1.-.39*below)*(1.-.29*under));
        if(k==247){
            half falloff=1.-smoothstep(.665,.754,h);
            radiance*=half3(.981,.98,.917)*(1.-.39*falloff);
            half rim=1.-smoothstep(.633,.749,h);
            half skyWash=day*(1.-rim);
            radiance*=1.-skyWash*lerp(half3(.031,.059,.137),half3(.133,.17,.229),up);
            // Soft horizon bounce from the two rows of luminaires.
            half lip=1.-smoothstep(.002,.009,abs(h-1.034));
            radiance+=half3(.067,.061,.043)*lip;
        }
        if(k==245 || k==246){
            half bay=smoothstep(.052,.527,q.x-2.86);
            half facing=saturate(-normal.x);
            half strip=1.-smoothstep(.017,.199,abs(frac((h-.172)/.312+.5)-.5));
            radiance+=b*bay*facing*half3(.281,.257,.219)*(.86+.199*strip);
        }
        if((k==224 && b.g>.37) || (k>=216 && k<=218)){
            radiance*=1.063;
        }
        if(h>2.598 && k!=245 && k!=246){
            radiance*=half3(1.33,1.288,1.193);
        }
        if(screen>.5)radiance*=.522;
    }
    return radiance;
}

