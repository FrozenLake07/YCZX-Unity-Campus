Shader "Luming/Lamina178" {
Properties {
 [NoScaleOffset] _LM177Layers ("Rosettes · linear",2DArray)=""{}
 [NoScaleOffset] _LM178Field ("Leaf blade · veins, dye, margin, cuticle",2D)="white"{}
}
SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry"}
 Cull Off
 CGINCLUDE
 #include "../Shaders/Luming.cginc"
 #include "../Shaders/Grove.cginc"
 UNITY_DECLARE_TEX2DARRAY(_LM177Layers);
 sampler2D _LM178Field;
 float3 plantRelief(float3 pos,float3 n,float height){
    float3 dx=ddx(pos),dy=ddy(pos);
    float3 a=cross(dy,n),b=cross(n,dx);
    float determinant=dot(a,dx);
    float3 slope=(a*ddx(height)+b*ddy(height))*sign(determinant);
    float jac=max(1.e-12,abs(determinant));
    float3 v=n-slope*min(rcp(jac),.685*rsqrt(max(1.e-24,dot(slope,slope))));
    return v*rsqrt(max(dot(v,v),1.e-20));
 }
 struct Input {
    float4 vertex:POSITION;
    float4 attrib:TEXCOORD0;
    float4 leaf:TEXCOORD1;
    half4 tint:COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
 };
 float3 moveBranch(Input v){
    float h=v.attrib.w;
    // The source mesh already includes the expanded, welded root collars.
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float3 root=unity_ObjectToWorld._m03_m13_m23;
    if(v.tint.a>.0215){
        // Shrub roots are fixed. Let tips across the same bush lag very
        // slightly while the planted mass shares the same wind field.
        float2 draft=lmWind180(lerp(root.xz,p.xz,.54),.5,_LMTest17);
        p.xz+=draft*(.019+.017*_LMWet)*(1.-.54*_LMSnow)*h*h;
        return p;
    }
    if(bankWhiteTree(root.xz)){
        float y=p.y-root.y;
        p.y+=bankHeight(y);
        if(_LMTest17<1.5)p.x+=crownWind(root)*smoothstep(1.52,4.6,y)*(.024+.047*_LMWet);
        return p;
    }
    // The ground ring flares while the original root and first fork stay fixed.
    if(v.tint.a<.0098 && h<.082){
        float2 d=p.xz-root.xz;
        float rib=sin(dot(d,float2(17.6,11.1))+root.x*.37+root.z*.63);
        float base=1.-smoothstep(.003,.079,h);
        p.xz+=d*(.104+.056*rib)*base;
    }
    p.z+=westReach(root.xz,p);
    float turn=groveSeed(root.xz)*6.28318;
    // The planted foot and first fork never drift. Local upper branches lean
    // independently with their own leaf stalks, inside the authored footprint.
    float spread=smoothstep(.23,.78,h);
    float sway=sin(turn+.51*p.y);
    p.x+=.098*spread*sway;
    p.y+=.046*spread*sin(turn+dot(p.xz-root.xz,float2(.95,.66)));
    float wave=crownWind(p)+.086*sin(_Time.y*1.74+root.x*.82+root.z*1.38);
    // Match Twigs178 at the petiole. A blade twists about its midrib and
    // sags at the margins. Chart (0,0) stays welded in both passes.
    if(_LMTest17<1.5)p.x+=wave*h*h*(.024+.047*_LMWet);
    if(v.tint.a>.0098 && v.tint.a<.014){
        float u=v.leaf.x,t=v.leaf.y;
        p.y-=u*u*(.0016+.0017*v.leaf.z+.0013*_LMWet);
        if(_LMTest17<1.5){
            float flutter=sin(_Time.y*3.39+v.leaf.z*45.3+wave);
            float flex=flutter*(.0025+.0028*abs(wave)+.0017*_LMWet)*(1.-.56*_LMSnow);
            p.x+=flex*t*(.58+.42*t);
            p.y+=flex*(.43*t+.63*u);
        }
    }
    return p;
 }
 float2 fieldUV(float2 a,float plane) {
    return float2(.25+.5*plane+.225*a.x,.05+.90*a.y);
 }
 // Keep the blade attached through the complete dither band. Suppress
 // mip halos from adjoining leaf types when looking edge-on.
 half4 leafSample(float2 uv,float plane,out half extent){
    float2 dx=ddx(uv),dy=ddy(uv);
    float footprint=max(dot(dx,dx),dot(dy,dy));
    float falloff=rsqrt(max(1.e-18,footprint));
    float keep=min(1.,.128*falloff);
    extent=saturate((falloff-2.)*.32);
    float2 scale=float2(.225,.90)*keep;
    return tex2Dgrad(_LM178Field,fieldUV(uv,plane),dx*scale,dy*scale);
 }
 bool bookCup(float seed) {return _LMSeason<.5 && seed>0. && seed<.274;}
 half4 rosette(float3 blade,float2 dx,float2 dy){
    float2 st=blade.xy*float2(.069,.197)+frac(blade.z*float2(67.41,91.7));
    half4 cup=_LM177Layers.SampleGrad(sampler_LM177Layers,float3(st,8.),dx*float2(.069,.197),dy*float2(.069,.197));
    clip(cup.a-.455);
    return cup;
 }
 float2 leafState(float seed,float variation,float plane,float fade){
    float alive=_LMSeason>2.5?frac(variation+seed)-lerp(.69,.994,plane):1.;
    return float2(fade,alive);
 }
 void bladeVisible(float2 pixel,float2 state) {
    if(state.x<.99999)clip(state.x-stipple(pixel));
    clip(state.y);
 }
 ENDCG
 Pass {
  Tags {"LightMode"="ForwardBase"}
  AlphaToMask On
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_instancing
  #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
  struct Forward {
      float4 pos:SV_POSITION;
      float3 ws:TEXCOORD0;
      half3 normal:TEXCOORD1;
      half4 pigment:COLOR;
      float4 leaf:TEXCOORD2;
      half4 crown:TEXCOORD3;
      float4 plant:TEXCOORD4;
      SHADOW_COORDS(5)
  };
  Forward vert(Input v){
      UNITY_SETUP_INSTANCE_ID(v);
      Forward o;
      float3 root=unity_ObjectToWorld._m03_m13_m23;
      float seed=groveSeed(root.xz);
      float2 active179=leafState(seed,v.leaf.z,v.leaf.w,groveWeight(root.xz));
      UNITY_BRANCH if(active179.y< -1.e-5 || active179.x<.0001)return (Forward)0;
      float3 p=moveBranch(v);
      float h=v.attrib.w;
      o.pos=UnityWorldToClipPos(p);o.ws=p;
      o.normal=UnityObjectToWorldNormal(v.attrib.xyz);
      if(p.y>6.14 && westRow(root.xz)){
          float3 src=mul(unity_ObjectToWorld,v.vertex).xyz;
          float2 grad=westBend(root.xz,src).yz;
          o.normal.z/=1.+grad.y;
          o.normal.y-=grad.x*o.normal.z;
          o.normal=normalize(o.normal);
      }
      float3 delta=p-root;
      float3 dome=float3(delta.x,(h-.64)*delta.y/max(.18,h),delta.z);
      float3 radial=dome*rsqrt(max(dot(dome,dome),.04));
      o.plant=float4(root.xz,active179);
      o.pigment=half4(GammaToLinearSpace(v.tint.rgb),seed);
      o.leaf=v.leaf;
      half incidence=saturate(dot(radial,_WorldSpaceLightPos0.xyz)*.65+.49);
      half height=saturate(.51+.48*radial.y);
      half back=saturate(dot(normalize(p-_WorldSpaceCameraPos),_WorldSpaceLightPos0.xyz));
      o.crown=half4(incidence,back*back*back*back,height,.54+.46*h);
      TRANSFER_SHADOW(o);
      return o;
  }
  half4 frag(Forward i):SV_Target{
      float3 p=i.ws,stable=p;stable.xz-=i.plant.xy;
      float2 x=ddx(i.leaf.xy),y=ddy(i.leaf.xy);
      half detail;
      half4 organ=leafSample(i.leaf.xy,i.leaf.w,detail);
      int qa=(int)(_LMTest17+.5);
      bool bloom=bookCup(i.leaf.z)&&all(abs(i.plant.xy-float2(74.474,-64.169))<.058);
      half edge=lerp(1.,organ.b,detail);
      half coverage=_LMQuality>.5?saturate(.5+(edge-.475)/max(.35,fwidth(edge))):step(.475,edge);
      if(bloom)coverage=1.;
      float3 n=i.normal*rsqrt(max(1.e-8,dot(i.normal,i.normal)));
      float3 v=normalize(_WorldSpaceCameraPos-p);
      half underside=step(dot(v,n),0.);
      half face=1.-2.*underside;
      n*=face;
      // Combine the rounded blade and its veins in a single height gradient.
      // Reverse the relief on the underside and filter both at the same scale.
      float arch=.0027*i.leaf.x*i.leaf.x+.0015*i.leaf.y*i.leaf.y;
      float3 refined=plantRelief(stable,n,face*((organ.r-.48)*.00133-arch));
      if(qa!=9&&!bloom)n=normalize(lerp(n,refined,detail));
      bladeVisible(i.pos.xy,i.plant.zw);
      clip(coverage-.022);
      half shadow=SHADOW_ATTENUATION(i);
      half3 sunDir=_WorldSpaceLightPos0.xyz;
      half nl=dot(n,sunDir);
      half front=abs(nl);
      half seed=i.pigment.a;
      half randomLeaf=frac(i.leaf.z+seed*.67);
      half high=i.crown.z,incidence=i.crown.x;
      half3 c=leafSeason(i.pigment.rgb,seed,randomLeaf);
      if(i.leaf.w>.5)c=westLeaf(c,i.plant.xy,p,seed,randomLeaf,high);
      float3 limb=p*.93+float3(0,seed*6.28,0);
      half pocket=.5+.5*sin(limb.x*2.14+limb.z*1.47)*sin(limb.y*3.47-limb.z*1.8);
      half3 warm=lerp(half3(.854,.966,1.04),half3(1.133,1.109,.904),high);
      c*=warm*lerp(.745,1.046,high)*(.893+.242*incidence)*(.814+.38*pocket);
      c*=lerp(half3(1.,1.,1.),half3(1.113,1.161,1.19),underside);
      c*=.884+.218*randomLeaf;
      c*=1.+detail*(organ.g-.482)*.68;
      c+=half3(.0044,.0125,.0036)*(.74+.26*i.crown.w);
      // Thin green tissue scatters light most around open canopy edges.
      half wax=lerp(.54,.379+.365*organ.a,detail);
      half rough=qa==10?.50:clamp(wax-.23*_LMWet,.19,.855);
      half exposed=incidence*.58+.42*high;
      half transmit=saturate(-nl)*(.095+.411*exposed)+i.crown.y*(.212+.484*front)*(.58+.42*high);
      // The thick central vein passes less light than the thin outer blade.
      half rib=detail*saturate((organ.r-.51)*2.9);
      half openness=saturate(.43*pocket+.34*high+.23*incidence);
      half3 transmission=half3(1.25,1.175,.507)*transmit;
      transmission*=(.61+.55*openness)*(1.-.37*rib);
      if(i.leaf.w>.5 && _LMSeason>1.5 && _LMSeason<2.5 && westRow(i.plant.xy))
           transmission+=half3(.47,.43,.195)*i.crown.y*(.42+.58*incidence);
      if(bloom){
          half4 cup=rosette(i.leaf.xyz,x,y);
          half shade=saturate(cup.b+dot(cup.rg-.5,half2(.294,-.226)));
          c=lerp(half3(.243,.176,.046),half3(.992,.965,.864),saturate(shade*1.374-.096))*(.749+.301*high)*(.878+.122*front);
          transmission*=half3(.773,.62,.541);
      }
      half beam=(.17+.58*front)*(.34+.66*incidence)*(.775+.466*pocket);
      half3 bisector=v+sunDir;
      bisector*=rsqrt(max(.0001,dot(bisector,bisector)));
      half spec=pow(saturate(dot(n,bisector)),lerp(80.,14.,rough));
      beam+=spec*(.096+.21*_LMWet)*incidence*(.26+.74*detail);
      c*=1.-.16*_LMWet;
      half sky=lerp(high,saturate(.5+.5*n.y),.23);
      c=lerp(c,half3(.723,.785,.831),_LMSnow*high*(.34+.59*abs(n.y)));
      if(qa>=11&&qa<=13)return foliageCheck(qa,n,shadow);
      if(qa==3)return half4(c,coverage);
      if(qa==4)return half4(rough.xxx,coverage);
      if(qa==5)return half4(n*.5+.5,coverage);
      if(qa==8)return half4(frac(i.leaf.xy*9.),.42,coverage);
      if(qa==1)c=.38;
      half3 ambient=groveSky(sky)*lerp(.905,1.164,high)*(.876+.197*openness);
      // Backlighting follows the sun visibility, including at night.
      c*=ambient+_LightColor0.rgb*(beam*(.115+.885*shadow)+transmission*shadow);
      return half4(aerial(c,p),coverage);
  }
  ENDCG
 }
 Pass {
  Tags {"LightMode"="ShadowCaster"}
  AlphaToMask Off
  ZWrite On ColorMask 0
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vdepth
  #pragma fragment fdepth
  #pragma multi_compile_instancing
  #pragma multi_compile_shadowcaster
  struct DepthOutput {float4 pos:SV_POSITION;float4 blade:TEXCOORD0;float3 state:TEXCOORD1;};
  DepthOutput vdepth(Input v){
      UNITY_SETUP_INSTANCE_ID(v);
      DepthOutput o;
      float2 root=unity_ObjectToWorld._m03_m23;
      bool light179=abs(UNITY_MATRIX_P._m33)>.5;
      float coverage=light179?groveShadowWeight(root):groveWeight(root);
      float2 active179=leafState(groveSeed(root),v.leaf.z,v.leaf.w,coverage);
      UNITY_BRANCH if(active179.y< -1.e-5 || active179.x<.0001)return (DepthOutput)0;
      float3 p=moveBranch(v);
      o.pos=UnityWorldToClipPos(p);o.blade=v.leaf;
      if(light179)o.pos=UnityApplyLinearShadowBias(o.pos);
      bool floral=bookCup(v.leaf.z)&&all(abs(root-float2(74.474,-64.169))<.058);
      o.state=float3(active179,floral?1.:0.);
      return o;
  }
  half4 fdepth(DepthOutput i):SV_Target{
      // Compute gradients on the full quad, before any divergence.
      float2 a=ddx(i.blade.xy),b=ddy(i.blade.xy);
      float footprint=max(dot(a,a),dot(b,b));
      float falloff=rsqrt(max(1.e-18,footprint));
      half detail=saturate((falloff-2.)*.32);
      bladeVisible(i.pos.xy,i.state.xy);
      UNITY_BRANCH if(i.state.z>.5){
          rosette(i.blade.xyz,a,b);
      }else{
          // Grove binds a normalized 8-bit leaf texture. Even organ.b=0
          // gives lerp(1.,organ.b,detail)>=.5 when detail<=.5, hence a
          // positive clip argument with .025 margin. Forward stays intact.
          UNITY_BRANCH if(detail>.5){
              float keep=min(1.,.128*falloff);
              float2 scale=float2(.225,.90)*keep;
              half4 organ=tex2Dgrad(_LM178Field,fieldUV(i.blade.xy,i.blade.w),a*scale,b*scale);
              clip(lerp(1.,organ.b,detail)-.475);
          }
      }
      return 0;
  }
  ENDCG
 }
}
}
