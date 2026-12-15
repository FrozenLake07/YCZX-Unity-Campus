Shader "Luming/Print17" {
 Properties { _MainTex ("Print",2D)="white"{} }
 SubShader {
  Tags {"Queue"="Geometry" "RenderType"="Opaque"}
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   sampler2D _MainTex;
   float _LMNight;
   struct outp {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   outp vert(float4 p:POSITION,float2 uv:TEXCOORD0){outp o;o.pos=UnityObjectToClipPos(p);o.uv=uv;return o;}
   half4 frag(outp i):SV_Target {
    float2 d=min(i.uv,1-i.uv);
    half3 c=min(d.x,d.y)<0?half3(.86,.848,.81):tex2D(_MainTex,i.uv).rgb;
    return half4(c*half3(.915,.91,.89)*(1-.29*_LMNight),1);
   }
   ENDCG
  }
 }
}
