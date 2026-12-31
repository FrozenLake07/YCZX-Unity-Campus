Shader "Luming/Blades178" {
 Properties {
    [HideInInspector] _LMLakeCoverage179 ("Alpha to coverage", Float) = 1
    [NoScaleOffset] _LM178Bark ("Periderm (linear)",2D)="gray"{}
    [NoScaleOffset] _LM179Spray ("D02 blossom and leaf organ charts",2D)="black"{}
    [NoScaleOffset] _Chips ("First grain",2D)="gray"{}
    [NoScaleOffset] _LM178Tissue ("Radial cells and capillaries (linear)",2D)="gray"{}
 }
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Cull Off
  CGINCLUDE
   #include "Luming.cginc"
   #include "LotusSeason.cginc"
   #include "Wind180.cginc"
   float _LMTest17;
   struct Shoot {
     float4 vertex:POSITION;
     float3 blade:NORMAL;
     float3 tissue:TEXCOORD1;
     float4 chart:COLOR;
   };
   // Smoothly meet the convex tip with a tiny apical notch. Both passes
   // use the exact same petal field. Fade gently to true coverage at distance.
   float lmPetal178(float3 tint){
       float u=tint.x,t=abs(2.*tint.y-1.+(.034*tint.z-.014)*u);
       float tt=t*t;
       float cap=.979-tt*(.335+.431*tt)-.101*exp2(-13.*t);
       float a=cap-u,b=1.196*u-t;
       float join=saturate(1.-abs(a-b)/.206);
       float dist=min(a,b)-.0515*join*join;
       float pixel=max(.003,fwidth(dist));
       float area=saturate(.5+dist/pixel);
       return lerp(area,1.,smoothstep(.102,.34,pixel));
   }
   #if defined(LM_SAKURA_179)
#ifndef LM179_PRUNUS_SPRAY
#define LM179_PRUNUS_SPRAY
// R,G = flower coverage and premultiplied value. B,A = later leaves.
// point.z = 244..255: four shapes under three different portions of the crown.
// Upright axes are authored in world space. No camera-dependent orientation.
sampler2D _LM179Spray;
inline float2 lmD02Chart(float3 chart){
    float idx=floor(chart.b*255.+.5)-244.;
    float2 cell=float2(fmod(idx,2.),fmod(floor(.5*idx),2.));
    return (.5*cell+.5*chart.rg);
}
inline float2 lmD02Sample(float3 chart){
    float2 uv=lmD02Chart(chart);
    float4 leaf=tex2D(_LM179Spray,uv);
    float2 organ=_LMSeason<.5?leaf.rg:leaf.ba;
    return float2(organ.x,saturate(organ.y/max(organ.x,.0001)));
}
#endif
   #endif
   // Petioles and petal claws stay pinned to the source branch. The maple
   // chart centres its fan above the stem, the willow runs base to tip.
   float4 lmFlex180(Shoot v){
      #if defined(LM_PAD_178) || defined(LM_BARK_178)
        return v.vertex;
      #else
        float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
        float2 wind=lmWind180(p.xz,.5,_LMTest17);
        #if defined(LM_SAKURA_179)
          float h=v.chart.g;
          float bend=.013;
        #elif defined(LM_PRUNUS_178)
          float h=v.chart.r;
          float bend=v.chart.a*255.>197.5?.005:.0017;
        #elif defined(LM_ACER_178)
          float h=saturate((v.chart.g-.236)*1.335);
          float bend=.005;
        #else
          float h=v.chart.g;
          float bend=.009;
        #endif
        float2 drift=wind*(bend*h*h)*(1.-.57*_LMSnow);
        float3 delta=float3(drift.x,-.16*abs(drift.x),drift.y);
        v.vertex.xyz+=mul((float3x3)unity_WorldToObject,delta);
        return v.vertex;
      #endif
   }
   bool lmOpen178(float4 code) {
      #if defined(LM_PAD_178)
         return lmLotusVisible(code.b,_LMSeason);
      #elif defined(LM_PRUNUS_178)
         return lmFloweringVisible(code.a,_LMSeason);
      #elif defined(LM_BARK_178)
         return true;
      #else
         return _LMSeason<=2.5;
      #endif
   }
  ENDCG
  Pass {
   Tags {"LightMode"="ForwardBase"}
   AlphaToMask [_LMLakeCoverage179]
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma shader_feature_local _ LM_PAD_178 LM_ACER_178 LM_PRUNUS_178 LM_BARK_178 LM_SAKURA_179
    #if defined(LM_SAKURA_179)
// The spacing and pigments here follow the early white/pale blush in D02.
half4 lmD02Lighting(float3 p,float3 smoothN,half3 eye,half3 light,half sh,float3 chart) {
    float2 organ=lmD02Sample(chart);
    half coverage=organ.x,tone=organ.y;
    float dist=max(.05,length(p-_WorldSpaceCameraPos));
    float filterFade=smoothstep(24.,82.,dist);
    half mask=saturate((coverage-.32)*lerp(1.26,1.08,filterFade)+.34);
    clip(mask-(_LMQuality>.5?.028:lerp(.43,.245,filterFade)));
    half3 wood=half3(.052,.032,.027);
    half3 pigment;
    bool bloom=_LMSeason<.5;
    if(bloom){
        half3 green=lerp(half3(.092,.119,.026),half3(.155,.235,.046),saturate((tone-.21)*11.11));
        half3 petal=lerp(half3(.315,.111,.141),half3(.571,.278,.339),saturate((tone-.40)*7.692));
        petal=lerp(petal,half3(.879,.641,.695),saturate((tone-.53)*4.));
        petal=lerp(petal,half3(.964,.899,.856),saturate((tone-.78)*5.404));
        if(p.x < -65.) {
            // A8. Cooler white in the north bed at the lecture hall.
            petal=lerp(half3(.327,.183,.214),half3(.562,.421,.45),saturate((tone-.40)*7.692));
            petal=lerp(petal,half3(.855,.793,.801),saturate((tone-.53)*4.));
            petal=lerp(petal,half3(.979,.95,.92),saturate((tone-.78)*5.404));
        }
        pigment=lerp(green,petal,smoothstep(.29,.40,tone));
    }else{
        half3 a=lerp(half3(.047,.081,.014),half3(.099,.191,.036),saturate((tone-.27)*3.125));
        a=lerp(a,half3(.272,.383,.074),saturate((tone-.59)*2.688));
        half3 b=lerp(half3(.13,.036,.008),half3(.353,.084,.019),saturate((tone-.27)*3.125));
        b=lerp(b,half3(.633,.338,.048),saturate((tone-.59)*2.688));
        pigment=(_LMSeason>1.5)?b:a;
    }
    pigment=lerp(wood,pigment,smoothstep(.127,.205,tone));
    float3 n=smoothN*rsqrt(max(dot(smoothN,smoothN),.000001));
    // Orient the smooth shoot normal once. Curve the sides and the top
    // around it without a texture read or a camera-facing rotation.
    n=dot(n,eye)<0.?-n:n;
    float3 dx=ddx(p),dy=ddy(p);
    float2 a=ddx(chart.xy),b=ddy(chart.xy);
    float3 side=(dx*b.y-dy*a.y)*sign(a.x*b.y-a.y*b.x);
    side*=rsqrt(max(1.e-22,dot(side,side)));
    float3 arc=n+side*((chart.x-.5)*.94)+float3(0.,(chart.y-.47)*.64,0.);
    n=arc*rsqrt(max(1.e-8,dot(arc,arc)));
    half nl=dot(n,light);
    half crown=floor((chart.b*255.+.5-244.)*.25);
    half through=bloom?.49:.288;
    half3 sky=lerp(half3(.242,.235,.231),half3(.369,.377,.397),saturate(.54+.46*n.y));
    half indirect=(.848+.077*crown)*(1.-.917*_LMNight);
    half forward=saturate(-dot(light,eye));
    half3 direct=_LightColor0.rgb*sh*(.88*saturate(.39+.61*nl)+
        through*half3(1.08,1.,.979)*(saturate(.39-.61*nl)+.11*forward*forward));
    half3 outCol=pigment*(sky*indirect+direct);
    int mode=(int)(_LMTest17+.5);
    if(mode==3)outCol=pigment;
    if(mode==4)outCol=.666;
    if(mode==5)outCol=.5+.5*n;
    if(mode==8)outCol=half3(chart.xy,0.);
    return half4(aerial(outCol,p),mask);
}

    #elif defined(LM_PAD_178)
    #include "Pad178.cginc"
   #elif defined(LM_PRUNUS_178)
    #include "Pad178.cginc"
    sampler2D _Chips;
    #define LM_WRAP(T,U) tex2D(T,U)
    #include "CherryLights.cginc"
   #elif defined(LM_BARK_178)
    sampler2D _Chips;
    #define LM_WRAP(T,U) tex2D(T,U)
    #include "Pad178.cginc"
    #include "Periderm178.cginc"
   #elif defined(LM_ACER_178)
    #include "Maple.cginc"
   #else
    #include "Willow.cginc"
   #endif

   struct Spray {
      float4 pos:SV_POSITION;
      float3 ws:TEXCOORD0;
      SHADOW_COORDS(1)
      float3 smoothN:TEXCOORD2;
      half4 tint:TEXCOORD3;
   };
   Spray vert(Shoot v) {
      Spray o;
      v.vertex=lmFlex180(v);
      o.pos=UnityObjectToClipPos(v.vertex);
      if(!lmOpen178(v.chart))o.pos=0.;
      o.ws=mul(unity_ObjectToWorld,v.vertex).xyz;
      #if defined(LM_PRUNUS_178)||defined(LM_PAD_178)||defined(LM_BARK_178)||defined(LM_SAKURA_179)
        o.smoothN=mul(v.blade,(float3x3)unity_WorldToObject);
      #else
        o.smoothN=mul(v.tissue,(float3x3)unity_WorldToObject);
      #endif
      o.tint=v.chart;
      #if defined(LM_BARK_178)
        o.tint.rgb=GammaToLinearSpace(v.chart.rgb);
      #endif
      #if defined(LM_PAD_178)
       if(v.chart.b*255.<15.5){
           float2 q=v.chart.rg*2.-1.;
           float radius=length(q);
           o.tint.rg=.5+.5*q*(radius*sqrt(radius));
       }
      #endif
      TRANSFER_SHADOW(o);
      return o;
   }
   half4 frag(Spray i):SV_Target {
      float3 p=i.ws;
      float3 rel=i.ws-_WorldSpaceCameraPos;
      float3 raw=cross(ddy(rel),ddx(rel));
      float3 guide=raw*rsqrt(max(dot(raw,raw),1.e-22));
      float distanceM=max(length(rel),1.e-6);
      half3 eye=-rel/distanceM;
      guide=dot(guide,eye)<0.?-guide:guide;
      half sh=SHADOW_ATTENUATION(i);
      half3 light=_WorldSpaceLightPos0.xyz;
      #if defined(LM_SAKURA_179)
        return lmD02Lighting(p,i.smoothN,eye,light,sh,i.tint.rgb);
      #elif defined(LM_PAD_178)
        return lmLotus(p,guide,i.smoothN,eye,light,sh,i.tint.rgb,distanceM);
      #elif defined(LM_PRUNUS_178)
        bool leaf=i.tint.a*255.>197.5;
        float petal=lmPetal178(i.tint.rgb);
        if(leaf)petal=1.;
        half4 prunus=lmPrunus(p,guide,i.smoothN,eye,light,sh,i.tint.rgb,leaf);
        clip(petal-(_LMQuality>.5?.025:.5));
        prunus.a=petal;
        return prunus;
      #elif defined(LM_BARK_178)
        return lmPrunusBark(p,guide,i.smoothN,eye,light,sh,i.tint.rgb,distanceM);
      #else
        // Angle-weighted normals along the existing fold, never across the
        // gap to the next leaf. Preserve the strand's local facing at a fold.
        float3 blade=i.smoothN;
        blade=dot(blade,eye)<0.?-blade:blade;
        float3 n=normalize(guide*.18+blade);
        #if defined(LM_ACER_178)
          return lmMaple(p,n,eye,light,sh,i.tint.rgb,distanceM);
        #else
          return lmWillow(p,n,eye,light,sh,i.tint.rgb,distanceM);
        #endif
      #endif
   }
   ENDCG
  }
  Pass {
   Tags {"LightMode"="ShadowCaster"}
   ZWrite On ZTest LEqual Cull Off
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_shadowcaster
   #pragma shader_feature_local _ LM_PAD_178 LM_ACER_178 LM_PRUNUS_178 LM_BARK_178 LM_SAKURA_179
   #if defined(LM_PRUNUS_178) || defined(LM_SAKURA_179)
   struct Shadow178 {float4 pos:SV_POSITION;float4 tint:TEXCOORD0;};
   Shadow178 vert(Shoot v){
      Shadow178 o;
      v.vertex=lmFlex180(v);
      o.pos=lmOpen178(v.chart)?UnityApplyLinearShadowBias(UnityObjectToClipPos(v.vertex)):0.;
      o.tint=v.chart;
      return o;
   }
   float4 frag(Shadow178 i):SV_Target{
      #if defined(LM_SAKURA_179)
        clip(lmD02Sample(i.tint.rgb).x-.37);
      #else
        float petal=lmPetal178(i.tint.rgb);
        if(i.tint.a*255.<197.5)clip(petal-.5);
      #endif
      return 0.;
   }
   #else
   float4 vert(Shoot v):SV_POSITION{
      if(!lmOpen178(v.chart))return 0.;
      v.vertex=lmFlex180(v);
      return UnityApplyLinearShadowBias(UnityObjectToClipPos(v.vertex));
   }
   float4 frag():SV_Target{return 0.;}
   #endif
   ENDCG
  }
 }
}
