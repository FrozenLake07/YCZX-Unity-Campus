#ifndef LUMING_FUNCTIONS
#define LUMING_FUNCTIONS
#include "UnityCG.cginc"
#include "Lighting.cginc"
#include "AutoLight.cginc"
sampler2D _Azure, _LMRoof, _LMGlow;
UNITY_DECLARE_TEX2D(_Evening);
UNITY_DECLARE_TEX2D_NOSAMPLER(_AfterSky);
float4 _After;
float _Dusk, _LMRange, _LMQuality, _LMNight, _LMCloud, _LMMist, _LMWet, _LMSnow, _LMSeason, _LMLit, _LMOrb;
float2 mapUV(float3 p){return p.xz*(1.0/512.0)+float2(.5,.59375);}
float _LMClearDay179;
half3 hazeTint(){
    half3 c=lerp(half3(.654,.719,.804),half3(1.01,.642,.434),_Dusk);
    c=lerp(c,half3(.475,.541,.606)+.196*_LMSnow,.88*_LMCloud);
    c=lerp(c,half3(.915,.451,.353),_After.x*.66);
    return lerp(c,half3(.041,.069,.122)+_LMCloud*half3(.025,.022,.014),_LMNight);
}
half3 SkyLight(float3 d){
    float2 uv=float2(.72-atan2(d.z,d.x)*.15915494,.5+asin(clamp(d.y,-.99999,.99999))*.31830989);
    uv.x+=.008*sin(_Time.y*.012);
    half3 c=tex2Dlod(_Azure,float4(uv,0,0)).rgb*half3(.835,.928,.994);
    UNITY_BRANCH if(_Dusk>.002 && _LMNight<.999){
        half3 golden=UNITY_SAMPLE_TEX2D_LOD(_Evening,uv,0).rgb * half3(1.32,1.11,1.04);
        // Exclude the photographed skyline and transmission towers from the HDRI.
        half3 air=lerp(hazeTint(),c*half3(1.11,.92,.84),smoothstep(-.04,.62,d.y));
        golden=lerp(air,golden,smoothstep(.395,.671,d.y));
        c=lerp(c,golden,_Dusk*(1-_LMNight));
    }
    half val=min(1.15,dot(c,half3(.22,.68,.1)));
    half3 soft=half3(.41,.46,.54)*(.59+.8*val)+.12*_LMSnow;
    c=lerp(c,soft,_LMCloud*.93);
    half3 moon=half3(.008,.017,.044)+half3(.036,.049,.092)*val;
    c=lerp(min(c,7),moon,_LMNight);
    // The brightest clouds in this measured HDR panorama are at U=.594.
    // Rotate the azimuth with the sun. Fade the horizon and zenith separately.
    UNITY_BRANCH if(_After.x>.001){
        float az=.594-(atan2(d.z,d.x)-atan2(_After.w,_After.z))*.15915494;
        float2 q=float2(az,clamp(uv.y+.005,.5,.998));
        half3 clouds=UNITY_SAMPLE_TEX2D_SAMPLER_LOD(_AfterSky,_Evening,q,0).rgb;
        half3 dusk=clouds*lerp(half3(.113,.075,.135),half3(.39,.259,.311),_After.y);
        half fire=smoothstep(.014,.44,(clouds.r-clouds.b*.91));
        dusk*=lerp(half3(.96,.99,1.16),half3(1.2,.86,.824),fire);
        dusk+=half3(.46,.087,.035)*pow(saturate(dot(normalize(float3(_After.z,.106,_After.w)),d)),11)*_After.y;
        // Use the daytime cloud layer to keep the same high cloud formations
        // into the golden hour. Mute the blue sky behind the warm scattering.
        float2 layer=float2(uv.x-.128,uv.y+.052*sin(6.283185*(uv.y-.5)));
        half3 high=tex2Dlod(_Azure,float4(layer,0,0)).rgb;
        half lowAngle=1-smoothstep(.11,.74,d.y);
        half cover=smoothstep(.42+.26*lowAngle,.76+.19*lowAngle,high.r/max(high.b,.002));
        half rim=smoothstep(.10,.49,high.r);
        half facing=saturate(.51+.49*dot(d.xz,_After.zw));
        half3 shadow=half3(.21,.092,.20)+dusk*.07;
        half3 lit=lerp(half3(.78,.285,.199),half3(2.12,.52,.121),facing*facing);
        half3 scatter=lerp(shadow,lit,rim)*(.24+.76*_After.y)+dusk*.15;
        half3 air=dusk*lerp(half3(.36,.51,.84),half3(.727,.612,.607),lowAngle);
        half3 streaks=lerp(air,scatter,cover*(.72+.232*facing));
        dusk=lerp(dusk,streaks,smoothstep(.014,.26,d.y));
        c=lerp(c,dusk,_After.x*smoothstep(-.056,.044,d.y));
    }
    return lerp(hazeTint(),c,(smoothstep(-.072,.212+_LMMist*.41,d.y)*.91+.09)*(1-.42*_LMMist));
}
half3 aerial(half3 col,float3 p){
    float3 ray=p-_WorldSpaceCameraPos;float d=length(ray);
    float glow=pow(saturate(dot(ray/max(.001,d),_WorldSpaceLightPos0.xyz)),6);
    float farField=smoothstep(26.,135.,d);
    // Integrate a shallower ground haze layer along high aerial sight lines.
    float optical=max(0.,max(_WorldSpaceCameraPos.y,p.y)-32.)*lerp(.0125,.044,smoothstep(42.,156.,_WorldSpaceCameraPos.y));
    float pathDensity=optical<.0001 ? 1. : (1.-exp(-optical))/max(.0001,optical);
    float aerosol179=1.-_LMClearDay179*(1.-smoothstep(110.,251.,d));
    float fog=1-exp2(-max(d-5,0)*(pathDensity*(aerosol179*(.00092+.00119*farField)+.0016*_Dusk)+_LMMist*.028));
    fog=max(fog,smoothstep(.71*_LMRange,_LMRange,d));
    return lerp(col,hazeTint()*(1+glow*.23*(1-_LMCloud)),fog);
}
half3 foliage(half3 b,float variation,float leaf){
    float a=variation;
    half3 shade=b;
    half light=dot(b,half3(.23,.68,.09));
    if(_LMSeason<.5) shade=lerp(b*half3(1.32,1.25,.94),light*half3(1.66,1.39,.56),.23);
    else if(_LMSeason>2.5)shade=lerp(b,light*half3(1.09,.879,.635),.89);
    else if(_LMSeason>1.5)shade=lerp(b,light*lerp(half3(1.86,1.02,.174),half3(2.16,.338,.082),a),.64+.34*a);
    return lerp(b,shade,leaf);
}
#endif
