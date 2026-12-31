Shader "Luming/Flight1710" {
 SubShader {
  Tags { "RenderType"="Opaque" "Queue"="Geometry" }
  Cull Off
  CGINCLUDE
    #include "../Shaders/Luming.cginc"
    #include "../Shaders/Grove.cginc"
    UNITY_INSTANCING_BUFFER_START(Flight)
      UNITY_DEFINE_INSTANCED_PROP(float4,_LeafFlight1710)
    UNITY_INSTANCING_BUFFER_END(Flight)
    struct InFlight {
       float4 vertex:POSITION;
       float3 normal:NORMAL;
       float4 tissue:TEXCOORD0;
       UNITY_VERTEX_INPUT_INSTANCE_ID
    };
    float4 state1710(){
       return UNITY_ACCESS_INSTANCED_PROP(Flight,_LeafFlight1710);
    }
  ENDCG
  Pass {
    Tags {"LightMode"="ForwardBase"}
    CGPROGRAM
    #pragma target 3.5
    #pragma multi_compile_instancing
    #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
    #pragma vertex airVert
    #pragma fragment airFrag
    struct Fragment1710 {
        float4 pos:SV_POSITION;
        float3 place:TEXCOORD0;
        half4 relief:TEXCOORD1;
        half3 normal:TEXCOORD2;
        half4 state:TEXCOORD3;
        SHADOW_COORDS(4)
    };
    Fragment1710 airVert(InFlight v) {
        UNITY_SETUP_INSTANCE_ID(v);
        Fragment1710 o;
        o.pos=UnityObjectToClipPos(v.vertex);
        o.place=mul(unity_ObjectToWorld,v.vertex).xyz;
        o.normal=UnityObjectToWorldNormal(v.normal);
        o.relief=v.tissue;
        o.state=state1710();
        TRANSFER_SHADOW(o)
        return o;
    }
    half4 airFrag(Fragment1710 i):SV_Target {
        if(i.state.y<.99998)clip(i.state.y-stipple(i.pos.xy));
        half3 N=normalize(i.normal);
        float3 eyeDelta=_WorldSpaceCameraPos-i.place;
        half3 V=eyeDelta*rsqrt(max(dot(eyeDelta,eyeDelta),1.e-5));
        half front=dot(N,V)>.0?1.:0.;
        N*=front*2.-1.;
        half3 L=_WorldSpaceLightPos0.xyz;
        half3 H=L+V;
        H*=rsqrt(max(dot(H,H),.00012));
        int type=int(i.relief.w+.5);
        half u=i.relief.x,t=i.relief.y,g=i.relief.z;
        half dye=i.state.x;
        half bed=i.state.z;
        half3 c;
        if(type<3) {
            // Mature pigment between a curling tip, body and mid-rib.
            half cool=saturate(dye+.225*(t-.49)-.079*abs(u));
            if(type==0)c=lerp(half3(.18,.047,.009),half3(.806,.423,.046),cool);
            else if(type==1)c=lerp(half3(.245,.049,.013),half3(.654,.381,.072),cool);
            else c=lerp(half3(.285,.009,.008),half3(.808,.093,.012),cool);
            c=lerp(c,lerp(half3(.104,.172,.019),half3(.362,.282,.047),cool),i.state.w);
            half rib=saturate(1.-abs(u)*93.);
            half veins=pow(saturate(g-.012),5.);
            c*=.848+.184*g+.122*(1.-front);
            c=lerp(c,c*half3(1.321,1.45,1.15)+half3(.068,.017,.006),saturate(.73*rib+veins));
        }else{
            half edge=saturate(.83*t+.231*abs(u)+.187*dye);
            if(type==3)c=lerp(half3(.607,.114,.208),half3(.998,.793,.843),edge);
            else if(type==4)c=lerp(half3(.814,.589,.657),half3(.991,.934,.891),edge);
            else if(type==5)c=lerp(half3(.323,.147,.479),half3(.837,.713,.925),edge*.63+.37*dye);
            else c=lerp(half3(.274,.014,.024),half3(.858,.129,.19),edge);
            half stria=cos(78.*u+1.763*g+2.53*t);
            c*=.936+.068*g+.028*stria;
        }
        half wet=saturate(_LMWet);
        half gleam=pow(saturate(dot(N,H)),lerp(21.,73.,wet));
        half cosine=dot(N,L);
        half seen=SHADOW_ATTENUATION(i);
        half trans=(type<3?.354:.638)*saturate(.142-cosine)*(.741+1.28*pow(saturate(-dot(V,L)),4.));
        half3 sky=groveSky(saturate(.639+.316*N.y));
        half3 sun=_LightColor0.rgb*seen;
        half3 color=c*(.963-.108*wet)*(sky*(.927-.228*bed)+sun*(.081+.843*saturate(cosine)+trans*(1.-bed)));
        color+=sun*gleam*(.033+.056*wet)*saturate(cosine);
        return half4(aerial(color,i.place),1.);
    }
    ENDCG
  }
  Pass {
    Tags {"LightMode"="ShadowCaster"}
    CGPROGRAM
    #pragma target 3.5
    #pragma multi_compile_instancing
    #pragma multi_compile_shadowcaster
    #pragma vertex shadeVert
    #pragma fragment shadeFrag
    float4 shadeVert(InFlight v):SV_POSITION {
        UNITY_SETUP_INSTANCE_ID(v);
        if(state1710().y<.487)return 0.;
        float4 p=UnityObjectToClipPos(v.vertex);
        return abs(UNITY_MATRIX_P._m33)>.5?UnityApplyLinearShadowBias(p):p;
    }
    half4 shadeFrag():SV_Target {return 0.;}
    ENDCG
  }
 }
}

