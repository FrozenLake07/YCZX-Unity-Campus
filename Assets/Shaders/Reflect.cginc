// Half resolution, opaque floor reflection. View space uses positive Z.
// All ray steps and reprojections use the same depth UV as the contact pass.
float4x4 _Basis;
float3 _CameraOrigin, _WorldUp;
float4 _SunView;
float _LMNight,_LMWet,_LMCloud,_LMMist,_LMSnow;
sampler2D _Glints, _GlowWide,_LMRoof,_Haze;
float3 _Solar;
float2 colourUV(float2 u){
 #if UNITY_UV_STARTS_AT_TOP
 if(_MainTex_TexelSize.y<0)u.y=1-u.y;
 #endif
 return u;
}
float3 viewAt(float2 uv,float z){return float3((uv*2.-1.)*_ViewScale.xy,1.)*z;}
float2 projectRay(float3 p){return .5+.5*p.xy/(p.z*_ViewScale.xy);}
float3 difference(float2 uv,float3 p,float2 dx){
    float3 a=p-viewAt(uv-dx,depthAt(uv-dx));
    float3 b=viewAt(uv+dx,depthAt(uv+dx))-p;
    return abs(a.z)<abs(b.z)?a:b;
}
// Low, horizontal planted surfaces, including dark grass and dormant straw.
// The nearest 12.5 cm cell is sufficient for half-resolution reflections.
// Eight adjacent X cells per unfiltered byte. No change to sidewalk, snow or roof data.
sampler2D _LM179Soil;
bool lmGrass179(float3 world) {
    int2 ij=int2(floor((world.xz+float2(256.,304.))*8.));
    if(any(ij<0)||any(ij>=4096))return false;
    float2 uv=(float2(ij.x >> 3,ij.y)+.5)*float2(1./512.,1./4096.);
    int cells=int(tex2Dlod(_LM179Soil,float4(uv,0.,0.)).r*255.+.5);
    return (cells & (1 << (ij.x & 7))) != 0;
}
float4 _GlintMask179;
bool glintOutside179(float2 uv){
    return dot(float3(uv,1.),_GlintMask179.xyz)<0.;
}
half4 traceSurface(v2f_img i):SV_Target {
   UNITY_BRANCH if(glintOutside179(i.uv))return 0;
   float2 stepUV=_ViewScale.zw;
   float2 uv=(floor(i.uv/stepUV)+.5)*stepUV;
   float depth=depthAt(uv);
   if(depth>32.||depth<.22)return 0;
   float3 p=viewAt(uv,depth);
   float3 deltaX=difference(uv,p,float2(stepUV.x,0));
   float3 deltaY=difference(uv,p,float2(0,stepUV.y));
   float3 n=normalize(cross(deltaY,deltaX));
   float3 incident=normalize(p);
   float cosine=-dot(incident,_WorldUp);
   if(dot(n,_WorldUp)<.988||cosine<.046||cosine>.954)return 0;
   float3 world=_CameraOrigin+mul((float3x3)_Basis,p);
   half3 base=tex2Dlod(_MainTex,float4(colourUV(uv),0,0)).rgb;
   float green=smoothstep(.011,.045,base.g-max(base.r,base.b)*1.21);
   if(world.y<-.505||green>.89)return 0;
   // Refuse specular ray marches at the emitting surface, before any hit tests.
   UNITY_BRANCH if(world.y<.06 && lmGrass179(world))return 0;
   // Leave the three water surfaces completely to their dedicated planar cameras.
   if(abs(world.y+.322)<.032&&world.z< -145&&world.x>14.&&world.x<84.)return 0;
   if(abs(world.y-.115)<.024&&abs(world.z+108.765)<12.&&abs(world.x)<9.1)return 0;
   half inside=smoothstep(-.39,-.274,world.y);
   half smoothness=lerp(.024,.315,inside);
   // Do not apply polished stone reflections to sport rubber or training mats.
   if(world.y>.128 && world.y<1.07 && world.x>79. && world.x<131. && world.z>-207.64 && world.z<-172.756){
       if(world.x>112.61 || (world.x<105.76 && world.z<-191.68))smoothness=.025;
       else if(world.x<105.76)smoothness=.121;
   }
   bool wetTrace179=_LMWet!=0. || _GlintMask179.w>1.5;
   half rain=0., patch=0.;
   float2 q=world.xz;
   UNITY_BRANCH if(wetTrace179){
   float roof=tex2Dlod(_LMRoof,float4(world.xz/512.+float2(.5,.59375),0,0)).r*63.75-8.;
   rain=_LMWet*(1-smoothstep(.32,.65,roof-world.y));
   float water=.51+.24*sin(.87*q.x+2.8*sin(q.y*.83))+.21*sin(q.y*2.9+q.x*.67)+.14*sin(dot(q,float2(5.2,-4.8)));
   patch=smoothstep(.18,.78,water);
   }
   float intensity=(smoothness+rain*(.23+.792*patch))*(.131+.69*pow(1.-cosine,3.14))*(1.-green)*(1.-smoothstep(17.,32.,depth))*(1.-_LMSnow*.84);
   if(intensity<.008)return 0;
   float3 dir=reflect(incident,_WorldUp);
   UNITY_BRANCH if(wetTrace179){
   dir.x+=rain*.005*sin(dot(q,float2(45.,72.)));
   dir.y+=rain*.009*sin(q.y*71.+sin(q.x*32.));
   }
   float2 hit=0;
   float t0=.041;
   [loop]for(int k=0;k<28;k++){
      float t=.11+.055*k+.019*k*k;
      float3 v=p+dir*t;
      if(v.z<.08)break;
      float2 at=projectRay(v);
      if(any(abs(at-.5)>.497))break;
      float dz=v.z-depthAt(at);
      if(dz>0. && dz<.115+(t-t0)*2.25){
         float a=t0,b=t;
         [unroll]for(int s=0;s<4;s++){
            float mid=(a+b)*.5;
            float3 v2=p+dir*mid;
            if(v2.z>depthAt(projectRay(v2)))b=mid;else a=mid;
         }
         float3 ray=p+dir*b;
         hit=projectRay(ray);
         float gap=abs(ray.z-depthAt(hit));
         float edge=max(abs(hit.x-.5),abs(hit.y-.5));
         float fade=(1.-smoothstep(.401,.5,edge))*(1.-smoothstep(.042,.25,gap))*smoothstep(.071,.3,b)*(1.-smoothstep(9.,15.,b));
         if(fade<.001)return 0;
         float2 tex=colourUV(hit);
         float2 blur=stepUV*min(10.,.99+b*(1.21-.965*rain));
         half3 traced=tex2Dlod(_MainTex,float4(tex,0,0)).rgb*.264;
         traced+=tex2Dlod(_MainTex,float4(tex+blur*float2(-.888,.53),0,0)).rgb*.184;
         traced+=tex2Dlod(_MainTex,float4(tex+blur*float2(.888,-.53),0,0)).rgb*.184;
         traced+=tex2Dlod(_MainTex,float4(tex+blur*float2(.423,.81),0,0)).rgb*.184;
         traced+=tex2Dlod(_MainTex,float4(tex-blur*float2(.423,.81),0,0)).rgb*.184;
         return half4(min(traced,2.2),1.)*(intensity*fade);
      }
      t0=t;
   }
   return 0;
}
// Bilinear temporary RT, no mips. Explicit LOD permits a divergent branch.
float4 glintTap179(float2 uv){return tex2Dlod(_Glints,float4(uv,0,0));}
half4 resolveLight(float2 uv){
   half4 gathered179=0;
   UNITY_BRANCH if(!glintOutside179(uv)){
   float2 d=_ViewScale.zw*1.68;
   half4 c=glintTap179(uv)*.387;
   c+=(glintTap179(uv+float2(d.x,0))+glintTap179(uv-float2(d.x,0)))*.123;
   c+=(glintTap179(uv+float2(0,d.y))+glintTap179(uv-float2(0,d.y)))*.1835;
   gathered179=c;
   }
   return gathered179;
}


// Integrate sunlit air through the campus height field. Use axial depth to cap
// the ray at the first opaque surface so a nearby wall never receives a sun streak.
float litAir(float3 p){
    float h=tex2Dlod(_LMRoof,float4(p.xz*(1./512.)+float2(.5,.59375),0,0)).r*63.75-8.;
    return smoothstep(-.13,.48,p.y-h);
}
half2 scatter(v2f_img i):SV_Target{
    float2 uv=i.uv;
    float d=depthAt(uv);
    float3 ray=viewAt(uv,1.);
    float mu=saturate(dot(normalize(ray),_SunView.xyz));
    // Let the illuminated air fade with the low sun, without a threshold flash.
    float fade=smoothstep(.001,.35,_SunView.w)*(1.-smoothstep(.80,.985,_LMNight));
    if(fade<=0. || _LMCloud>.95 || d<.42 || mu<.18)return half2(0,d);
    float span=min(d,68.);
    float3 dir=mul((float3x3)_Basis,ray);
    float phase=frac(dot(i.pos.xy,float2(.75487766,.56984029)));
    float amount=0;
    float3 sun=_Solar;
    [unroll]for(int j=0;j<12;j++){
       float3 pos=_CameraOrigin+(j+phase)*dir*(span/12.);
       float visible=litAir(pos);
       visible*=litAir(pos+sun*1.26);
       visible*=litAir(pos+sun*4.39);
       visible*=litAir(pos+sun*12.23);
       visible*=litAir(pos+sun*28.65);
       amount+=visible;
    }
    float w=(.002+.004*_Dusk+.008*_LMMist)*span*(1.-.91*_LMCloud)*(1.-_LMNight)*pow(mu,5.2);
    return half2(amount*w*fade/12.,min(400.,d));
}
float4 _AirMask179;
half beamAt(float2 uv){
    // Lens expands the sun half-space to cover all nine bilinear taps.
    // A zero mask keeps the original gather, including when unbound.
    half result179=0.;
    UNITY_BRANCH if(dot(float3(uv,1.),_AirMask179.xyz)>=0.){
    float lum=0,sum=.012;
    float d=depthAt(uv);
    [unroll]for(int j=-1;j<=1;j++)[unroll]for(int k=-1;k<=1;k++){
       half2 air=tex2Dlod(_Haze,float4(uv+float2(j,k)*_ViewScale.zw*3.,0,0)).rg;
       float w=exp2(-abs(air.y-d)*2./max(.1,d));
       lum+=air.x*w;sum+=w;
    }
    result179=lum/sum;
    }
    return result179;
}
