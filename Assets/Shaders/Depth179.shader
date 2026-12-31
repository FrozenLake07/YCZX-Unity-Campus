Shader "Luming/Depth179" {
    SubShader {
        Tags { "Queue"="Geometry-25" "RenderType"="Opaque" "DisableBatching"="True" }
        Pass {
            Tags { "LightMode"="Always" }
            // Positive bias is away from the eye. Original visible triangles
            // have the final say at transitions, slivers, seams and MSAA edges.
            ColorMask 0
            ZTest LEqual
            ZWrite On
            Cull Off
            Offset 0.35, 2
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 vert(float4 v:POSITION) : SV_POSITION {return UnityObjectToClipPos(v);}
            float4 frag() : SV_Target {return 0.;}
            ENDCG
        }
    }
    Fallback Off
}
