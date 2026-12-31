Shader "Luming/Fountain177" {
SubShader {
 Tags {"RenderType"="Transparent" "Queue"="Transparent-40"}
 ZWrite Off Cull Back Blend SrcAlpha OneMinusSrcAlpha
 Pass {
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #pragma target 4.0
  #include "Luming.cginc"
  float3 _Solar;
  float _LMTest17;
  struct flow {
    float4 pos:SV_POSITION;
    float3 local:TEXCOORD0;
    nointerpolation float3 origin:TEXCOORD1;
    nointerpolation half2 state:TEXCOORD2;
    float3 coordinates:TEXCOORD3;
  };
  flow vert(float4 vertex:POSITION,half4 c:COLOR) {
    float3 p=mul(unity_ObjectToWorld,vertex).xyz;
    flow o;
    o.coordinates=0.;
    if(c.a>.09) {
        // Tag 30. All five weir steps live near the same local origin.
        o.origin=float3(42.42,0.,-225.7);
        o.local=p-o.origin;
        float packed=round(255.*c.r);
        float style=floor(packed/64.);
        o.state=half2(-1.,style);
        // Droplets store XYZ relative to their own bounds. Sheets and
        // filaments store open-edge distance in the blue coordinate here.
        o.coordinates=float3(c.gb,(packed-style*64.)/63.);
        o.pos=UnityWorldToClipPos(p);
        return o;
    }
    // Each brass nozzle has its own phase. Both ends remain seated.
    float id=round(p.x*(1./1.260));
    o.origin=float3(id*1.260,-.097,-251.686);
    float3 d=p-o.origin;
    half ring=step(.01,c.a);
    half spray=step(.838,c.r);
    o.state=half2(ring,spray);
    float t=_Time.y+id*1.8912;
    float h=saturate(d.y*4.4);
    float2 drift=float2(sin(13.*d.y+t*5.28),cos(25.*d.y-t*4.711));
    d.xz+=drift*((.0024+.0039*spray)*h);
    d.y+=h*(.0043+.0028*spray)*sin(dot(d.xz,float2(32.2,57.23))-6.8*t);
    o.local=d;
    o.pos=UnityWorldToClipPos(o.origin+d);
    return o;
  }
  float swirl(float3 p){
    float3 grid=floor(p), w=frac(p);
    w=w*w*(3.-2.*w);
    float seed=dot(grid,float3(1.,67.,117.));
    float4 p0=seed+float4(0.,67.,117.,184.);
    float4 u=frac(p0*.10311);
    float4 v=frac((p0+1.)*.10311);
    u=u*(u+33.733)+.1373;
    v=v*(v+33.733)+.1373;
    float4 q=lerp(frac(u*(1.+u)),frac(v*(1.+v)),w.x);
    return lerp(lerp(q.x,q.y,w.y),lerp(q.z,q.w,w.y),w.z)*2.-1.;
  }
  // The weir occupies an existing forest-side draw group. The water, foam
  // and silver threads share a local coordinate, including at all five lips.
  half4 lmCascade(flow i,float3 p,float3 v,float dist) {
    float3 d=i.local;
    float3 n=cross(ddy(d),ddx(d));
    n*=rsqrt(max(1.e-19,dot(n,n)));
    float t=_Time.y;
    float pixel=max(length(ddx(d)),length(ddy(d)));
    half live=1.-smoothstep(.0029,.0137,pixel);
    // On this mesh the advancing direction is +Z on horizontal rock shelves
    // and -Y on vertical faces. Vary the filament speed as the water falls.
    float q=d.z-d.y*.606;
    half drop=1.-smoothstep(.22,.93,abs(n.y));
    float2 axis=float2(d.x,q);
    float curl=swirl(float3(axis*float2(12.55,4.2)-float2(0.,t*1.49),d.z*3.3));
    float x=d.x+.008*curl+.0033*sin(d.x*15.4+q*16.3-t*3.47);
    float threads=swirl(float3(x*83.2,q*10.8-t*4.1,d.z*5.7));
    float ripple=swirl(float3(d.x*27.7+.36*curl,q*31.-t*6.29,d.z*6.6));
    float filament=swirl(float3(x*204.,q*21.7-t*6.84,d.z*9.5));
    float foam=swirl(float3(d*float3(123.3,54.,79.1))+float3(0.,t*5.9,-t*2.08));
    half stream=i.state.y;
    half froth=step(1.5,stream);
    half ribbon=step(.5,stream)-froth;
    float lines=(threads*.89+filament*.45*live+curl*.29);
    float fleck=ripple*.64+foam*.72*live;
    float fine=swirl(float3(x*351.7+.92*threads,q*76.42-t*12.37,d.z*18.65));
    half micro=1.-smoothstep(.0017,.0067,pixel);
    half side=lerp(.142,.414,drop);
    half turbulence=live*(.736*filament+.33*foam+.54*ripple)+micro*fine*.72;
    half broken=smoothstep(.117,.868,.54*turbulence+.66*lines);
    half sparkle=smoothstep(.418,.989,turbulence+.133*lines);
    float3 crossFlow=normalize(float3(1.,.016,-.008));
    float3 tangent=cross(n,crossFlow);
    // Reducing the wave slope towards distant views also limits specular flicker.
    float3 wave=(crossFlow*lines*side+tangent*fleck*.278)*(.211+.789*live);
    float3 normal=normalize(n+wave+(.188*live)*float3(ripple,threads,filament)
                             +turbulence*float3(.159,.066,.135));
    float3 ref=reflect(-v,normal);
    half incidence=1.-saturate(abs(dot(v,normal)));
    half fres=.0204+.9796*incidence*incidence*incidence*incidence*incidence;
    half day=(1.-_LMNight)*(1.-.18*_LMCloud)+.031;
    half3 sky=lerp(hazeTint(),half3(.792,.892,.956)*day,.55);
    half3 reflected=lerp(half3(.067,.091,.063)*day,sky,smoothstep(-.04,.76,ref.y));
    half glint=pow(saturate(dot(ref,_Solar)),94.)*smoothstep(.012,.30,_Solar.y)*day*(1.-_LMCloud)*(.25+.75*live);
    half air=smoothstep(.11,.96,.31*curl+.644*lines+.47*fleck+.12*drop);
    half impact=saturate(.574+.47*foam+.14*curl);
    half scatter=saturate(.114+.275*air+.081*drop+.143*ribbon+.64*froth*impact+.17*broken+.145*sparkle);
    half3 mixed=lerp(half3(.063,.112,.102)*day,reflected,saturate(.076+.72*fres+.092*air));
    mixed=lerp(mixed,half3(.733,.875,.879)*day,scatter);
    mixed+=glint*half3(2.08,1.97,1.67);
    // Interpolate coverage inside the existing triangles, fading out their
    // rectangular ends. Project each tiny air pocket onto the view plane
    // instead of lighting the hard facets of the original ten-vertex hull.
    float3 local=i.coordinates*2.-1.;
    float3 radial=local-v*dot(local,v);
    half bead=1.-smoothstep(.002,.515,dot(radial,radial));
    half edge=smoothstep(.015,.858,i.coordinates.z);
    half irregular=.73+.23*turbulence+.082*curl;
    half coverage=saturate((.052+.97*edge)*irregular+(.109+.147*edge)*broken+.061*sparkle);
    half sheet=clamp(.267+.135*drop+.071*lines+.279*air+.48*fres+.13*turbulence,.126,.824);
    mixed+=half3(1.16,1.24,1.29)*day*(.083*broken+.287*sparkle+.072*air);
    half strands=.021+.133*air+.158*smoothstep(.065,.856,lines)+.055*fres;
    half particles=.024+.44*impact+.121*air;
    coverage=lerp(coverage,bead*bead*(.327+.49*impact+.128*sparkle),froth);
    half alpha=lerp(lerp(sheet,strands,ribbon),particles,froth);
    alpha=clamp((alpha+.42*glint)*coverage,.0,.90);
    if(_LMTest17==5.)return half4(.5+.5*normal,1.);
    if(_LMTest17>=3. && _LMTest17<=8.)discard;
    return half4(aerial(mixed,p),alpha);
  }
  half4 frag(flow i):SV_Target {
    float3 d=i.local;
    float3 p=i.origin+d;
    float3 view=_WorldSpaceCameraPos-p;
    float dist=length(view);
    float3 v=view*rcp(max(.002,dist));
    UNITY_BRANCH if(i.state.x<0.)return lmCascade(i,p,v,dist);
    float t=_Time.y+.823*i.origin.x;
    float r=length(d.xz);
    // Transport the highlights from the air-rich core to the descending jets.
    float phase=(r*1.21+d.y*clamp(.813-14.7*r,-.92,.96));
    float3 n=cross(ddy(d),ddx(d));
    n*=rsqrt(max(1.e-22,dot(n,n)));
    float width=max(length(ddx(d)),length(ddy(d)));
    float detail=1.-smoothstep(.003,.019,width);
    float3 cell=float3(d.x*144.,phase*88.-t*4.9,d.z*151.)+float3(.8,7.602,-9.216);
    float eddy=swirl(cell);
    float a=sin(136.*phase-16.3*t+sin(d.x*112.+d.z*132.-6.5*t)+eddy*2.73);
    float b=sin(d.x*113.-d.z*89.-d.y*83.+9.1*t);
    float c=sin(d.z*206.-d.x*164.+d.y*272.-37.31*t);
    float crest=sin(r*76.-t*4.34+d.x*6.7+sin(d.z*29.3));
    half ring=i.state.x;
    half froth=i.state.y;
    float3 radial=float3(d.x,.001,d.z)*rsqrt(max(1.e-6,r*r));
    half3 face=lerp(n,float3(.0,1.,.0)+radial*crest*.172,ring*.86);
    face=normalize(face+float3(a,c,b)*(.29-.229*ring)*detail);
    float3 reflected=reflect(-v,face);
    half incidence=1.-saturate(abs(dot(face,v)));
    half f=incidence*incidence;
    half fres=.0204+.9796*f*f*incidence;
    half3 sky=hazeTint();
    half day=(1.-_LMNight)*(.98-.22*_LMCloud)+.024;
    half3 light=lerp(sky,half3(.905,.974,1.)*day,.447);
    half scatter=detail*(a*.198+b*.184+c*.242+eddy*.551);
    half glint=pow(saturate(dot(reflected,_Solar)),48.)*smoothstep(.012,.265,_Solar.y)*day*(1.-_LMCloud);
    half sheen=smoothstep(.42,.895,scatter)+.48*fres;
    half air=saturate(.215+.422*froth+.64*scatter+.257*incidence);
    half3 mixed=light*(.25+.38*saturate(.55+.45*reflected.y)+.331*air+.334*sheen);
    mixed+=half3(1.76,1.43,1.23)*glint;
    half opacity=clamp(.078+.146*froth+.247*scatter+.136*f+.281*sheen+.24*glint,.033,.714);
    // The physical wave comes from the pool normal. These old crest
    // strips carry only the highlights at impact.
    half crestAlpha=.007+.091*smoothstep(.1,1.,crest+.19*b)+.31*glint;
    // Keep white water legible as individual filaments shrink below a pixel.
    half subpixel=smoothstep(4.3,11.,dist)*(1.-ring);
    opacity=lerp(min(opacity+.126*subpixel*air,.774),crestAlpha,ring);
    mixed*=1.+.116*subpixel*air;
    if(_LMTest17==5.)return half4(.5+.5*face,1.);
    if(_LMTest17>=3. && _LMTest17<=8.)discard;
    return half4(aerial(mixed,p),opacity);
  }
  ENDCG
 }
}
}

