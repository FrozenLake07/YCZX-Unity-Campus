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
   struct v2f {float4 pos:SV_POSITION;float3 p:TEXCOORD0;half3 n:TEXCOORD1;float2 part:TEXCOORD2;float3 local:TEXCOORD4;SHADOW_COORDS(3)};
   v2f vert(vin v) {
    v2f o;
    o.pos=UnityObjectToClipPos(v.vertex);o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.local=v.vertex.xyz;o.n=UnityObjectToWorldNormal(v.normal);o.part=float2(v.uv.x,v.vertex.y);
    TRANSFER_SHADOW(o)
    return o;
   }
   // Object-space finish. A stationary film and uninterrupted grain survive translation/rotation.
   float cell177(float2 cell) {
       float3 h=frac(cell.xyx*float3(.1031,.1030,.0973));
       h+=dot(h,h.yzx+33.33);
       return frac((h.x+h.y)*h.z);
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
    // No dirt on the lenses or number plate. Localised grime is concentrated low down,
    // and partially washed off by rain. Frequencies above the pixel footprint fade out.
    float3 surf=i.local;
    float2 q=float2(surf.x+.713*surf.z,surf.y-.316*surf.z);
    float px=max(length(ddx(q)),length(ddy(q)));
    half glare=0.;
    float d=length(_WorldSpaceCameraPos-i.p);
    UNITY_BRANCH if(d<24. && _LMQuality>.5 && k<7){
        half weight=(1.-smoothstep(9.,24.,d));
        half orange=(cell177(floor(q*351.))-.5)*(1.-smoothstep(.0008,.0035,px));
        half grit=(cell177(floor(q*118.))-.5)*(1.-smoothstep(.0031,.0116,px));
        half band=(cell177(floor(q*32.))-.5)*(1.-smoothstep(.009,.047,px));
        half film=(1.-smoothstep(.13,.78,i.part.y+band*.167+grit*.098))*(1.-_LMWet*.578);
        half gloss=1.-film*.373;
        if(k==0){
            half3 silt=half3(.217,.162,.113);
            half dust=saturate(.141+.035*band+.122*grit+.139*orange)*film;
            base=lerp(base,silt,dust*weight);
            mirror*=lerp(1.,gloss,weight);
            exponent*=1.+weight*(.195*grit+.37*orange-.46*film);
            mip+=weight*(.227*grit+.865*film);
            glare=(.033+.018*orange)*(1.-.71*film)*weight;
        }else if(k==1){
            exponent*=1.+.25*weight*band;
            mip+=.38*weight*(.5+band);
        }else if(k==2||k==3){
            base*=1.+weight*(.35*grit+.23*orange+.11*band);
            base+=weight*film*(.006+.009*grit+.004*band);
            exponent*=1.+.35*weight*grit;
        }else{
            half stria=(cell177(float2(floor(q.x*5.),floor(q.y*475.)))-.5)*(1.-smoothstep(.00091,.004,px));
            exponent*=1.+weight*(.182*band+.62*stria-.235*film);
            mirror*=1.+weight*(.18*stria-.2*film);
            base*=1.+weight*(.073*band+.125*stria-.12*film);
        }
    }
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
    half glancing=saturate(dot(ray,light));
    col+=direct*glare*pow(glancing,59.)*(.5+.5*fres);
    return half4(aerial(col*occ,i.p),1);
   }
   ENDCG
  }
  UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
