Shader "Luming/Glazing" {
Properties { [NoScaleOffset] _LM177Layers ("窗面 · 擦拭薄膜",2DArray)=""{} }
SubShader {
 Tags {"RenderType"="Transparent" "Queue"="Transparent"}
 ZWrite Off Cull Back Blend SrcAlpha OneMinusSrcAlpha
 Pass {
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #include "Luming.cginc"
  #include "DaySky178.cginc"
  SamplerState lm_linear_clamp_sampler;
  #define LM_LAKE_WALL
  #include "Facade15.cginc"

  UNITY_DECLARE_TEX2DARRAY(_LM177Layers);
  float3 _Solar;
  float _LMTest17;
  struct v2f { float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 relative:TEXCOORD1; half3 tint:COLOR; };
  v2f vert(float4 vertex:POSITION,half4 col:COLOR) {
    v2f o;
    o.pos=UnityObjectToClipPos(vertex);
    o.ws=mul(unity_ObjectToWorld,vertex).xyz;
    o.relative=o.ws-_WorldSpaceCameraPos;
    o.tint=GammaToLinearSpace(col.rgb);
    return o;
  }

  float coverAt(float3 w) {
    float h=tex2Dlod(_LMRoof,float4(mapUV(w),0,0)).r*63.75-8;
    return smoothstep(-1.6,2.3,h-w.y);
  }
  half4 frag(v2f i):SV_Target {
    float3 p=i.ws, delta=-i.relative;
    float dist=max(.01,length(delta));
    float3 v=delta/dist;
    // Differentiating camera-relative coordinates retains submillimetre
    // precision on frames even hundreds of metres from the campus origin.
    float3 dx=ddx(i.relative),dy=ddy(i.relative);
    float3 n=normalize(cross(dy,dx));
    n=dot(n,v)<0 ? -n : n;
    float3 baseNormal=n;
    float facing=saturate(dot(n,v));
    float f=pow(1.-facing,5.);
    float wet=0, streak=0;
    float3 tangent=float3(-n.z,0,n.x);
    float side=dot(p,tangent);
    float2 filmUV=float2(side,p.y)/1.278;
    float2 filmDx=ddx(filmUV),filmDy=ddy(filmUV);
    half residue=0.;
    UNITY_BRANCH if(_LMQuality>.5 && dist<37 && abs(n.y)<.85) {
        // Very weak long-wave optical distortion on vertically mounted panels.
        float amplitude=.0026*(1-smoothstep(20,37,dist));
        half4 veil=_LM177Layers.SampleGrad(sampler_LM177Layers,float3(filmUV,21.),filmDx,filmDy)-.5;
        half weight=1.-smoothstep(6.,25.,dist);
        n=normalize(n+.58*weight*(tangent*veil.r+float3(0,veil.g,0)));
        residue=weight*clamp(.02+.134*veil.b-.212*veil.a,0.,.084);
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

    if(_LMTest17==9.)n=baseNormal;
    if(_LMTest17==11.)return half4(.18,.18,.18,.085+.915*f);
    if(_LMTest17==12. || _LMTest17==13.)discard;
    float3 r=reflect(-v,n);
    half outer,clearSky;
    half3 env;
    bool lakeWall=lmLakePane(p,baseNormal);
    // L36 | Outer sides of the thirteen low panes in mesh 935.
    bool lowPane179=baseNormal.x<-.985 && abs(p.x-77.223)<.009
                 && p.y>1.334 && p.y<3.667 && abs(p.z+191.99)<25.45;
    // 8 bays, each with four lights and nine courses. The joints
    // match the actual angled panels in mesh 928, including the returns.
    half tint179=0.;
    UNITY_BRANCH if(lakeWall && _LMTest17!=9. && _LMTest17!=11. && dist<148.){
        float2 tile179=(float2(p.z,p.y)-float2(-210.444,4.293))/float2(1.15275,1.248);
        float2 c179=floor(tile179);
        float2 q179=2.*frac(tile179)-1.;
        float2 edge179=saturate(1.-q179*q179);
        half s179=frac(dot(c179,float2(.2967,.7339))+.1397*c179.x*c179.y);
        float vis179=(1.-smoothstep(92.,148.,dist))*smoothstep(.15,.54,facing);
        // Very shallow pressure bow and a small independent pane tilt.
        // Do not disturb the camera-facing normal on the interior pane.
        float2 grad179=q179*edge179.yx*(.00215+.0035*s179);
        grad179+=.0036*(float2(frac(s179*9.143),frac(s179*7.951))-.5);
        grad179*=vis179;
        float3 filmN179=normalize(n+float3(-.12794*grad179.y,.99178*grad179.y,grad179.x));
        r=reflect(-v,filmN179);
        tint179=(s179-.5)*vis179;
    }
    UNITY_BRANCH if(lakeWall || lowPane179)
        env=lmLakeReflection(p,r,dist,outer,clearSky);
    else
        env=lmReflection(p,n,r,dist,outer,clearSky);
    UNITY_BRANCH if(lowPane179){
        // The arcade screens the sky at the head of each opening.
        // Keep the same real, weather-aware lake ray as the upper facade,
        // but the uncoated sheet has no silver film or hall exposure shift.
        half head179=smoothstep(2.81,3.635,p.y);
        outer=0.;
        env*=half3(.739,.878,.892)*(.881-.493*head179);
        clearSky*=.75-.58*head179;
    }

    // Two glass/air interfaces (IOR 1.5) and the existing local reflections.
    // For SrcAlpha blending the room coefficient is exactly transmission.
    half view=1.-facing;
    half nearFace=1.-smoothstep(.6,2.8,dist);
    float rowDepth=p.z-(p.z>21.?42.:0.);
    // Actual classroom pane pairs are at 2.540/2.552 and 5.956/5.968 m
    // from each block axis. Do not tint the interior view, doors or furniture.
    half pane=abs(p.x)<53. && abs(n.z)>.98 && rowDepth*n.z>0. &&
        min(abs(abs(rowDepth)-2.546),abs(abs(rowDepth)-5.962))<.024 ? 1. : 0.;
    half front=max(outer,pane)*(1.-nearFace*.69);
    half light=smoothstep(.014,.28,_Solar.y)*(1.-_LMNight)*(1.-.64*_LMLit);
    // The three B-block landing bays sit 38.5 mm proud of the classroom panes.
    // Apply the same outside daylight response on the front of all 15 bays.
    // Keep opposite views from the stair landings and the night transmission.
    float tower=min(abs(p.x+54.)/2.67,min(abs(p.x+21.1385)/2.56,abs(p.x-17.285)/1.84));
    half landing=(tower<1. && abs(p.z-48.0065)<.004 && baseNormal.z>.98) ? 1. : 0.;
    half facade=max(pane,landing*1.000)*light*smoothstep(1.2,8.,dist);
    half reflection=lerp(.069,.134,front);
    // The dark door backing faces the brightly lit road. Preserve the film
    // edge and the actual street reflected on the front side of the panels.
    half entry=abs(p.x+30.616)<.05 && p.z> -258.49 && p.z< -252.79 &&
               p.y>.119 && p.y<2.818 && baseNormal.x>.985 ? 1. : 0.;
    half entryLight=entry*light*smoothstep(.95,4.1,dist);
    reflection=lerp(reflection,.293,entryLight);
    // Only the inclined west face above the mezzanine has the cool reflective
    // film visible in P27 and P48. The view from the gallery stays clear.
    half film=lakeWall?front:0.;
    // Darker low band looking across the lake, sky reflected by the upper
    // panes. Preserve the inside face and transparent classroom windows.
    half daylight178=light*(1.-smoothstep(.1,.71,_LMCloud))*(1.-_Dusk);
    half high178=smoothstep(7.3,14.2,p.y);
    reflection=lerp(reflection,.344+.112*light+daylight178*(.025+.197*high178),film);
    // L72 | 928, slot 30. The outer sheet leans towards the track.
    // Its partner is 329 mm behind it. Leave the view from inside clear.
    half east179=0.;
    UNITY_BRANCH if(baseNormal.x>.975 && abs(p.z+192.)<21.1 &&
                    p.y>4.02 && p.y<16.01 &&
                    abs(p.x-(131.66229+.12972*(p.y-4.09022)))<.022){
        east179=light*smoothstep(2.,13.,dist);
        // Keep the original reflected ray and its weather-dependent sky
        // or ground. Do not borrow the lake or entrance panoramas.
        reflection=lerp(reflection,.158,east179);
    }
    // First-floor gallery under the stand. Retain views from inside
    // and the original transmission after dark. During school hours the
    // dark overhang replaces open sky in the front-pane reflection.
    half shaded179=0.;
    UNITY_BRANCH if(baseNormal.x>.986 && abs(p.x-131.015)<.006 &&
                    abs(p.z+192.)<18.51 && p.y>-.34 && p.y<3.61){
        shaded179=light*smoothstep(.9,7.7,dist);
        env*=1.-.765*shaded179;
        reflection=lerp(reflection,.117,shaded179);
    }
    reflection=lerp(reflection,.94,f);
    // Preserve the dimmer, cooler room seen across the gallery in ce0131.
    // The exterior-to-interior brightness ratio is an exposure approximation,
    // separate from the optical thickness and removed as the lights come on.
    half extinction=lerp(.103,.556,front)*(1.+.31*view)+.024*wet;
    extinction+=entryLight*1.57;
    extinction+=film*(.59+2.21*light)+residue;
    // Shielded panes reveal less of the bright hall in daylight.
    extinction+=east179*(1.59+.37*smoothstep(12.6,15.2,p.y))+(1.56+1.79*(1.-smoothstep(4.88,7.42,abs(p.z+192.))))*shaded179;
    half transmission=(1.-reflection)*exp2(-extinction-2.16*facade);
    half alpha=min(.993,1.-transmission+.12*streak);
    half3 tint=lerp(half3(.91,.977,.966),sqrt(i.tint),.126);
    tint*=lerp(half3(1.,1.,1.),half3(.75,.986,1.116),facade);
    tint*=lerp(half3(1.,1.,1.),half3(.512,.857,1.066),film);
    tint*=1.+tint179*half3(.117,.096,.071);
    tint*=lerp(half3(1.,1.,1.),half3(.53,.89,1.12),east179);
    half3 reflected=env*tint*reflection;
    reflected*=lerp(half3(1.,1.,1.),lerp(half3(.716,.829,.969),half3(.961,1.028,1.203),high178),daylight178*film);
    // The edge of a panel retains a faint green hue without lighting the
    // room from inside or tinting the distant glazing cyan in direct sun.
    half3 scatter=half3(.006,.012,.011)*(.43+view)*(.94-.87*_LMNight);
    scatter+=residue*half3(.208,.198,.174)*(.23+light)*(1.-.82*_LMNight);
    scatter+=streak*half3(.092,.109,.112)*(1.-.71*_LMNight);
    float sun=saturate(dot(r,_Solar));
    float glint=(pow(sun,760)*1.42+.068*pow(sun,81))*
                _LMOrb*(1.-.95*_LMCloud)*clearSky*lerp(.24,1.,front);
    UNITY_BRANCH if(abs(p.z-16.73)<4.37 && p.x>238.98 && p.x<239.41 && p.y<3.88 && p.y>.023){
        bool curtain=p.x<239.226 && p.y<2.853;
        half daily=(1.-_LMNight)*(1.-.27*_LMCloud);
        half skyPanel=smoothstep(2.813,3.291,p.y);
        half angle=saturate(abs(n.z)*3.1+.42*view);
        half3 sill=lerp(half3(.327,.286,.227),half3(.729,.664,.541),skyPanel);
        half3 bounce=sill*(.79+.27*saturate(-r.y))*(.068+daily);
        half striation=.5+.5*sin((p.z-16.73)*42.648+sin(p.y*3.68+p.z*.61)*1.97);
        half rippled=curtain?saturate(.17+.61*angle+.36*striation*angle):.052;
        half coating=curtain?lerp(.165,.368,rippled):lerp(.108,.224,skyPanel);
        reflection=lerp(coating,.816,f);
        alpha=lerp(1.-(1.-reflection)*.959,.77,f);
        reflected=(env*.259+bounce*lerp(.62,1.47,skyPanel))*(1.+rippled*.516)*reflection;
        scatter+=rippled*.021*daily;
    }
    if(p.y>12.16 && p.y<15.01 && p.x>31. && p.x<54.){
        float2 d=p.xz-float2(40.0837814,-49.1399928);
        float2 u=float2(d.x-d.y,d.x+d.y)*.70710678;
        bool endWindow=u.y>10.093 && u.y<10.149 && u.x> -3.25 && u.x<7.24;
        bool screen=u.x>4.117 && u.x<4.236 && u.y>5.27 && u.y<8.81;
        bool upper=u.x> -3.47 && u.x< -3.4 && u.y> -4.692 && u.y< -2.393;
        if(endWindow||screen||upper){
            reflection=lerp(screen?.192:.064,.799,f);
            alpha=lerp(screen?.457:.135,.847,f);
            reflected=env*reflection*(screen?.311:.683);
            scatter=(screen?half3(.011,.024,.034):half3(.004,.013,.016))*(1.-.76*_LMNight);
        }
    }
    reflected+=glint*lerp(half3(1,.89,.716),half3(.028,.042,.068),_LMNight);
    // Explicit inspection only. Output unit weights before film and aerial perspective.
    if(_LMTest17==7.)return half4(reflection,1.-alpha,max(0.,alpha-reflection),1.);
    if(_LMTest17==5.)return half4(.5+.5*n,1.);
    if(_LMTest17>=3. && _LMTest17<=8.)discard;
    return half4(aerial((reflected+scatter)/alpha,p),alpha);
  }
  ENDCG
 }
}
}
