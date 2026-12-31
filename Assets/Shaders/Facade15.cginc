// LMGlass contains only the static campus, with an alpha of zero for sky.
// Sample the live sky in the true reflection vector; box projection applies
// only to buildings and trees. Coordinates are Unity world metres.
#ifndef LM_FACADE_15
#define LM_FACADE_15
Texture2DArray _LMGlass;
float _LMGlassReady;

float lmPanelNoise(float2 cell){
    float3 q=frac(cell.xyx*float3(.1031,.1173,.1319));
    q+=dot(q,q.yzx+24.79);
    return frac((q.x+q.y)*q.z);
}
float3 lmPaneNormal(float3 p,float3 n,float dist){
    // A few milliradians of roller wave. The axis remains fixed per surface.
    float3 tangent=float3(-n.z,0,n.x);
    float u=dot(p,tangent);
    float2 bow=sin(float2(3.72*u+.23*p.y,2.96*p.y+.46*u));
    float w=.0034*(1.-smoothstep(35.,88.,dist))*(1.-abs(n.y));
    return normalize(n+w*(tangent*bow.x+float3(0,bow.y,0)));
}

#ifdef LM_LAKE_WALL
float _LMGlassSlices;
// The forward axis of the three lake probes points west.
// Daylight.cs sets U to repeat and V to clamp for this paired sampler.
SamplerState sampler_LMGlass;
bool lmLakePane(float3 p,float3 n){
    float planeX=78.36168-(p.y-4.293)*.129;
    return n.x<-.97 && abs(n.z)<.08 && abs(p.x-planeX)<.026 &&
           p.y>4.271 && p.y<15.55 && abs(p.z+192.)<18.468;
}
half4 lmLakeSample(float3 hit,float station,float mip){
    float3 d=normalize(hit-float3(73.,8.75,-204.30+station*12.30));
    // A matched non-linear probe. The edge wraps at +X, behind
    // the hall. The high-density centre is -X, along the opposite bank.
    float2 a=float2(atan2(-d.z,-d.x)*.318309886,
                    asin(clamp(d.y,-.99999,.99999))*.636619772);
    const float2 k179=float2(1.18,2.16);
    float2 uv=.5+.5*a*((1.+k179)/(1.+k179*abs(a)));
    return _LMGlass.SampleLevel(sampler_LMGlass,float3(uv,11.+station),mip);
}
half3 lmLakeReflection(float3 p,float3 r,float dist,out half outer,out half clearSky){
    outer=1.;
    // A single reflected lake ray is baked for these three probes. An open
    // sky texel below the horizon therefore uses the upward sky direction.
    half3 sky=SkyLight(float3(r.x,abs(r.y),r.z));
    half skyAmount=smoothstep(-.19,.07,r.y);
    half3 shore=half3(.068,.113,.117)*(1.-.91*_LMNight);
    half3 result=lerp(shore,sky,skyAmount);
    clearSky=skyAmount;
    UNITY_BRANCH if(_LMGlassReady>.5 && _LMGlassSlices>=14. && _LMQuality>.5 && dist<167.){
        // Reproject to the opposite bank, side banks, or the lake level,
        // whichever is hit first. Probe selection depends on the pane alone.
        float west=(p.x-25.)/max(.001,-r.x);
        float side=(r.z<0.?p.z+239.:-145.-p.z)/max(.001,abs(r.z));
        float water=(p.y+.322)/max(.001,-r.y);
        float3 hit=p+r*min(min(west,side),water);
        float u=clamp((p.z+204.30)/12.30,0.,2.);
        float first=min(1.,floor(u));
        float blend=smoothstep(.12,.88,u-first);
        float mip=clamp(log2(max(1.,dist*.0235)),.061,2.54)+.39*_LMWet;
        half4 a=lmLakeSample(hit,first,mip);
        half4 b=lmLakeSample(hit,first+1.,mip);
        half4 atlas=lerp(a,b,blend);
        half3 c=atlas.rgb;
        half leaf=smoothstep(.014,.059,c.g-max(c.r,c.b)*1.13);
        c=foliage(c,.37,leaf);
        c*=lerp(half3(1.,1.,1.),half3(1.21,.764,.527),_Dusk);
        c=lerp(c,c*.74+.034*atlas.a,_LMCloud);
        c*=lerp(half3(1.,1.,1.),half3(.058,.094,.139),_LMNight);
        c+=atlas.a*half3(.005,.003,.002)*_LMLit;
        half visibility=(1.-smoothstep(114.,167.,dist))*(1.-.61*_LMMist);
        clearSky=lerp(skyAmount,(1.-atlas.a)*smoothstep(-.018,.022,r.y),visibility);
        result=lerp(result,c+(1.-atlas.a)*sky,visibility);
    }
    return result;
}
#endif

half3 lmReflection(float3 p,float3 n,float3 r,float dist,out half outer,out half clearSky){
    half3 sky=SkyLight(r);
    half3 ground=lerp(half3(.089,.113,.094),half3(.28,.31,.337),_LMSnow);
    ground*=1.-.917*_LMNight;
    half skyMask=smoothstep(-.137,.104,r.y);
    half3 fallback=lerp(ground,sky,skyMask);
    clearSky=skyMask;
    outer=.42;
    int index=-1;
    float3 centre=float3(0,6,0);
    float3 boxLo=float3(-60,-.4,-42),boxHi=float3(60,42,-6);
    // Choose by pane, never by player position, to avoid flashes at a door.
    if(abs(p.x)<63. && p.z>2.506 && p.z<40.){
        boxLo.z=6.;boxHi.z=36.;
        centre.z=21.;
        if(p.x< -19.86){index=0;centre.x=-35.;boxLo.x=-55.;boxHi.x=-20.;}
        else if(p.x<16.86){index=1;centre.x=-2.;boxLo.x=-20.;boxHi.x=17.;}
        else{index=2;centre.x=35.;boxLo.x=17.;boxHi.x=61.;}
    }else if(abs(p.x)<63. && p.z> -44. && p.z< -2.506){
        index=p.x<0.?3:4;
        centre=float3(p.x<0.?-28.:27.,6.,-23.);
    }else if(abs(p.x)<73. && p.z> -130. && p.z< -54.){
        index=5;centre=float3(0,6,-85);
        boxLo=float3(-34,-.4,-164);boxHi=float3(53,50,-60);
    }else if(abs(p.x)<64. && p.z>44. && p.z<50.){
        index=6;centre=float3(0,6,57);
        boxLo=float3(-71,-.4,48);boxHi=float3(74,42,71);
    }else if(p.x< -125. && p.x> -168. && abs(p.z+154.)<21.){
        index=7;centre=float3(-145,4,-154);
        boxLo=float3(-180,-.4,-180);boxHi=float3(-117,42,-127);
    }
    // Additional 17.7 panes use the same indexed geometry as the doors and
    // the same seasonal light as other probes. Positions are fixed to glass.
    UNITY_BRANCH if(index<0 && _LMGlassSlices>=22. && abs(n.y)<.90){
        // Arts centre, east entry
        if(abs(p.x+30.502)<.365 && abs(p.z+255.60)<4.27 && p.y<8.014){
            index=14;centre=float3(-29.403,1.710,-255.630);
            boxLo=float3(-30.800,-0.460,-261.600);boxHi=float3(-21.110,6.710,-249.430);
        }
        // South gate, entrance office
        else if(abs(p.z+282.14)<.24 && p.x>2.64 && p.x<12.31 && p.y<3.08){
            index=15;centre=float3(7.040,1.720,-283.430);
            boxLo=float3(1.850,-0.430,-293.100);boxHi=float3(12.400,6.000,-282.000);
        }
        // Sports hall, upper south entrance
        else if(p.z> -218. && p.z< -213.35 && p.x>84. && p.x<126. && p.y>3.27){
            index=16;centre=float3(105.000,6.520,-216.870);
            boxLo=float3(88.000,-0.480,-231.200);boxHi=float3(122.000,18.000,-214.500);
        }
        // Sports hall, north doors
        else if(p.z> -165. && p.z< -162.62 && p.x>84. && p.x<126. && p.y<5.32){
            index=17;centre=float3(108.000,2.290,-161.930);
            boxLo=float3(83.000,-0.480,-164.500);boxHi=float3(129.000,12.280,-148.160);
        }
        // Road-facing south wing
        else if(abs(p.z+262.565)<.23 && p.x< -36. && p.x> -113.){
            index=18;centre=float3(-61.000,4.260,-265.320);
            boxLo=float3(-114.000,-0.460,-280.000);boxHi=float3(-28.000,15.000,-261.570);
        }
        // West row, plane-tree walk
        else if(abs(p.z+166.13)<.24 && p.x> -91.4 && p.x< -45.0){
            index=19;centre=float3(-65.608,4.940,-164.690);
            boxLo=float3(-91.300,-0.460,-166.200);boxHi=float3(-43.600,20.600,-159.480);
        }
        // West wing, east-facing bays
        else if(abs(p.x+36.85)<.254 && p.z> -215. && p.z< -184.){
            index=20;centre=float3(-34.130,4.850,-199.430);
            boxLo=float3(-37.000,-0.460,-215.000);boxHi=float3(-21.100,19.600,-182.800);
        }
        // West block, courtyard
        else if(p.x> -138. && p.x< -79. && abs(p.z+63.5)<11.715 && abs(n.z)>.92){
            index=21;centre=float3(-100.560,5.500,-62.700);
            boxLo=float3(-128.000,-0.460,-75.000);boxHi=float3(-77.600,18.000,-52.020);
        }
    }
    if(index>=0)outer=smoothstep(-.15,1.5,dot(centre-p,n));
    UNITY_BRANCH if(_LMGlassReady>.5 && index>=0 && outer>.001 && _LMQuality>.5 && dist<132.){
        float3 ray=lerp(min(r,-.0002),max(r,.0002),step(0.,r));
        float3 limits=max((boxLo-p)/ray,(boxHi-p)/ray);
        // For windows beyond a proxy plane use the next forward intersection.
        limits=lerp(float3(140,140,140),limits,step(1.5,limits));
        float travel=min(min(limits.x,limits.z),limits.y);
        float3 toHit=p+r*travel-centre;
        float3 d=toHit*rsqrt(max(.0001,dot(toHit,toHit)));
        float2 uv=.5+float2(atan2(d.z,d.x)*.159154943,asin(clamp(d.y,-.99999,.99999))*.318309886);
        float mip=clamp(log2(max(1.,dist*.25))-.34,.24,3.65)+.31*_LMWet;
        half4 sampleRGB=_LMGlass.SampleLevel(lm_linear_clamp_sampler,float3(uv,(float)index),mip);
        half3 c=sampleRGB.rgb;
        half leaf=smoothstep(.014,.059,c.g-max(c.r,c.b)*1.13);
        c=foliage(c,.37,leaf);
        c=lerp(c,c*half3(1.21,.764,.527),_Dusk);
        c=lerp(c,c*.74+.034*sampleRGB.a,_LMCloud);
        c=lerp(c,c*half3(.058,.094,.139),_LMNight);
        c+=sampleRGB.a*half3(.005,.003,.002)*_LMLit;
        half visibility=outer*(1.-smoothstep(92.,132.,dist))*(1.-.61*_LMMist);
        clearSky=lerp(skyMask,1.-sampleRGB.a,visibility);
        fallback=lerp(fallback,c+sky*(1.-sampleRGB.a),visibility);
    }
    return fallback;
}

// Closed glass on non-walkable facade panels. Existing classrooms and
// doors use Glazing.shader, with the real room and actual furnishings.
half3 lmClosedWindow(float3 p,float3 n,float3 v,half3 pigment,float dist,
                     half exposure,half shadow,half3 sun,half3 sunColor){
    float3 N=lmPaneNormal(p,n,dist);
    float3 r=reflect(-v,N);
    half outer=0.,clearSky=0.;
    half3 reflected=0.;
    float facing=saturate(dot(n,v));
    float fresnel=pow(1.-facing,4.6);
#ifdef LM_LAKE_WALL
    // The two west spandrels (P41, P48) have a silvered back and real
    // 5 x 2 mullions. Both look across the lake. Preserve the authored
    // blue pigment and the opaque backing, with no simulated blind.
    bool spandrel=n.x<-.99 && abs(p.x-75.8745)<.012 && p.y>4.285 && p.y<6.903 &&
                  abs(abs(p.z+192.)-21.356)<2.733;
    UNITY_BRANCH if(spandrel)reflected=lmLakeReflection(p,r,dist,outer,clearSky);
    else
#endif
        reflected=lmReflection(p,n,r,dist,outer,clearSky);
    bool admin=abs(n.z)>.99 && abs(p.x)<43. && (abs(p.z+59.47)<.19 || abs(p.z+42.48)<.22);
    // The administrative office bays are 7.176m across. Floor levels
    // are not equally spaced in the glazed lobby and on the top floor.
    // A 45-degree wing must have a single frame, even if screen derivatives
    // differ in their last bit across a pair of neighbouring pixels.
    bool diagonal=abs(abs(n.x)-abs(n.z))<.025 && abs(n.y)<.1;
    float2 axis=diagonal?float2(sign(n.z),-sign(n.x))*.70710678:
                         (abs(n.x)>abs(n.z)?float2(0,1):float2(1,0));
    float horizontal=dot(p.xz,axis);
    float pitch=admin?7.176:3.78;
    float ix=(horizontal+(admin?42.498:0.))/pitch;
    float floorY=admin?(p.y<3.93?-.313:p.y<8.347?3.933:8.347+floor((p.y-8.347)/3.91)*3.91):floor((p.y+.21)/3.8)*3.8-.21;
    float rise=admin?(floorY<0.?4.24:floorY<4.?4.414:floorY>19.?3.30:3.91):3.8;
    float2 room=float2(floor(ix),floor(floorY/3.6)+floor((diagonal?dot(p.xz,axis.yx*float2(-1,1)):p.z)*.183));
    float type=lmPanelNoise(room);
    float shade=lmPanelNoise(room+float2(.3,7.1));
    float shift=dot(v.xz,axis)/max(.12,facing);
    float s=frac(ix)*pitch;
    float y=p.y-floorY;
    float bench=s-.42*shift;
    float blindY=y-.42*v.y/max(.12,facing);
    float drop=rise*(.26+.59*shade);
    float curtain=smoothstep(drop-.022,drop+.022,blindY)*smoothstep(.29,.73,type);
    curtain*=smoothstep(0.,.06,min(bench,pitch-bench));
    float slats=.5+.5*sin(78.54*blindY);
    slats=lerp(slats,.5,smoothstep(8.,24.,dist));
    half3 curtainTint=lerp(half3(.043,.052,.053),half3(.099,.092,.071),shade)*(.79+.42*slats);
    // Recess behind the glass, with dark returns under the head and at jambs.
    float farY=y-2.8*v.y/max(.12,facing);
    float farX=s-2.8*shift;
    float reveal=smoothstep(.02,.32,min(farX,pitch-farX));
    half3 back=lerp(half3(.016,.020,.019),half3(.030,.034,.032),type)*(.51+.49*reveal);
    back*=1.-.46*smoothstep(rise-.37,rise+.38,farY);
    back=lerp(back,curtainTint,curtain);
    float bay=smoothstep(.0,.22,min(s,pitch-s))*smoothstep(.02,.32,min(y,rise-y));
    back*=lerp(.57,1.,bay)*(.49+.51*exposure)*(1.-.90*_LMNight);
    half lit=smoothstep(.48,.85,shade);
    back+=half3(.61,.405,.202)*_LMLit*(.016+.76*lit)*(.36+.64*bay)*(.83+.17*curtain);
    float spec=.146+.086*type;
    float brow=smoothstep(.03,.23,rise-y-.48*max(0.,r.y)/max(.12,facing));
    spec*=lerp(.41,1.,brow)*(.69+.31*outer);
    spec=lerp(spec,.76,fresnel);
    half3 tint=lerp(half3(.91,.98,.989),sqrt(saturate(pigment))*1.45,.15);
    half3 glass=back*(1.-spec)+reflected*tint*spec;
#ifdef LM_LAKE_WALL
    if(spandrel){
        half3 film=lerp(pigment*.922,half3(.87,.92,.94),fresnel);
        half3 backing=pigment*.078*(.17+.37*exposure)*(1.-.91*_LMNight);
        glass=reflected*film+backing;
    }
#endif
    float ndl=saturate(dot(r,sun));
    glass+=sunColor*shadow*clearSky*(.93*pow(ndl,650)+.044*pow(ndl,63));
    return glass;
}
#endif
