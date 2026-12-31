Shader "Luming/EndBay1710" {
Properties {
  [NoScaleOffset] _RoomFlux("采光与灯光 · 四种开间",2D)="white"{}
  [NoScaleOffset] _RoomMicro("瓷面与石屑",2D)="gray"{}
  [HideInInspector] _RoomCull ("Cull",Float)=2
}
SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
 Pass {
  Tags {"LightMode"="ForwardBase"}
  Cull [_RoomCull]
  CGPROGRAM
  #pragma target 4.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_instancing
  #pragma multi_compile_local __ ROOM_MIRRORED_1710
  #include "../Shaders/Luming.cginc"
  sampler2D _RoomFlux,_RoomMicro;
  #ifndef ROOM_MIRRORED_1710
  sampler2D _RoomPanel;
  float4 _RoomAnchor;
  #else
  float4 _RoomEye;
  #endif
  struct vertex {
    float4 pos:POSITION;
    float3 normal:NORMAL;
    float4 uv:TEXCOORD2;
    float4 tint:COLOR0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
  };
  struct varyings {
    float4 pos:SV_POSITION;
    float3 local:TEXCOORD0;
    float3 n:TEXCOORD1;
    float4 wet:TEXCOORD2;
    float4 tint:TEXCOORD3;
    nointerpolation float4 eye:TEXCOORD4;
    float3 world:TEXCOORD5;
  };
  varyings vert(vertex a){
    UNITY_SETUP_INSTANCE_ID(a);
    varyings b;
    b.local=a.pos.xzy;
    b.n=a.normal.xzy;
    b.wet=a.uv;
    b.tint=a.tint;
    b.world=mul(unity_ObjectToWorld,a.pos).xyz;
    #ifdef ROOM_MIRRORED_1710
      b.eye=_RoomEye;
      float w=_RoomEye.x-b.local.x;
      float2 offset=(b.local.yz-_RoomEye.yz)*(_RoomEye.x-3.753)+(_RoomEye.yz-float2(.732,1.584))*w;
      #if UNITY_UV_STARTS_AT_TOP
       offset.y=-offset.y;
      #endif
      b.pos=float4(offset/float2(.438,.474),.004,w);
      #if !defined(UNITY_REVERSED_Z)
       b.pos.z=w-.008;
      #endif
    #else
      b.pos=UnityObjectToClipPos(a.pos);
      float3 origin=unity_ObjectToWorld._m03_m13_m23;
      b.eye=float4(mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1.)).xzy,
         _RoomAnchor.w*step(length(_RoomAnchor.xyz-origin),.08));
    #endif
    return b;
  }
  // Integrate a soft rectangular emitter over the specular footprint.
  float rectLight(float2 xy,float2 ext,float blur){
    float2 g=max(0.,abs(xy)-ext+.34*blur);
    float2 a=ext/(ext+.61*blur);
    return a.x*a.y*exp2(-1.65*dot(g,g)/max(.000006,blur*blur));
  }
  float lightBank(float2 p,float D,float blur){
    float2 c=float2(p.x-1.89,p.y-D*(p.y<D*.50?.259:.736));
    float2 s=float2(.044,.279);
    return rectLight(c,s,blur)+rectLight(c+float2(.102,0.),s,blur)+rectLight(c-float2(.102,0.),s,blur);
  }
  float3 reflectedRoom(float3 p,float3 ray,float D,float rough,float daylight,half g){
    float3 t=(float3(ray.x>0?3.78:0,ray.y>0?D:0,ray.z>0?3.17:.018)-p)*
             lerp(-1.,1.,step(0.,ray))/max(abs(ray),.001);
    float nearest=max(.002,min(min(t.x,t.y),t.z));
    float3 hit=p+nearest*ray;
    float bl=max(.007,rough*rough*(nearest*1.42+.12));
    float wc=smoothstep(-.008,bl*.52+.01,hit.z-3.174+.96*bl);
    float fw=step(.02,ray.z)*wc;
    float spec=lightBank(hit.xy,D,bl)*fw;
    float hw=step(.01,ray.y)*(1.-smoothstep(.004,.04+.62*bl,D-hit.y));
    float window=hw*rectLight(hit.xz-float2(1.89,2.58),float2(1.594,.432),bl);
    float bands=lerp(smoothstep(-.21,.14,cos((hit.z-2.26)*48.88)),.5,saturate(bl*6.1));
    float3 base=lerp(float3(.174,.128,.098),float3(.257,.25,.236),smoothstep(.48,2.19,hit.z));
    float shadow=1.-.524*(1.-smoothstep(.26,1.74,hit.z))-.151*wc;
    return (base*shadow*(.865+.134*daylight)*(.774+.226*g)
      +float3(.923,.97,1.)*spec*11.9+window*bands*float3(.924,1.137,1.66)*daylight);
  }
  half4 frag(varyings i):SV_Target {
    float3 p=i.local;
    int packed=int(i.tint.a*255.+.5);
    int role=packed&15;
    float D=(packed&16)!=0?3.78:4.36;
    bool female=(packed&32)!=0;
    bool fine=(packed&64)!=0;
    float3 V=normalize(i.eye.xyz-p);
    float3 N=normalize(i.n);
    #ifdef ROOM_MIRRORED_1710
     clip(3.7528-p.x);
     if(role==7)discard;
     if(dot(V,N)<0.)N=-N;
    #endif
    float day=(1.-_LMNight)*(1.-.47*_LMCloud);
    float3 base=GammaToLinearSpace(i.tint.rgb);
    float r=i.wet.z,metal=i.wet.w;
    half4 ambient=tex2Dlod(_RoomFlux,float4(i.wet.xy,0.,0.));
    float4 light=ambient*ambient*2.;
    float3 irradiance=lerp(light.w*float3(1.,.96,.928),light.rgb,day);
    // Thin brackets, grout seams and switch plates use a filtered local
    // average. This avoids projecting neighbouring UV islands onto wires.
    float body=saturate(p.z*.47);
    float fall=saturate(1.-.197*abs(p.x-1.89)-.127*abs(p.y-D*.5));
    float bakedAtten=(.218+.139*body+.283*fall)*(.911+.089*day);
    if(fine)irradiance=lerp(bakedAtten*float3(1.,.976,.955),clamp(irradiance,.038,.842),.297);
    float3 an=abs(N);
    float3 U=an.z>.651?float3(1,0,0):(an.x>an.y?float3(0,1,0):float3(1,0,0));
    float3 B=an.z>.651?float3(0,1,0):float3(0,0,1);
    float2 uv=float2(dot(p,U),dot(p,B));
    half4 d=tex2D(_RoomMicro,uv+float2(.389,.276))-.5;
    float2 coat=uv*(role==4?float2(6.58,.584):role==5?float2(5.29,.73):float2(2.696,2.526));
    half4 h=tex2D(_RoomMicro,coat+float2(.531,.147))-.5;
    half4 vein=tex2D(_RoomMicro,uv*float2(.537,.393))-.5;
    float2 slope=d.ba*.011;
    float stain=0.;
    if(role==1){
        float stone=.422*d.r+.516*h.r+.636*d.g+.256*h.g;
        float sand=clamp(stone,-.38,.386);
        base*=1.034+sand*.563+vein.r*.159;
        float soaked=saturate(.577-3.116*(vein.r+.47*d.r-.17*d.g));
        base*=1.-.049*soaked;
        r=lerp(.262,.081,soaked)+.031*d.g;
        slope=d.ba*.039+h.ba*.028+vein.ba*.049;
        if(p.z<.022 && p.z>.004)base*=1.-.134*saturate(1.-abs(p.x-2.917)*7.);
    }
    if(role==2){
        float joint=min(abs(p.z-.018),abs(p.z-.304));
        float below=saturate(1.-p.z*1.41);
        float age=(1.-smoothstep(.002,.104+.022*d.r,joint))*(.543+.814*vein.r);
        float sink=step(3.205,p.x)*step(p.y,1.692)*saturate(1.-abs(p.z-.91)*4.15);
        float water=1.-smoothstep(.017,.219,abs(p.z-1.207));
        float tide=(!female&&p.x>3.756&&p.y>1.678&&p.y<D-.2)?water:0.;
        stain=clamp(.28*age+.18*sink*(.642+d.r)+tide*max(0.,d.r+vein.g+.12)+.077*below,0.,.38);
        base*=float3(1.,.988,.979)*(1.+.074*d.r+.028*h.g)-float3(.521,.667,.772)*stain;
        r+=.032*d.r+.044*vein.r+.166*stain;
        slope=.0175*d.ba+.0042*h.ba+.013*vein.ba;
    }
    if(role==3){
        base*=1.+.076*d.r+.061*vein.r;
        slope*=.241;
    }
    if(role==4){
        base*=1.+.514*h.r+.326*vein.r+.074*h.g;
        r+=.096*h.r;
        slope=h.ba*float2(.0288,.016);
    }
    if(role==5||role==6){
        float splash=saturate(1.-abs(p.z-.241)*3.69);
        base*=float3(.926,.98,1.04)*(1.+.177*h.r+.109*d.r-.057*splash);
        r+=.163*h.r+.069*splash+.076*vein.r;
        slope=h.ba*.031+vein.ba*.016;
    }
    if(role==11||role==12){
        base*=1.+.134*d.r+.095*h.g;
        if(role==11)irradiance=lerp(irradiance,bakedAtten.xxx,.281);
    }
    r=clamp(r,.035,.917);
    N=normalize(N-slope.x*U-slope.y*B);
    float nv=saturate(dot(V,N));
    float3 fr=lerp(float3(.038,.038,.038),base,metal);
    fr+=(max(1.-r,fr)-fr)*pow(1.-nv,5.);
    // The window is an extended diffuse source in the reference rooms.
    // Keep the contact occlusion from the irradiance atlas. Do not multiply
    // the gunmetal backplate or the night channel by the daylight gain.
    float daylightGain=1.+day*lerp(.219,.103,metal);
    if(role==11)daylightGain+=.129*day;
    float3 result=base*irradiance*(1.-.889*metal)*(.865*daylightGain);
    float3 reflected=reflectedRoom(p,reflect(-V,N),D,r,day,fall);
    float valid=saturate(.38+dot(irradiance,float3(.46,.59,.344)));
    if(role==5||role==6){
        reflected*=float3(.763,.869,1.014);
        // Very broad brushed lobe from the high louvre, strongest on
        // the horizontal lip. Keep the reflected pipe edges subdued.
        float3 wash=normalize(float3(1.81,D-.07,2.6)-p);
        float glint=saturate(dot(reflect(-V,N),wash));
        reflected+=day*float3(.089,.103,.131)*pow(glint,12.)*saturate(N.z+.25);
    }
    result+=reflected*fr*valid;
    if(role==8){
        float silhouettes=1.-smoothstep(.015,.192,p.z-2.146+d.r*.1);
        result=lerp(float3(.018,.022,.037),lerp(float3(.777,1.023,1.546),float3(.064,.172,.079),silhouettes),day);
    }
    if(role==9)result=float3(3.82,3.98,4.1);
    if(role==10)result=float3(1.905,.003,.005);
    #ifndef ROOM_MIRRORED_1710
    if(role==7){
        float2 panel=(p.yz-float2(.294,1.11))/float2(.876,.948);
        half3 image=tex2Dlod(_RoomPanel,float4(panel+.000626*h.ba,0.,.45)).rgb;
        float dirt=saturate(.46+1.61*d.g+2.1*vein.r);
        float edge=1.-smoothstep(.011,.088,min(min(panel.x,1.-panel.x),min(panel.y,1.-panel.y)));
        image=image*float3(.852,.879,.896)+float3(.052,.047,.042)*dirt*(.195+edge*.668);
        result=lerp(result,image,step(.5,i.eye.w));
    }
    result=aerial(result,i.world);
    #endif
    return half4(max(half3(.001,.001,.001),result),1.);
  }
  ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
}
Fallback Off
}
