Shader "Luming/Light" {
SubShader {Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #include "Luming.cginc"
  #include "DaySky178.cginc"
 struct v2f{float4 pos:SV_POSITION;float3 d:TEXCOORD0;};
 v2f vert(float4 vertex:POSITION){v2f o;o.pos=UnityObjectToClipPos(vertex);o.d=vertex.xyz;return o;}
 float3 _Solar;
 half4 frag(v2f i):SV_Target{
    float3 d=normalize(i.d);
    float g=saturate(dot(_Solar,d));
    half3 sun=lerp(half3(1,.813,.591),half3(.26,.395,.59),_LMNight);
    half3 c=SkyLight(d)+sun*(pow(g,56)*.33+pow(g,440)*.55+smoothstep(.999915,.999975,g)*4)*pow(1-_LMCloud,2)*_LMOrb;
    if(_LMNight>.13 && _LMCloud<.9 && d.y>.065){
       float2 p=d.xz/max(.09,.23+d.y)*155;
       float2 q=floor(p);
       float seed=frac(52.982*frac(dot(q,float2(.06711,.005837))));
       float lum=smoothstep(.978,1,seed)*saturate(1-length(frac(p)-.5)*5.4)*smoothstep(.079,.42,d.y);
       c+=lum*.65*_LMNight*(1-_LMCloud);
    }
    return half4(c,1);
 }
 ENDCG
 }
}
}
