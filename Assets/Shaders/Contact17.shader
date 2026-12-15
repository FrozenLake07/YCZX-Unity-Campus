Shader "Luming/Contact17" {
 SubShader {
  Tags {"Queue"="Transparent-15" "RenderType"="Transparent"}
  Pass {
   Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   struct app {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
   app vert(float4 p:POSITION,float2 uv:TEXCOORD0){app o;o.pos=UnityObjectToClipPos(p);o.uv=uv;return o;}
   half4 frag(app i):SV_Target {
    float2 d=abs(i.uv-.5)*float2(3.18,5.85);
    float a=1-smoothstep(-.49,.55,length(max(d-float2(.735,2.02),0))-.125);
    float b=1-smoothstep(.09,.344,length((d-float2(.8,1.35))*float2(1,1.26)));
    return half4(.011,.012,.016,.55*a+.38*b);
   }
   ENDCG
  }
 }
}
