Shader "Luming/Canopy" {
Properties {_MainTex ("Baked canopy",2D)="white"{}}
SubShader {
 Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest"}
 Cull Off
 CGINCLUDE
 #include "Luming.cginc"
 #include "Grove.cginc"
 #ifndef SHADOW_COORDS
 #define SHADOW_COORDS(idx)
 #endif
 #ifndef TRANSFER_SHADOW
 #define TRANSFER_SHADOW(o)
 #endif
 sampler2D _MainTex;
 struct Vin {float4 vertex:POSITION;float4 uv:TEXCOORD0;half4 tint:COLOR;};
 struct VOut {
    float4 pos:SV_POSITION;
    float4 uv:TEXCOORD0;
    float3 ws:TEXCOORD1;
    half4 tint:COLOR;
    SHADOW_COORDS(2)
    float4 paramsTree:TEXCOORD3;
    half3 crown:TEXCOORD4;
 };
 VOut vert(Vin v){
    VOut o;
    int code=(int)(v.tint.a*255+.5);
    bool trunk=code>=32;
    bool replaceable=trunk||code==1||code==3||code==4||(code==0&&_LMGardenReady>.5);
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float2 root=v.uv.zw;
    float2 span=p.xz-root;
    float2 eye=_WorldSpaceCameraPos.xz-root;
    float2 lateral=span*rsqrt(max(.000001,dot(span,span)));
    float2 facing=eye*rsqrt(max(.000001,dot(eye,eye)));
    float h=frac(v.uv.y*4);
    float seed=code<6||trunk?groveSeed(root):saturate((v.tint.r-.775)*4.35);
    // The atlas has a small, species-specific offset at the trunk.
    float pivot=code==1?.02014:code==3?.017:code==4?.03742:code==0?.0316:0.;
    float x=frac(v.uv.x*4)-.5+pivot;
    float edge=0;
    if(trunk){
        // The trunk in the texture already forks. Only the root cylinder
        // needs to be solid. Taper its upper ring inside the painted stem.
        // The campus has root rings below +0.03 m and top rings above +1 m.
        if(p.y>.55){
            p.xz=root+span*.14;
            p.y=p.y*.51-.13;
        }
    }else{
        float localPhase=code<6?root.x*.82+root.y*1.38:seed*6.283;
        float wave=crownWind(p)+.086*sin(_Time.y*1.74+localPhase);
        p.x+=wave*((.042+_LMWet*.088)*h*h);
        if(code<6){
            // Reduce the dark stripe made by a crossed card almost edge-on.
            edge=smoothstep(.806,.954,abs(dot(lateral,facing)));
        }
    }
    o.pos=UnityWorldToClipPos(p);
    o.ws=p;o.uv=v.uv;o.tint=v.tint;
    o.paramsTree=float4(replaceable?groveWeight(root):0,seed,h,edge);
    // The stem is a real octagonal mesh. The other triangles cut the crown
    // through its axis, so reconstruct a soft convex normal across each card.
    float2 face=trunk?lateral:lateral*abs(x)*2.33+facing*.39;
    o.crown=half3(face.x,trunk?.035:(h-.614)*2.56,face.y);
    TRANSFER_SHADOW(o);return o;
 }
 // Offset small groups of leaves in atlas space, anchored to each tree.
 // The base and first main stems remain in their original positions.
 float2 plantUV(VOut i,int code){
    float2 uv=i.uv.xy;
    if(code<6 && _LMQuality>.5){
        float2 q=frac(uv*4.);
        float2 d=q-.5;
        float seed=i.paramsTree.y;
        float phase=seed*6.283;
        float roll=smoothstep(.29,.73,q.y);
        float2 bend=float2(sin(q.y*14.7+phase)+.48*sin(q.x*8.2-phase),cos(q.x*13.2+phase));
        float2 margin=saturate((.48-abs(d))*8.);
        uv+=.25*margin*roll*(bend*float2(.009,.011)+d*(seed-.5)*.060);
    }
    return uv;
 }
 half alphaLimit(int plant){
    if(_LMSeason>2.5 && plant<5 && plant!=2)return .624;
    if(plant==8||plant==9)return .235;
    return plant>=6?.312:.36;
 }
 // Use the baked leaf transparency to erode grazing cards instead of
 // leaving a screen-door pattern against bright walls. Small shrub cards
 // do not contain a root attribute, so recover the plane from derivatives.
 half facingLimit(VOut i,int code){
    float edge=i.paramsTree.w;
    if(code>=6 && abs(UNITY_MATRIX_P._m33)<.5){
        float3 axis=cross(ddx(i.ws),ddy(i.ws));
        float3 view=_WorldSpaceCameraPos-i.ws;
        float f=abs(dot(axis,view))*rsqrt(max(1.e-16,dot(axis,axis)*dot(view,view)));
        edge=1.-smoothstep(.028,.24,f);
    }
    return alphaLimit(code)+edge*.794;
 }
 void cardCoverage(VOut i){
    float reject=i.paramsTree.x;
    if(reject>0.)clip(stipple(i.pos.xy)-reject);
 }
 ENDCG
 Pass {
  Tags {"LightMode"="ForwardBase"}
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
  half4 frag(VOut i):SV_Target {
    int plant=(int)(i.tint.a*255+.5);
    cardCoverage(i);
    half h=i.paramsTree.z;
    half seed=i.paramsTree.y;
    half3 n=i.crown*rsqrt(max(.002,dot(i.crown,i.crown)));
    half sun=saturate(dot(n,_WorldSpaceLightPos0.xyz)*.67+.44);
    half shadow=SHADOW_ATTENUATION(i);
    if(plant>=32){
       // Match the wash and upper bark of the atlas so that the actual stem
       // does not read as a dark vertical bar through the lower crown.
       half3 bark=plant==35?half3(.084,.074,.057):half3(.037,.031,.023);
       half wash=(plant==36?0.:1.-smoothstep(.37,.85,i.ws.y));
       bark=lerp(bark,half3(.412,.432,.407),wash);
       bark*=.94+.08*seed;
       bark*=groveSky(.48)+_LightColor0.rgb*sun*(.11+.89*shadow);
       return half4(aerial(bark,i.ws),1);
    }
    half4 c=tex2D(_MainTex,plantUV(i,plant));
    bool pine=plant==2||plant==5||plant==6||plant==7||plant==8;
    clip(c.a-facingLimit(i,plant));
    half3 rgb=c.rgb*i.tint.rgb;
    half green=saturate((c.g-c.r*.72)*34+.18)*smoothstep(.04,.35,h);
    half3 illum;
    if(plant<6){
       // The atlas already contains baked light. Compress the highlights,
       // then recover a little sky colour inside its nearly black leaf mass.
       half top=smoothstep(.22,.97,h);
       half leafy=smoothstep(.19,.49,h);
       half3 skylift=lerp(half3(.018,.014,.010),half3(.029,.048,.019),leafy);
       if(pine)skylift*=half3(.73,.83,.81);
       rgb=rgb*(1.37+top*.14)/(1.+1.16*rgb)+.103*sqrt(max(0.,rgb))+skylift;
       float phase=seed*6.283;
       half patch=sin(i.ws.x*1.72+i.ws.z*1.17+phase)*sin(i.ws.y*2.85-i.ws.z*1.33+phase);
       rgb*=lerp(half3(.89,.96,.964),half3(.991,1.018,.871),top)*(.921+.158*seed+.115*patch*leafy);
       half crown=saturate(.69*leafy+.54*green);
       if(pine)rgb=foliage(rgb,seed,green*.09);
       else rgb=lerp(rgb,leafSeason(rgb,seed,saturate(c.g*2.9+top*.31)),crown);
       half back=saturate(dot(normalize(i.ws-_WorldSpaceCameraPos),_WorldSpaceLightPos0.xyz));
       back*=back;
       // Painted bark in the atlas includes a black silhouette at its outer
       // edge. Fill it from the same wash colour used by the solid stem.
       if(plant==1||plant==3){
           half endWash=plant==1?.117:.149;
           half wash=1.-smoothstep(endWash-.009,endWash+.006,h);
           rgb=lerp(rgb,half3(.422,.438,.413),wash*.68);
       }
       half direct=(.31+.416*sun+.164*back*back*leafy)*(.66+.34*top);
       if(_LMSeason>2.5)direct*=1.-.155*leafy;
       illum=groveSky(top)+_LightColor0.rgb*direct*(.19+.81*shadow);
    }else{
       // Small shrubs, reeds and flowers share the second half of the atlas.
       // These meshes don't have a root packed in UV.zw.
       // Recover green detail in the dark undergrowth. The crossed shrubs
       // use a different part of the atlas and have no near instanced LOD.
       half sprout=smoothstep(.04,.38,h);
       half chroma=saturate((c.g-.63*c.r)*13.);
       half3 floorCol=lerp(half3(.029,.019,.011),half3(.029,.054,.016),chroma);
       rgb=rgb*1.18/(1.+.76*rgb)+floorCol*(.61+.42*sprout);
       if(plant==8||plant==9){
           // Stems stay warm. In summer only the desiccated upper blades
           // take on a muted olive tint, preserving the original flower heads.
           half stem=saturate((c.r-c.g)*4.+.22);
           half live=smoothstep(.12,.68,h)*(1.-.57*stem);
           half luma=dot(rgb,half3(.23,.68,.09));
           half3 shoot=luma*half3(.87,1.31,.55)+half3(.006,.021,.005);
           rgb=lerp(rgb,shoot,live*.81);
           green=max(green,live);
       }
       if(plant==6||plant==12||plant==13){
           half soft=lerp(.016,.031,sprout);
           rgb+=half3(.49,1.,.39)*soft;
       }
       rgb=foliage(rgb,seed,green*((plant==6||plant==7)?.15:1.));
       rgb*=half3(.99,1.033,.975)*(.91+.53*h)*(.943+.112*seed);
       illum=groveSky(h)+_LightColor0.rgb*(.35+.27*h)*(.215+.785*shadow);
    }
    rgb*=1.-.141*_LMWet;
    if(_LMSnow>.01){
       half crust=saturate((c.g*4.8+.28)*h*1.14)*.82;
       rgb=lerp(rgb,half3(.694,.756,.812),crust*_LMSnow);
    }
    return half4(aerial(rgb*illum,i.ws),1);
  }
  ENDCG
 }
 Pass{
  Tags {"LightMode"="ShadowCaster"}
  ZWrite On
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vshadow
  #pragma fragment fshadow
  #pragma multi_compile_shadowcaster
  VOut vshadow(Vin v){
    VOut o=vert(v);
    // The directional sun uses an orthographic projection and always sees
    // the cheap whole-tree shadow. Perspective depth must match the colour
    // pass, otherwise the old trunk survives in the screen-space occlusion.
    if(abs(UNITY_MATRIX_P._m33)>.5){
        o.paramsTree.xw=0.;
        o.pos=UnityApplyLinearShadowBias(o.pos);
    }
    return o;
  }
  float4 fshadow(VOut i):SV_Target{
    int plant=(int)(i.tint.a*255+.5);
    cardCoverage(i);
    if(plant>=32)return 0;
    half threshold=facingLimit(i,plant);
    if(abs(UNITY_MATRIX_P._m33)>.5)threshold=max(threshold,plant<6?.47:.36);
    clip(tex2D(_MainTex,plantUV(i,plant)).a-threshold);return 0;
  }
  ENDCG
 }
}
}
