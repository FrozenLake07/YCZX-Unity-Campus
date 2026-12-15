Shader "Luming/Motor17" {
 Properties { _Body ("Clearcoat base",Vector)=(.25,.29,.34,1) }
 SubShader {
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Cull Off
  Pass {
   Tags {"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #include "Luming.cginc"
   Texture2DArray _LMGlass;
   float _LMGlassReady;
   SamplerState lm_linear_clamp_sampler;
   half4 _Body;
   struct vin {float4 vertex:POSITION;float3 normal:NORMAL;float2 uv:TEXCOORD0;};
   struct v2f {float4 pos:SV_POSITION;float3 p:TEXCOORD0;half3 n:TEXCOORD1;float2 part:TEXCOORD2;SHADOW_COORDS(3)};
   v2f vert(vin v) {
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=UnityObjectToWorldNormal(v.normal);o.part=float2(v.uv.x,v.vertex.y);
    TRANSFER_SHADOW(o)
    return o;
   }
   half4 frag(v2f i):SV_Target {
    float3 eye=normalize(_WorldSpaceCameraPos-i.p);
    float3 n=normalize(i.n+float3(0,.00001,0));
    if(dot(eye,n)<0)n=-n;
    float3 ray=reflect(-eye,n);
    float3 light=normalize(_WorldSpaceLightPos0.xyz);
    float fres=pow(1-saturate(dot(eye,n)),4);
    half shadow=SHADOW_ATTENUATION(i);
    int k=(int)(i.part.x+.5);
    half3 base=_Body.xyz;
    half mirror=.107+.47*fres;
    float exponent=213;
    float mip=2.1;
    if(k==1){base=half3(.009,.019,.025);mirror=.275+.475*fres;exponent=440;mip=.92;}
    if(k==2){base=.009;mirror=.018+.037*fres;exponent=46;mip=4;}
    if(k==3){base=half3(.023,.022,.022);mirror=.013+.024*fres;exponent=19;mip=5;}
    if(k==4){base=.223;mirror=.58+.24*fres;exponent=315;mip=1.33;}
    if(k==5){base=.071;mirror=.16;exponent=76;}
    if(k==6){base=half3(.52,.589,.663);mirror=.49;exponent=385;}
    if(k==7){base=half3(.56,.009,.009);mirror=.15;}
    if(k==8){base=half3(.81,.24,.015);}
    if(k==9){base=half3(.014,.08,.26);mirror=.076;}
    if(k==10){base=.746;mirror=.05;}
    if(k==11){base=half3(.123,.004,.002);}
    float2 uv=.5+float2(atan2(ray.z,ray.x)*.159154943,asin(clamp(ray.y,-.99999,.99999))*.318309886);
    float index=i.p.x< -128 ? 9 : i.p.x>193 ? 10:8;
    half4 a=0;
    if(_LMGlassReady>.5)a=_LMGlass.SampleLevel(lm_linear_clamp_sampler,float3(uv,index),mip);
    half3 env=a.rgb*(1.-.965*_LMNight)+SkyLight(ray)*(1.-a.a);
    env=lerp(half3(.126,.112,.103)*(1-.94*_LMNight),env,smoothstep(-.82,-.06,ray.y));
    half occ=.39+.61*smoothstep(.035,.58,i.part.y);
    float sky=.29+.16*n.y;
    half3 direct=_LightColor0.rgb*(.76*shadow);
    half3 col=base*(sky*half3(.95,.99,1.05)*(1-.89*_LMNight)+direct*saturate(dot(n,light)));
    col+=env*mirror*(.73+.21*_LMWet);
    col+=direct*pow(saturate(dot(ray,light)),exponent)*mirror*7;
    return half4(aerial(col*occ,i.p),1);
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
