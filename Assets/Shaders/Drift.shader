Shader "Luming/Drift" {
 Properties {
   [NoScaleOffset] _LM177Layers ("Seasonal relief · linear",2DArray)=""{}
 }
 SubShader {
  Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest"}
  Cull Off
  Pass {
   Tags {"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma multi_compile_instancing
   #include "Luming.cginc"
   #include "Grove.cginc"
   #include "LotusSeason.cginc"
   UNITY_DECLARE_TEX2DARRAY(_LM177Layers);
   struct Vin { float4 vertex:POSITION; float4 tint:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Plate {
     float4 pos:SV_POSITION;
     float3 relative:TEXCOORD0;
     half4 tint:COLOR;
     SHADOW_COORDS(1)
   };
   Plate vert(Vin v){
     UNITY_SETUP_INSTANCE_ID(v);
     Plate o;o.pos=UnityObjectToClipPos(v.vertex);
     if(!lmFloweringVisible(v.tint.a,_LMSeason))o.pos=0.;
     o.tint=v.tint;
     o.relative=mul(unity_ObjectToWorld,v.vertex).xyz-_WorldSpaceCameraPos;
     TRANSFER_SHADOW(o);
     return o;
   }
   half4 frag(Plate i):SV_Target {
     // All triangles in this pass carry per-corner UVs. Use the same threshold
     // for visible pixels, depth and the paired shadow caster.
     float2 uv=i.tint.rg;
     float3 p=i.relative;
     float2 gx=ddx(uv),gy=ddy(uv);
     float3 dx=ddx(p),dy=ddy(p);
     half4 field=UNITY_SAMPLE_TEX2DARRAY(_LM177Layers,float3(uv,6.));
     clip(field.b-.472);
     half sh=SHADOW_ATTENUATION(i);
     bool blossom=i.tint.a*255.<188.5;
     half shade=saturate(.604*i.tint.b+.745*field.a-.147);
     half3 petal=lerp(half3(.735,.287,.431),half3(.998,.835,.87),shade);
     half3 plane=lerp(half3(.156,.045,.012),half3(.704,.367,.056),shade);
     half3 b=(blossom?petal:plane)*(.794+.365*field.a);
     half rough=blossom?.565+.153*shade:.744-.16*shade;
     float signDet=sign(gx.x*gy.y-gx.y*gy.x);
     float3 u=(gy.y*dx-gx.y*dy)*signDet;
     float3 v=(gx.x*dy-gy.x*dx)*signDet;
     u*=rsqrt(max(1.e-20,dot(u,u)));
     v*=rsqrt(max(1.e-20,dot(v,v)));
     float3 normal=cross(dy,dx);
     normal*=rsqrt(max(1.e-27,dot(normal,normal)));
     if(dot(normal,p)>0.)normal=-normal;
     half3 n=normalize(normal+(u*(field.r-.5)+v*(field.g-.5))*1.454);
     int qa=(int)(_LMTest17+.5);
     if(qa>=11&&qa<=13)return foliageCheck(qa,n,sh);
     half wet=saturate(_LMWet*(1.-_LMSnow));
     half frost=saturate(_LMSnow*(n.y*.83+.26));
     b=lerp(b*(1.-.17*wet),half3(.73,.772,.81),frost);
     rough=lerp(rough,.288,wet);
     if(qa==3)return half4(b,1.);
     if(qa==4)return half4(rough.xxx,1.);
     if(qa==5)return half4(n*.5+.5,1.);
     if(qa==8)return half4(frac(uv*4.),.3,1.);
     if(qa==1)b=.38;
     half3 sun=_LightColor0.rgb*(.14+.86*sh);
     half3 l=_WorldSpaceLightPos0.xyz;
     half3 eye=normalize(-p);
     half3 h=eye+l;h*=rsqrt(max(.0001,dot(h,h)));
     half diffuse=.216+.671*abs(dot(n,l));
     half glint=pow(saturate(dot(n,h)),lerp(87.,12.,rough))*(.027+.076*wet);
     half3 light=groveSky(saturate(n.y*.5+.5))*.77+sun*diffuse;
     return half4(aerial(b*light+glint*sun,p+_WorldSpaceCameraPos),1.);
   }
   ENDCG
  }
  Pass {
   Tags {"LightMode"="ShadowCaster"}
   AlphaToMask Off Cull Off
   ZWrite On ZTest LEqual
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_shadowcaster
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "LotusSeason.cginc"
   UNITY_DECLARE_TEX2DARRAY(_LM177Layers);
   float _LMSeason;
   struct Vin {float4 vertex:POSITION;float4 tint:COLOR0;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct ShadowPlate {float4 pos:SV_POSITION;float2 motif:TEXCOORD0;};
   ShadowPlate vert(Vin v){
     UNITY_SETUP_INSTANCE_ID(v);
     ShadowPlate o;
     o.motif=v.tint.rg;
     o.pos=UnityApplyLinearShadowBias(UnityObjectToClipPos(v.vertex));
     if(!lmFloweringVisible(v.tint.a,_LMSeason))o.pos=0.;
     return o;
   }
   float4 frag(ShadowPlate i):SV_Target{
     clip(UNITY_SAMPLE_TEX2DARRAY(_LM177Layers,float3(i.motif,6.)).b-.472);
     return 1;
   }
   ENDCG
  }
 }
}
