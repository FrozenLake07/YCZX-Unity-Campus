Shader "Luming/Branch" {
Properties { _Bark ("Tree bark",2D)="gray"{} }
SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry"}
 Cull Off
 CGINCLUDE
 #include "Luming.cginc"
 #include "Grove.cginc"
 sampler2D _Bark;
 struct Input {
    float4 vertex:POSITION;
    float4 attrib:TEXCOORD0;
    float3 leaf:TEXCOORD1;
    half4 tint:COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
 };
 float3 moveBranch(Input v){
    float h=v.attrib.w;
    // The two campus coppice templates use an eight-sided root collar
    // followed by five smaller intersecting stem rings. Match only the
    // source cross section at that fork, before nonuniform instance scale.
    float4 local=v.vertex;
    if(v.tint.a<.006 && h>.076 && h<.108){
        bool mature=local.y>.46;
        float2 center=mature?float2(.0573,.03247):float2(.030,.017);
        float split=mature?.590:.295;
        float2 radius=local.xz-center;
        float fraction=length(radius)/(mature?.12797:.067);
        if(abs(local.y-split)<(mature?.035:.023)){
            if(abs(fraction-1.)<.012){
                // The old top cap was 46 percent wider than the branch.
                local.xz=center+radius*.716;
            }else if(abs(fraction-.66)<.055){
                // Embed the five new stems inside the collar, so the bark
                // continues smoothly rather than exposing the horizontal cap.
                local.xz=center*.966+radius*1.029;
                local.y-=mature?.045:.0225;
            }
        }
    }
    float3 p=mul(unity_ObjectToWorld,local).xyz;
    float3 root=unity_ObjectToWorld._m03_m13_m23;
    // The ground ring flares while the original root and first fork stay fixed.
    if(v.tint.a<.0098 && h<.082){
        float2 d=p.xz-root.xz;
        float rib=sin(dot(d,float2(17.6,11.1))+root.x*.37+root.z*.63);
        float base=1.-smoothstep(.003,.079,h);
        p.xz+=d*(.104+.056*rib)*base;
    }
    float wave=crownWind(p)+.086*sin(_Time.y*1.74+root.x*.82+root.z*1.38);
    float tip=sin(_Time.y*3.39+v.leaf.z*45.3+wave)*v.leaf.y;
    p.x+=(wave*h*h+.16*tip)*(.024+.047*_LMWet);
    return p;
 }
 // Shed whole leaves, never cubical chunks cut out of the tree. A mesh
 // without a blade chart keeps its leaves and falls back to vertex colour.
 void shed(float variation,float seed){
    if(_LMSeason>2.5 && variation>0.)clip(frac(variation+seed)-.69);
 }
 // A diamond is a chart, not an exact outline. Round the two shoulders
 // of simple leaves. Nine-vertex plane-tree fans retain their lobed contour.
 float4 leafChart(Input v,float3 p){
    float side=step(abs(v.leaf.y-.45),.002)*abs(v.leaf.x);
    return float4(v.leaf,side*saturate((11.5-distance(p,_WorldSpaceCameraPos))*.2));
 }
 void bladeEdge(float4 blade){
    if(blade.w>.31){
        float t=blade.y-.45;
        float d=lerp(2.2222,1.8182,step(0.,t));
        float r=.095+.047*blade.z;
        float bound=1.-d*sqrt(t*t+r*r);
        float amount=saturate((blade.w-.31)*2.24);
        clip(lerp(1.,bound+.022,amount)-abs(blade.x));
    }
 }
 ENDCG
 Pass {
  Tags {"LightMode"="ForwardBase"}
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_instancing
  #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
  struct Data {
    float4 pos:SV_POSITION;
    float3 ws:TEXCOORD0;
    half4 tint:COLOR;
    half3 normal:TEXCOORD1;
    float4 growth:TEXCOORD2;
    SHADOW_COORDS(3)
    float4 leaf:TEXCOORD4;
    half3 crown:TEXCOORD5;
  };
  Data vert(Input v){
    UNITY_SETUP_INSTANCE_ID(v);
    Data o;
    float3 root=unity_ObjectToWorld._m03_m13_m23;
    float3 p=moveBranch(v);
    float h=v.attrib.w;
    float seed=groveSeed(root.xz);
    o.pos=UnityWorldToClipPos(p);o.ws=p;
    o.tint=half4(GammaToLinearSpace(v.tint.rgb),v.tint.a);
    o.normal=UnityObjectToWorldNormal(v.attrib.xyz);
    o.growth=float4(groveWeight(root.xz),h,seed,1.-saturate((distance(p,_WorldSpaceCameraPos)-4.)*.13));
    o.leaf=leafChart(v,p);
    // Rounded crown normals modulate local leaf normals. Outer branches pick
    // up directional light while the underside retains a cool, shaded core.
    float3 delta=p-root;
    float3 dome=float3(delta.x,(h-.64)*delta.y/max(.18,h),delta.z);
    float3 radial=dome*rsqrt(max(dot(dome,dome),.04));
    half3 light=_WorldSpaceLightPos0.xyz;
    half3 view=normalize(p-_WorldSpaceCameraPos);
    half incidence=saturate(dot(radial,light)*.65+.49);
    half back=saturate(dot(view,light));
    back*=back;
    o.crown=half3(incidence,back*back,saturate(.51+.48*radial.y));
    TRANSFER_SHADOW(o);
    return o;
  }
  half4 frag(Data i):SV_Target{
    if(i.growth.x<.99999)clip(i.growth.x-stipple(i.pos.xy));
    int kind=(int)(255.*i.tint.a+.5);
    half3 n=i.normal*rsqrt(max(dot(i.normal,i.normal),.0001));
    half3 light=_WorldSpaceLightPos0.xyz;
    half h=i.growth.y,seed=i.growth.z;
    half3 c=i.tint.rgb;
    half skyUp=.5+.5*n.y;
    half sun=saturate(.11+.89*dot(n,light));
    half3 transmission=0;
    half shadow=SHADOW_ATTENUATION(i);
    UNITY_BRANCH if(kind==3){
       shed(i.leaf.z,seed);
       bladeEdge(i.leaf);
       half jitter=frac(i.leaf.z+seed*.67);
       half exposed=i.crown.x;
       half top=i.crown.z;
       half front=abs(dot(n,light));
       half area=.5+.5*top;
       c=leafSeason(c,seed,jitter);
       c*=lerp(half3(.79,.91,.99),half3(1.06,1.02,.88),top)*(.90+.16*jitter);
       // Per-branch light pockets vary more slowly than individual blades.
       // This keeps the upper canopy legible when many leaves are subpixel.
       float3 branchCoord=i.ws*.93+float3(0,seed*6.28,0);
       half pocket=.5+.5*sin(branchCoord.x*2.14+branchCoord.z*1.47)*sin(branchCoord.y*3.47-branchCoord.z*1.8);
       c*=lerp(.69,1.035,top)*(.88+.24*exposed)*(.82+.36*pocket);
       skyUp=top;
       sun=(.21+.56*front)*(.29+.71*exposed);
       sun*=.76+.47*pocket;
       transmission=half3(1.13,1.03,.51)*i.crown.y*(.19+.42*front)*area;
       if(_LMQuality>.5){
          // Screen-filter the midrib and oblique veins before a leaf becomes
          // sub-pixel. Adjacent triangles share the same petiole and tip.
          float x=abs(i.leaf.x),y=i.leaf.y;
          float width=max(fwidth(i.leaf.x),.009);
          half fade=saturate(1.-width*2.2)*i.growth.w*step(.00001,i.leaf.z);
          float axis=1.-smoothstep(.008,.046+width*.48,x);
          float side=abs(frac(y*6.7-x*1.45)-.5);
          half veins=(1.-smoothstep(.014,.098+width*.52,side))*saturate(1.-width*6.5);
          c*=1.+fade*(.24*axis+.085*veins-.11*x+.09*(y-.5));
       }
       half veinFold=saturate(1.-abs(i.leaf.x));
       half3 fill=half3(.0075,.0145,.0052)*(.83+.17*jitter);
       c=c*half3(.902,.889,.805)*(.87+.205*pocket)+fill;
       // Both faces are visible. Warm backlight is confined to the thin blade.
       c*=.968+.067*veinFold;
       transmission*=.84+.24*veinFold;
       transmission+=half3(.074,.118,.038)*saturate(-dot(n,light))*(.57+.43*top);
       c*=1.-.16*_LMWet;
       skyUp=lerp(skyUp,saturate(n.y),.21);
       c=lerp(c,half3(.723,.785,.831),_LMSnow*top*(.34+.59*abs(n.y)));
    }else{
       // Real plane-tree bark on vertical world-space projections. Keep the
       // orientation stable across the trunk and blend only near the sides.
       float2 offset=float2(seed*4.59,seed*7.25);
       float2 uvX=i.ws.zy*float2(1.19,.89)+offset;
       float2 uvZ=i.ws.xy*float2(1.19,.89)+offset+float2(.218,.477);
       half3 barkX=tex2D(_Bark,uvX).rgb;
       half3 barkZ=tex2D(_Bark,uvZ).rgb;
       half2 blend=n.xz*n.xz;
       blend*=blend;
       half weight=(blend.x+.012)/(blend.x+blend.y+.024);
       half3 bark=lerp(barkZ,barkX,weight);
       half textureLight=dot(bark,half3(.33,.59,.08));
       half fissure=1.-smoothstep(.023,.058,textureLight);
       half pale=smoothstep(.088,.150,textureLight);
       half relief=clamp((textureLight-.068)*7.8,-.45,.51);
       half3 live=bark*half3(1.17,1.29,1.46);
       live=lerp(live,c*(.96+relief),.24);
       if(kind==1){
           // Existing limewash remains species-specific. Cracks reveal the
           // bark through the thin coat and the base darkens at the soil.
           half3 lime=half3(.492,.501,.451)*(.988+.39*relief);
           half coat=saturate(.976-.58*fissure-.115*pale);
           c=lerp(bark*1.18,lime,coat);
       }else{
           c=live;
           if(kind==2)c=lerp(c,half3(.276,.251,.178),pale*.52);
           c*=1.-.163*fissure;
       }
       c*=.58+.42*smoothstep(.003,.069,h);
       c*=1.-.25*_LMWet;
       c=lerp(c,half3(.71,.762,.804),_LMSnow*saturate(n.y)*.85);
    }
    half3 ambient=groveSky(skyUp);
    c*=ambient+_LightColor0.rgb*(sun+transmission)*(.10+.90*shadow);
    return half4(aerial(c,i.ws),1);
  }
  ENDCG
 }
 // Forward depth textures use the ShadowCaster pass. The instanced renderer
 // has ShadowCastingMode.Off so only the cheap crowns cast the sun shadow.
 Pass {
  Tags {"LightMode"="ShadowCaster"}
  ZWrite On ColorMask 0
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vdepth
  #pragma fragment fdepth
  #pragma multi_compile_instancing
  #pragma multi_compile_shadowcaster
  struct DepthOutput {float4 pos:SV_POSITION;float3 state:TEXCOORD0;float4 blade:TEXCOORD1;};
  DepthOutput vdepth(Input v){
    UNITY_SETUP_INSTANCE_ID(v);
    DepthOutput o;
    float2 root=unity_ObjectToWorld._m03_m23;
    float3 p=moveBranch(v);
    o.pos=UnityWorldToClipPos(p);o.blade=leafChart(v,p);
    o.state=float3(groveWeight(root),v.leaf.z,groveSeed(root));
    return o;
  }
  half4 fdepth(DepthOutput i):SV_Target{
    if(i.state.x<.99999)clip(i.state.x-stipple(i.pos.xy));
    shed(i.state.y,i.state.z);
    bladeEdge(i.blade);
    return 0;
  }
  ENDCG
 }
}
}
