Shader "Luming/Glazing" {
SubShader {
 Tags {"RenderType"="Transparent" "Queue"="Transparent"}
 ZWrite Off Cull Back Blend SrcAlpha OneMinusSrcAlpha
 Pass {
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #include "Luming.cginc"
  SamplerState lm_linear_clamp_sampler;
  #include "Facade15.cginc"

  float3 _Solar;
  struct v2f { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; half3 tint:COLOR; };
  v2f vert(float4 vertex:POSITION,half4 col:COLOR) {
    v2f o;
    o.pos=UnityObjectToClipPos(vertex);
    o.ws=mul(unity_ObjectToWorld,vertex).xyz;
    o.tint=GammaToLinearSpace(col.rgb);
    return o;
  }

  float coverAt(float3 w) {
    float h=tex2Dlod(_LMRoof,float4(mapUV(w),0,0)).r*63.75-8;
    return smoothstep(-1.6,2.3,h-w.y);
  }
  half4 frag(v2f i):SV_Target {
    float3 p=i.ws, delta=_WorldSpaceCameraPos-p;
    float dist=max(.01,length(delta));
    float3 v=delta/dist;
    float3 dx=ddx(p),dy=ddy(p);
    float3 n=normalize(cross(dy,dx));
    n=dot(n,v)<0 ? -n : n;
    float facing=saturate(dot(n,v));
    float f=pow(1-facing,3.32);
    float wet=0, streak=0;
    float3 tangent=float3(-n.z,0,n.x);
    float side=dot(p,tangent);
    UNITY_BRANCH if(_LMQuality>.5 && dist<37 && abs(n.y)<.85) {
        // Very weak long-wave optical distortion on vertically mounted panels.
        float amplitude=.0026*(1-smoothstep(20,37,dist));
        float2 bend=sin(float2(side*2.31+p.y*.5,p.y*2.74-side*.41));
        n=normalize(n+amplitude*(tangent*bend.x+float3(0,bend.y,0)));
        UNITY_BRANCH if(_LMWet>.42 && dist<13) {
            float outside=1-coverAt(p+n*.92+float3(0,1.5,0));
            wet=outside*smoothstep(.42,.98,_LMWet)*(1-smoothstep(6,13,dist));
            float x=side*8.6;
            float seed=frac(52.982*frac(floor(x)*.06711056));
            float y=frac(p.y*.93+seed*9.12+_Time.y*(.09+.25*seed));
            float w=abs(frac(x)-.5+.17*sin(seed*24+p.y*3.2));
            float pixel=8.6*max(abs(dot(dx,tangent)),abs(dot(dy,tangent)));
            streak=(1-smoothstep(.012,.04+min(.16,pixel),w))*
                    (1-smoothstep(.025,.47,y))*smoothstep(0,.018,y);
            streak*=smoothstep(.4,.86,seed)*(1-smoothstep(.08,.37,pixel))*wet;
            n=normalize(n+.056*streak*tangent);
        }
    }

    float3 r=reflect(-v,n);
    half outer,clearSky;
    half3 env=lmReflection(p,n,r,dist,outer,clearSky);

    // Absorption and reflection are separate. Alpha attenuates the opaque
    // room. The source colour is pre-divided because Blend uses SrcAlpha.
    half view=1.-facing;
    half nearFace=1.-smoothstep(.6,2.8,dist);
    half front=outer*(1.-nearFace*.69);
    half reflection=lerp(.053,.147,front);
    reflection=lerp(reflection,.697,f);
    half absorption=lerp(.061,.273,front)*(1.-.74*f);
    half coating=1.-exp2(-.87*view);
    absorption+=.027*coating+.012*wet;
    half alpha=min(.96,reflection+absorption+.16*streak);
    half3 tint=lerp(half3(.91,.977,.966),sqrt(i.tint),.126);
    half3 reflected=env*tint*reflection;
    // The edge of a panel retains a faint green hue without lighting the
    // room from inside or tinting the distant glazing cyan in direct sun.
    half3 scatter=half3(.006,.012,.011)*(.43+view)*(.94-.87*_LMNight);
    scatter+=streak*half3(.092,.109,.112)*(1.-.71*_LMNight);
    float sun=saturate(dot(r,_Solar));
    float glint=(pow(sun,760)*1.42+.068*pow(sun,81))*
                _LMOrb*(1.-.95*_LMCloud)*clearSky*lerp(.24,1.,front);
    reflected+=glint*lerp(half3(1,.89,.716),half3(.028,.042,.068),_LMNight);
    return half4(aerial((reflected+scatter)/alpha,p),alpha);
  }
  ENDCG
 }
}
}
