Shader "Luming/Lake" {
SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry+15"}
 Cull Off ZWrite On
 Pass {
  Tags {"LightMode"="ForwardBase"}
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #include "Luming.cginc"
  #include "DaySky178.cginc"
  #include "LakeContact.cginc"

  sampler2D _LakeMirror, _WaterSlope, _WaterBank;
  float4x4 _WaterCapture;
  float _MirrorReady, _WaterHeight, _WaterMapReady;
  struct v2f { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; };
  v2f vert(float4 vertex:POSITION) {
    v2f o;
    o.pos=UnityObjectToClipPos(vertex);
    o.ws=mul(unity_ObjectToWorld,vertex).xyz;
    return o;
  }

  // A jittered and independently phased drop in each cell, fading out before
  // reaching the cell edge. No sheet of droplets during the mist preset.
  float3 drop(float2 uv,float time) {
    float2 cell=floor(uv);
    float3 v=frac(cell.xyx*float3(.1031,.1030,.0973));
    v+=dot(v,v.yzx+33.33);
    float3 seed=frac((v.xxy+v.yzz)*v.zyx);
    float age=frac(time*(.79+seed.y*.31)+seed.z);
    float2 r=frac(uv)-.5-.21*(seed.xy-.5);
    float d=sqrt(dot(r,r)+.00001);
    float s=d-.296*age;
    float a=saturate(1-abs(s)*9.5);
    float pulse=(1-age)*smoothstep(0,.095,age);
    float lift=a*a*sin(s*78)*pulse;
    float crest=(1-smoothstep(.006,.034,abs(s)))*pulse;
    return float3(r*(lift/d),crest);
  }

  half4 frag(v2f i):SV_Target {
    float2 p=i.ws.xz;
    float3 ray=_WorldSpaceCameraPos-i.ws;
    float dist=max(.01,length(ray));
    float3 view=ray/dist;
    float lake=p.y < -143 ? 1 : 0;
    float pond=(p.y < 0 && p.y > -143) ? 1 : 0;
    float level=lake>.5 ? -.322 : (pond>.5 ? -1.424 : -.590);
    float t=_Time.y;
    float rain=smoothstep(.25,.95,_LMWet);
    float2 footprint=max(abs(ddx(p)),abs(ddy(p)));
    float filterWidth=max(footprint.x,footprint.y);

    // The cross walk cuts the mirror pool into four 8.093 m square basins.
    float edge=2.25;
    UNITY_BRANCH if(pond>.5) {
        float2 a=abs(abs(p-float2(0,-108.765))-4.98553);
        edge=max(0.,min(4.04654-max(a.x,a.y),length(p-float2(0,-108.765))-3.6035));
    } else if(lake>.5) {
        float2 bankUV=(p-float2(27,-237))*float2(1./48.,1./88.);
        edge=2.25*(1-_WaterMapReady*tex2Dlod(_WaterBank,float4(bankUV,0,0)).r);
    } else {
        edge=max(0,5.5-abs(p.y-78));
    }
    float shore=1-smoothstep(.025,lerp(1.54,.77,pond),edge);
    float rim=1-smoothstep(.015,lerp(.29,.105,pond),edge);

    // Two non-collinear, independently advected slope fields. The filter's
    // mip level follows the projected footprint, including grazing angles.
    float2 uv=p*(.091+.041*pond);
    float2 crossUV=float2(.8*p.x+.6*p.y,-.6*p.x+.8*p.y)*.159;
    float rate=t*(1-.42*pond)*(.94+.17*_LMCloud+.19*rain);
    float2 tide=tex2D(_WaterSlope,uv*.136+frac(float2(-.003,.005)*rate)).xy*2.-1.;
    uv+=.013*tide;
    crossUV+=.009*float2(tide.y,-tide.x);
    half4 a0=tex2D(_WaterSlope,uv+frac(float2(.017,-.011)*rate))*2-1;
    half4 a1=tex2D(_WaterSlope,crossUV+frac(float2(-.018,-.022)*rate))*2-1;
    float2 slope=a0.xy*.043+
          float2(.8*a1.x-.6*a1.y,.6*a1.x+.8*a1.y)*.026;
    float micro=0, rainline=0;
    UNITY_BRANCH if(_WaterMapReady<.5) {
        // Editor preview also works without the play-mode textures.
        slope=float2(sin(dot(p,float2(3.3,6.1))+t),sin(dot(p,float2(5.1,-4.5))+1.6*t))*.012;
        a0.zw=0;
        a1.zw=0;
    }
    UNITY_BRANCH if(_LMQuality>1.5 && dist<23) {
        float2 detailUV=(uv+crossUV)*2.4+frac(float2(.02,.034)*rate);
        half2 fine=tex2Dgrad(_WaterSlope,detailUV,ddx(detailUV),ddy(detailUV)).zw*2.-1.;
        float detail=(1-smoothstep(13,23,dist))*(1-smoothstep(.029,.11,filterWidth));
        slope+=fine*(.014*detail);
        micro=fine.y*detail;
    }
    // Patches of wind move more slowly than individual capillary waves.
    float gust=1;
    UNITY_BRANCH if(_LMQuality>.5) {
        float2 swell=tide;
        gust=1+(.39*swell.x+.18*swell.y)*(1-.62*pond);
        slope+=swell*.003;
    }
    slope*=gust*(1-.747*pond)*(1-.56*shore)*(1+.32*rain);
    UNITY_BRANCH if(rain>.01 && dist<26 && _LMQuality>.5) {
        float3 rings=drop(p*1.61,t);
        if(_LMQuality>1.5) rings+=drop(float2(-p.y,p.x)*2.58+4.231,t*1.19)*.76;
        float amount=rain*(1-smoothstep(15,26,dist))*(1-smoothstep(.016,.102,filterWidth));
        slope+=rings.xy*.143*amount;
        rainline=rings.z*amount;
    }
    float feathers=0., stroke=0.;
    UNITY_BRANCH if(lake>.5) feathers=lmWaterfowl(p,filterWidth,slope,stroke);
    float3 n=normalize(float3(slope.x,1,slope.y));
    float3 reflected=reflect(-view,n);
    float3 ideal=float3(-view.x,view.y,-view.z);
    float incidence=saturate(dot(n,view));
    float fresnel=.136+.088*pond+(.83-.067*pond)*pow(1-incidence,4.21);
    fresnel*=1-.20*shore-.17*rim;

    // Reproject precisely into the view used for this capture. A reflected
    // direction perturbation gives perspective-consistent ripple distortion.
    float weight=0;
    half3 scene=0;
    UNITY_BRANCH if(_MirrorReady>.5 && abs(_WaterHeight-level)<.005) {
        float3 w=float3(p.x,level,p.y)+(reflected-ideal)*min(.34*dist,8.5);
        float4 clipPos=mul(_WaterCapture,float4(w,1));
        float2 st=clipPos.xy*(.5/max(.001,clipPos.w))+.5;
        float2 margin=min(st,1-st);
        weight=smoothstep(.001,.041,min(margin.x,margin.y))*step(.01,clipPos.w);
        scene=tex2Dlod(_LakeMirror,float4(saturate(st),0,0)).rgb;
    }
    UNITY_BRANCH if(weight<.999) {
        half3 sky=SkyLight(reflected);
        half3 distant=lerp(half3(.077,.134,.115),half3(.053,.067,.088),_Dusk);
        distant*=1-.90*_LMNight;
        half bank=1-smoothstep(-.02,.085,reflected.y);
        sky=lerp(sky,distant,bank*.46*(1-.69*_LMMist));
        scene=lerp(sky,scene,weight);
    }

    half3 deep=lerp(half3(.026,.067,.052),half3(.042,.077,.063),_Dusk);
    half3 shallow=lerp(half3(.091,.154,.116),half3(.073,.114,.095),_Dusk);
    half3 bed=lerp(deep,shallow,shore*(.82+.12*a0.z));
    // In bright cloudy summer weather the lake scatters a lot of diffuse
    // light. The separate lined basins and the clear winter lake stay dark.
    half hullOcclusion=0.;
    if(lake>.5){
        hullOcclusion=lmWaterline(p,slope);
        half summer=saturate(1.-abs(_LMSeason-1.));
        half overcast=smoothstep(.08,.58,_LMCloud);
        half daylight=(1.-_LMNight)*(1.-.78*_Dusk);
        half haze=daylight*overcast*(.074+.926*summer)*(1.-.36*rain-.31*_LMMist);
        half curl=clamp(.46*a0.z+.61*a1.w+.44*micro+.3*a1.x,-.88,.88);
        // In grey weather, soft reflections from the sky still catch on
        // the steepest facets. Sample an anisotropic footprint so small
        // glints merge smoothly at the opposite shore.
        float2 caps=float2(.62*p.x-.37*p.y,.29*p.x+.37*p.y)+tide*.043;
        half2 facets=tex2D(_WaterSlope,caps+frac(rate*float2(.071,-.064))).zw*2.-1.;
        half broken=smoothstep(.07,.56,abs(facets.x+.67*facets.y+.33*a1.w));
        half exposed=saturate(.63+1.32*tide.x+.44*a0.y);
        half3 silt=lerp(half3(.437,.451,.316),half3(.374,.424,.292),shore);
        silt*=1.+.41*curl+.042*(gust-1.)+.81*exposed*(broken-.195)*(1.-smoothstep(.046,.23,filterWidth));
        bed=lerp(bed,silt,haze);
        // Retain the mirror at grazing angles. Rough water and a diffuse
        // sky greatly reduce the coherent part of reflected light.
        half skim=smoothstep(.021,.105,view.y);
        fresnel*=1.-.819*haze*skim*(1.-.88*max(hullOcclusion,feathers));
    }
    if(pond>.5){
        // Refraction of the submerged stone bed and the wall's soft penumbra.
        float2 floorPos=p-.23*view.xz+(slope+.005*a1.zw)*.56;
        float2 joint=abs(frac((floorPos+float2(0.,108.765))/.6+.5)-.5);
        float tileJoint=1.-smoothstep(.002,.008+filterWidth*1.34,min(joint.x,joint.y));
        float current=saturate(.63+.31*a0.w-.19*a1.z+.25*micro);
        float light=pow(current,7.)*(1.-_LMCloud)*(1.-_LMNight);
        bed=half3(.024,.063,.051)*(.91+.106*current+.15*a1.z-.11*tileJoint+.17*light);
        bed*=lerp(.42,1.,smoothstep(.013,1.28,edge));
        fresnel*=.92+.12*saturate(edge);
    }
    // A darker contact strip immediately at the masonry / soil and a narrow
    // brighter line of moving water just beyond it. No white surf on a lake.
    float thread=1-smoothstep(.018,.090+filterWidth*.38,abs(edge-.154-.029*a1.z));
    thread*=1-smoothstep(.08,.32,filterWidth);
    bed*=1-.30*rim+.12*thread+.034*a0.z+.021*a1.w+.023*micro;
    bed*=lerp(half3(1,1,1),half3(.12,.197,.31),_LMNight);
    bed*=1-.16*_LMCloud+.035*_LMSnow;
    half3 color=lerp(aerial(bed,i.ws),scene*half3(.873,.93,.899),fresnel);
    color+=half3(.142,.15,.149)*stroke*(1.-.91*_LMNight);
    color*=1.-.667*max(hullOcclusion,feathers);
    color+=half3(.075,.093,.108)*rainline*(1-.85*_LMNight);
    float sun=saturate(dot(reflected,_WorldSpaceLightPos0.xyz));
    float shine=.117*pow(sun,74)+1.74*pow(sun,1120);
    color+=_LightColor0.rgb*(shine*(1-.9*_LMCloud)*(1-.35*rim)*(1-.38*weight));
    return half4(color,1);
  }
  ENDCG
 }
 // Built-in camera depth is rendered through ShadowCaster. Omitting this
 // surface made the obscurance pass shade the submerged keel through water.
 Pass {
  Tags { "LightMode"="ShadowCaster" }
  Cull Off ZWrite On ZTest LEqual
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_shadowcaster
  #include "UnityCG.cginc"
  float4 vert(float4 vertex:POSITION):SV_POSITION {
    return UnityApplyLinearShadowBias(UnityObjectToClipPos(vertex));
  }
  float4 frag():SV_Target{return 0;}
  ENDCG
 }
}
}

