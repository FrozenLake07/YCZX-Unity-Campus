Shader "Luming/RoomClock" {
    Properties {
        [HideInInspector] _LMClockBits ("Segments", Vector) = (119,119,119,119)
    }
    SubShader {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+2" "DisableBatching"="True" }
        Pass {
            Tags { "LightMode"="ForwardBase" }
            Cull Back
            ZWrite On
            ZTest LEqual
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "../Shaders/Luming.cginc"
            float4 _LMClockBits;

            struct appdataClock {
                float4 vertex : POSITION;
                float2 kind : TEXCOORD0;
                float3 center : TEXCOORD1;
            };
            struct v2fClock {
                float4 pos : SV_POSITION;
                half3 tint : TEXCOORD0;
            };
            v2fClock vert(appdataClock v) {
                v2fClock o;
                // Unity culls the whole building first. Cull complete clocks here
                // at the layer 16 limits so distant clocks never lose their cases.
                float3 delta=v.center-_WorldSpaceCameraPos;
                float range=_LMQuality < .5 ? 10 : _LMQuality < 1.5 ? 16 : 21;
                if(dot(delta,delta)>range*range) {
                    o.pos=float4(0,0,0,1);
                    o.tint=0;
                    return o;
                }
                float3 p=v.vertex.xyz;
                // Each lit segment corresponds to a bit in one decimal digit.
                if(v.kind.x < 3.5) {
                    float mask = v.kind.x < 1.5
                        ? (v.kind.x < .5 ? _LMClockBits.x : _LMClockBits.y)
                        : (v.kind.x < 2.5 ? _LMClockBits.z : _LMClockBits.w);
                    if(frac(mask*v.kind.y) < .5) {
                        o.pos=float4(0,0,0,1);
                        o.tint=0;
                        return o;
                    }
                }
                half3 c=half3(1,.02537,.02095)*2.2;
                float3 world=mul(unity_ObjectToWorld,float4(p,1)).xyz;
                o.pos=UnityWorldToClipPos(world);
                o.tint=aerial(c,world);
                return o;
            }
            half4 frag(v2fClock i):SV_Target {return half4(i.tint,1);}
            ENDCG
        }
    }
    Fallback Off
}
