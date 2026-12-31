Shader "Luming/Twigs178" {
SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry"}
 Cull Off
 CGINCLUDE
 #include "../Shaders/Luming.cginc"
 #include "../Shaders/Grove.cginc"

 struct Input {
    float4 vertex:POSITION;
    float4 axis:TEXCOORD0;
    float4 section:TEXCOORD1;
    half4 tint:COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
 };
 // Evaluate the very same deformation as the crown. Silhouette tangents
 // face the actual projection (the cascade's light, or the camera).
 float3 drawStem(Input v, float3 root, out float3 side, out float3 axis) {
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float3 t=mul((float3x3)unity_ObjectToWorld,v.axis.xyz);
    float3 warp=westBend(root.xz,p);
    p.z+=warp.x;t.z+=dot(warp.yz,t.yz);
    float h=v.axis.w;
    float seed=groveSeed(root.xz)*6.28318;
    float spread=smoothstep(.23,.78,h);
    p.x+=.098*spread*sin(seed+.51*p.y);
    p.y+=.046*spread*sin(seed+dot(p.xz-root.xz,float2(.95,.66)));
    if(_LMTest17<1.5) {
        float wave=crownWind(p)+.086*sin(_Time.y*1.74+root.x*.82+root.z*1.38);
        p.x+=wave*h*h*(.024+.047*_LMWet);
    }
    axis=t*rsqrt(max(dot(t,t),1.e-10));
    float3 view=abs(UNITY_MATRIX_P._m33)>.5?UNITY_MATRIX_V[2].xyz:_WorldSpaceCameraPos-p;
    side=cross(axis,view);
    side*=rsqrt(max(dot(side,side),1.e-12));
    float3 d=mul(side,(float3x3)unity_ObjectToWorld);
    return p+side*(v.section.x*sqrt(max(dot(d,d),1.e-9)));
 }
 float2 stalkClip(Input v,float2 root,float cover){
    float shed=_LMSeason>2.5&&v.section.z>0.?
            frac(v.section.z+groveSeed(root))-lerp(.69,.994,v.section.w):1.;
    return float2(cover,shed);
 }
 void stalkVisible(float2 pixel,float2 state) {
    if(state.x<.99999)clip(state.x-stipple(pixel));
    clip(state.y);
 }
 ENDCG
 Pass {
  Tags {"LightMode"="ForwardBase"}
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_instancing
  #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
  struct Data {
    float4 pos:SV_POSITION;
    float3 ws:TEXCOORD0;
    half4 twig:COLOR;
    half3 axis:TEXCOORD1;
    half3 side:TEXCOORD2;
    float4 shaft:TEXCOORD3;
    SHADOW_COORDS(4)
  };
  Data vert(Input v) {
    UNITY_SETUP_INSTANCE_ID(v);
    Data o;
    float3 root=unity_ObjectToWorld._m03_m13_m23;
    float2 active179=stalkClip(v,root.xz,groveWeight(root.xz));
    UNITY_BRANCH if(active179.y< -1.e-5 || active179.x<.0001)return (Data)0;
    float3 stalkAxis,radial;
    float3 p=drawStem(v,root,radial,stalkAxis);
    o.pos=UnityWorldToClipPos(p);o.ws=p;
    o.axis=stalkAxis;o.side=radial;
    o.shaft=float4(sign(v.section.x),v.section.y,active179);
    float stain=frac(v.section.z+.257*groveSeed(root.xz));
    float3 wood=lerp(half3(.053,.034,.020),half3(.116,.074,.037),stain);
    if(v.tint.a>.005)wood=lerp(wood,half3(.121,.099,.064),.45);
    if(_LMSeason<1.5&&v.section.z>0.)wood=lerp(wood,half3(.082,.098,.031),.13+.46*stain);
    o.twig=half4(wood,.58+.18*stain);
    TRANSFER_SHADOW(o);
    return o;
  }
  half4 frag(Data i):SV_Target{
    stalkVisible(i.pos.xy,i.shaft.zw);
    half x=clamp(i.shaft.x,-1.,1.);
    half3 n=normalize(i.side*x+cross(i.side,i.axis)*sqrt(saturate(1.-x*x)));
    half3 sun=_WorldSpaceLightPos0.xyz;
    half3 view=normalize(_WorldSpaceCameraPos-i.ws);
    half shadow=SHADOW_ATTENUATION(i);
    half rough=i.twig.a-.154*_LMWet;
    half micro=saturate(1.-fwidth(i.shaft.x)*1.4)*(.068*sin(i.shaft.y*163.+x*4.)+.043*cos(x*9.2+i.shaft.y*8.5));
    half3 base=i.twig.rgb*(1.+micro-.19*_LMWet);
    base=lerp(base,half3(.703,.774,.814),_LMSnow*.7*saturate(n.y));
    int qa=(int)(_LMTest17+.5);
    if(qa>=11&&qa<=13)return foliageCheck(qa,n,shadow);
    if(qa==3)return half4(base,1);
    if(qa==4)return half4(rough.xxx,1);
    if(qa==5)return half4(n*.5+.5,1);
    if(qa==1)base=.38;
    half beam=saturate(.16+.84*dot(sun,n));
    beam+=.22*(1.-rough)*pow(saturate(dot(n,normalize(view+sun))),24.);
    half3 c=base*(groveSky(.5+.5*n.y)+_LightColor0.rgb*(beam*(.10+.90*shadow)));
    return half4(aerial(c,i.ws),1.);
  }
  ENDCG
 }
 Pass {
  Tags {"LightMode"="ShadowCaster"}
  ZWrite On ColorMask 0
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vdepth
  #pragma fragment fdepth
  #pragma multi_compile_instancing
  #pragma multi_compile_shadowcaster
  struct DepthOutput {float4 pos:SV_POSITION;float2 state:TEXCOORD0;};
  DepthOutput vdepth(Input v) {
    UNITY_SETUP_INSTANCE_ID(v);
    DepthOutput o;
    float3 root=unity_ObjectToWorld._m03_m13_m23;
    bool light179=abs(UNITY_MATRIX_P._m33)>.5;
    float coverage=light179?groveShadowWeight(root.xz):groveWeight(root.xz);
    o.state=stalkClip(v,root.xz,coverage);
    UNITY_BRANCH if(o.state.y< -1.e-5 || o.state.x<.0001)return (DepthOutput)0;
    float3 side,tangent;
    o.pos=UnityWorldToClipPos(drawStem(v,root,side,tangent));
    if(light179)o.pos=UnityApplyLinearShadowBias(o.pos);
    return o;
  }
  half4 fdepth(DepthOutput i):SV_Target{ stalkVisible(i.pos.xy,i.state); return 0; }
  ENDCG
 }
}
}
