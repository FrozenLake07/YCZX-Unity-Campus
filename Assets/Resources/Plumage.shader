Shader "Luming/Plumage" {
    SubShader{
        Tags {"RenderType"="Opaque" "Queue"="Geometry"}
        Cull Off
        Pass {
            Tags {"LightMode"="ForwardBase"}
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "../Shaders/Luming.cginc"
            struct attr {float4 vertex:POSITION;half3 normal:NORMAL;half4 color:COLOR;};
            struct io{float4 pos:SV_POSITION;float3 ws:TEXCOORD0;half3 normal:TEXCOORD1;half3 base:COLOR0;SHADOW_COORDS(2)};
            io vert(attr v){
                io o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.ws=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.base=GammaToLinearSpace(v.color.rgb);
                TRANSFER_SHADOW(o);
                return o;
            }
            half4 frag(io i):SV_Target{
                half3 N=normalize(i.normal);
                half3 V=normalize(_WorldSpaceCameraPos-i.ws);
                N=dot(N,V)<0?-N:N;
                half3 L=_WorldSpaceLightPos0.xyz;
                half f=saturate(dot(N,L)*.76+.24);
                half grazing=1-saturate(dot(N,V));
                half edge=grazing*grazing*grazing;
                // Preserve the source vertex paint, including the red bill and
                // pale down. The adult's contour feathers catch a cooler rim.
                half darkWing=1-saturate(dot(i.base,half3(.85,1.95,.52)));
                half soaked=max(saturate((-.215-i.ws.y)*10),.65h*saturate(_LMWet));
                half spec=pow(saturate(dot(normalize(L+V),N)),30);
                half3 fill=lerp(half3(.235,.218,.189),half3(.395,.495,.63),saturate(N.y*.5+.5));
                half3 key=_LightColor0.rgb*SHADOW_ATTENUATION(i);
                half3 shade=lerp(half3(1,1,1),half3(.18,.26,.42),_LMNight);
                half3 albedo=i.base*(1-.078h*soaked);
                half3 col=albedo*(fill*shade+f*key);
                col+=spec*f*key*(.032h+.037h*darkWing+.043h*soaked);
                half3 rim=lerp(half3(.041,.037,.028),half3(.019,.026,.037),darkWing);
                col+=edge*(rim*shade+(.047h+.026h*soaked)*f*key);
                return half4(aerial(col,i.ws),1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
