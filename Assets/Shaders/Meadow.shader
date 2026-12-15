Shader "Luming/Meadow"
{
 SubShader {
  Tags { "Queue"="Geometry+27" "RenderType"="Opaque" }
  Pass {
   Tags { "LightMode"="ForwardBase" }
   ZWrite On Cull Off
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma multi_compile_instancing
   #pragma instancing_options nolightprobe nolightmap
   #include "Luming.cginc"
   float4 _LMGrassRange;
   struct V {float4 vertex:POSITION;half4 color:COLOR;float4 alt:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct F {float4 pos:SV_POSITION;float3 ws:TEXCOORD0;half4 albedo:COLOR0; SHADOW_COORDS(1)};
   F vert(V v){
    UNITY_SETUP_INSTANCE_ID(v);
    F o;
    float3 root=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
    // Bank strips are up to 2.5 m across. Fade each blade into its own
    // contact point instead of sliding the entire bankBlade toward a tile pivot.
    bool bankBlade=v.color.a>.5;
    float3 off=mul((float3x3)unity_ObjectToWorld,v.vertex.xyz);
    float3 axis=unity_ObjectToWorld._m01_m11_m21;
    float3 origin=bankBlade?root+off-axis*v.vertex.y:root;
    float d=distance(origin,_WorldSpaceCameraPos);
    float fade=saturate((_LMGrassRange.y-d)*_LMGrassRange.z);
    fade=fade*fade*(3-2*fade);
    half dry=saturate(v.alt.w);
    half summer=_LMSeason<.5?.055h:_LMSeason<1.5?.018h:_LMSeason<2.5?.82h:.965h;
    float2 sway=root.xz+off.xz;
    float phase=dot(sway,float2(.76,.49))+_Time.y*1.52;
    float height=saturate(v.vertex.y*9.4);
    float wave=sin(phase);
    float ripple=sin(sway.x*2.406-sway.y*4.76+phase*1.7);
    // Broad gusts travel across adjacent, differently rotated clumps. Roots
    // and fallen leaves remain fixed. The outermost blades lean a little.
    float wetWind=(1+_LMWet*.52)*(1-dry)*height*height;
    off.xz+=(float2(.017,.009)*wave+float2(.006,-.002)*ripple)*wetWind;
    if(!bankBlade)off.xz+=off.xz*(.036*height*height*(1.-dry));
    o.ws=bankBlade?lerp(origin-axis*.003,root+off,fade):root+off*fade;
    o.pos=UnityWorldToClipPos(o.ws);
    half3 col=lerp(GammaToLinearSpace(v.color.rgb),GammaToLinearSpace(v.alt.xyz),summer);
    col=lerp(col,col*half3(1.198,1.15,.927),step(_LMSeason,.44));
    half lum=dot(col,half3(.24,.63,.13));
    if(_LMSeason>2.5)col=lerp(col,lum*half3(1.24,1.01,.62),.71);
    half rise=.5+.5*sin(dot(sway,float2(1.348,-.785))+.86*sin(sway.x*2.08));
    half3 tint=lerp(half3(.823,.914,1.026),half3(1.047,1.012,.908),rise);
    col*=lerp(tint*(.68+.562*height),half3(.94,.925,.872),dry);
    if(bankBlade){
        // Small patches of lighter grass at the crest, cool damp grass low
        // on the slope. Preserve the seasonal source tint in both zones.
        float t=smoothstep(-.285,.676,origin.y);
        col*=lerp(half3(.71,.808,.92),half3(1.11,1.025,.928),t)*(.89+.18*rise);
    }
    col=lerp(col,dot(col,half3(.23,.68,.09)).xxx,.066);
    col*=1-.238*_LMWet;
    col=lerp(col,half3(.782,.841,.866),_LMSnow*(.68+.27*height));
    o.albedo=half4(col,height*(1.-dry)*saturate((8.8-d)*.16));
    TRANSFER_SHADOW(o);
    return o;
   }
   half4 frag(F i):SV_Target {
    half shadow=SHADOW_ATTENUATION(i);
    half3 sky=lerp(half3(.343,.417,.502),half3(.256,.297,.421),_Dusk);
    sky*=lerp(1,half3(.14,.24,.355),_LMNight);
    sky=lerp(sky,half3(.537,.595,.679),_LMCloud*(1.-_LMNight));
    half direct=.192+.636*saturate(_WorldSpaceLightPos0.y);
    half transmission=0.;
    if(_LMQuality>.5){
       // Only the nearest blades need the fold light. The root is dark and
       // the thin upper half admits some light from behind, on either face.
       float3 a=cross(ddx(i.ws),ddy(i.ws));
       float3 n=a*rsqrt(max(dot(a,a),1.e-18));
       half plane=abs(dot(n,_WorldSpaceLightPos0.xyz));
       half back=saturate(dot(normalize(i.ws-_WorldSpaceCameraPos),_WorldSpaceLightPos0.xyz));
       transmission=(back*back)*(.135+.19*plane)*i.albedo.a;
       direct*=1.+.27*(plane-.5)*i.albedo.a;
    }
    half3 sun=_LightColor0.rgb*(.065+.935*shadow)*(direct+half3(1.06,1.,.61)*transmission);
    half3 col=i.albedo.rgb*(sky+sun+float3(.052,.036,.014)*_LMLit);
    return half4(aerial(col,i.ws),1);
   }
   ENDCG
  }
 }
}
