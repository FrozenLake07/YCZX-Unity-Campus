Shader "Luming/WeatherParticle" {
 SubShader {
  Tags { "RenderType"="Transparent" "Queue"="Transparent-2"
         "IgnoreProjector"="True" "DisableBatching"="True" }
  Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
  Pass {
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"

   // Shared with the climate surface shader. One texel represents 25 cm.
   sampler2D _LMRoof;
   float4 _WXParams; // unscaled time, snow, night, camera sheltered
   float4 _WXGust;   // integrated horizontal displacement, instantaneous wind
   float4 _WXVolume; // horizontal span, vertical span, minimum half-width, quality
   struct Seed {
    float4 phase : POSITION;
    float2 corner : TEXCOORD0;
    float4 r : COLOR;
   };
   struct Flake {
    float4 pos : SV_POSITION;
    half2 uv : TEXCOORD0;
    half4 tint : COLOR0;
    half softness : TEXCOORD1;
   };

   float roof(float2 xz) {
    float2 uv = xz * (1.0 / 512.0) + float2(.5, .59375);
    return tex2Dlod(_LMRoof, float4(uv, 0, 0)).r * 63.75 - 8;
   }

   Flake vert(Seed v) {
    Flake o;
    float t = _WXParams.x;
    float snow = _WXParams.y;
    float4 r = v.r;
    float3 center = _WorldSpaceCameraPos;
    float3 span = _WXVolume.xyx;
    float speed = lerp(8.4 + 3.8*r.x, .69 + .91*r.x, snow);
    float factor = .82 + .36*r.y;
    float2 sway = 0;
    if (snow > .5) {
     float phase = t * (.89 + .74*r.z);
     sway = (.095 + .21*r.w) * float2(sin(phase + 6.283185*r.y), cos(1.275*phase + 6.283185*r.x));
    }
    float2 drift = _WXGust.xy * factor + sway;
    float3 displacement = float3(drift.x, -speed*t, drift.y);
    // Wrap in world coordinates. Turning the camera cannot drag the flakes
    // along, and looking down from the upper levels still reveals the weather.
    float3 local = frac(v.phase.xyz + (displacement - center) / span + .5) - .5;
    float3 world = center + local * span;
    float3 view = mul(UNITY_MATRIX_V, float4(world, 1)).xyz;
    float range = length(local * span);
    float attenuation = 1 - smoothstep(.35, .495, length(local.xz));
    attenuation *= 1 - smoothstep(.414, .498, abs(local.y));
    attenuation *= smoothstep(.505 + _WXParams.w*.355, 1.45, range);
    attenuation *= smoothstep(.24, .69, -view.z);

    // The highest collider in each roof cell shadows all lower floors, not
    // just the current room. Take another sample behind the tip of the streak.
    float h = roof(world.xz);
    float2 wind = _WXGust.zw * factor;
    if (_WXVolume.w > .5 || _WXParams.w > .5) {
     h = max(h, roof(world.xz - wind*.045));
    }
    if (_WXParams.w > .5) {
     // Conservative edge near covered walks and window recesses.
     h = max(h, roof(world.xz + float2(.112, -.087)));
     h = max(h, roof(world.xz + float2(-.112, .087)));
    }
    attenuation *= smoothstep(.075, .24, world.y - h);
    float unit = max(.00025, -2 * view.z / max(1., _ScreenParams.y * abs(UNITY_MATRIX_P._m11)));
    float minimum = unit * _WXVolume.z;
    float2 q = v.corner;
    float3 color;
    float opacity;
    if (snow > .5) {
     float angle = 6.283185*r.w + t*(r.x-.5)*3.65;
     float s, c;
     sincos(angle, s, c);
     float flutter = .64 + .36*abs(sin(1.6*angle + 3.4*r.z));
     float size = max(.0025 + .0074*r.y*r.y, 1.06*minimum);
     float2 offset = q * float2(1., flutter) * size;
     view.xy += float2(c*offset.x-s*offset.y, s*offset.x+c*offset.y);
     color = lerp(float3(1.067,1.095,1.123),float3(.30,.39,.52),_WXParams.z);
     opacity = (.40 + .39*r.z) * flutter;
     o.softness = saturate(.31 + (range-2.)*.104 + .36*r.w);
    } else {
     float3 velocity = mul((float3x3)UNITY_MATRIX_V, float3(wind.x, -speed, wind.y));
     // Project the actual wind velocity, including foreshortening with pitch.
     float2 motion = velocity.xy + velocity.z*view.xy/max(.25,-view.z);
     float2 right = float2(-motion.y, motion.x) * rsqrt(max(.00001,dot(motion,motion)));
     float width = max(.0029 + .0038*r.w,minimum);
     view.xy += right * q.x * width;
     view -= velocity * ((q.y+1)*.5) * (.0125+.017*r.z);
     opacity = (.245+.29*r.w) * lerp(1,.71,saturate(range*.087));
     color = lerp(float3(.704,.842,.965),float3(.173,.259,.353),_WXParams.z);
     o.softness = r.z;
    }
    o.pos = UnityViewToClipPos(view);
    o.uv = q;
    o.tint = half4(color, opacity * attenuation);
    return o;
   }

   half4 frag(Flake i) : SV_Target {
    half2 uv = i.uv;
    half alpha;
    if (_WXParams.y > .5) {
     // A soft six-fold edge on nearby flakes, merging into distant pinpoints.
     half r2 = dot(uv,uv);
     half arm = abs(uv.x*(uv.x*uv.x-3*uv.y*uv.y));
     half falloff = saturate(1 - r2);
     half petals = saturate(1.40 - 2.45*r2 + 1.15*arm);
     alpha = lerp(petals, falloff*falloff, i.softness) * saturate(falloff*5);
    } else {
     half core = saturate(1 - uv.x*uv.x);
     half age = uv.y*.5 + .5;
     alpha = core*core * (1 - age*age) * saturate(age*15);
    }
    return half4(i.tint.rgb, alpha*i.tint.a);
   }
   ENDCG
  }
 }
}
