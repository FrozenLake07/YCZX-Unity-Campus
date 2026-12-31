Shader "Luming/Organs1710" {
// Opaque individual organs. The vertices form petal cups and paired leaf
// margins. No alpha masks, billboards, picture of a whole bush or face-camera rotation.
Properties {
 [NoScaleOffset] _LMTissue1710 ("Micro slope, dye and wax",2D)="gray"{}
}
SubShader {
 Tags { "RenderType"="Opaque" "Queue"="Geometry" }
 Cull Off
 CGINCLUDE
 #include "../Shaders/Luming.cginc"
 #include "../Shaders/Grove.cginc"
 #include "../Shaders/Mantle180.cginc"
 sampler2D _LMTissue1710;
 struct OrganIn {
    float4 vertex:POSITION;
    half4 pigment:COLOR;
    half4 tangentAO:TEXCOORD0;
    half4 leaf:TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
 };
 float role1710(OrganIn i){return floor(i.pigment.a*255.+.5);}
 float life1710(float n,float seed) {
    if(n!=2. && n!=3. && n!=11.)return 1.;
    // Whole heads enter dormancy. Companion greens and woody stems remain.
    float live=_LMSeason<.5?1.:_LMSeason<1.5?(n==11.?.97:.63):_LMSeason<2.5?.35:0.;
    return step(seed+.00001,live);
 }
 float3 organMove(OrganIn i,float3 p,float id,float seed){
    float h=i.leaf.w;
    float a=i.leaf.z;
    float tip=i.leaf.y;
    float2 q=unity_ObjectToWorld._m03_m23;
    float damp=(1.+.316*_LMWet)*(1.-.54*_LMSnow);
    bool atGate=id==7. || lmSouthBed180(p);
    if(id==12. || id==13.){
        // The short shoot is attached to the third section of a living
        // branch. Its root has elastic grade 1 of 3 in HedgeWind180.
        float3 root=unity_ObjectToWorld._m03_m13_m23;
        float cameraDistance=distance(root,_WorldSpaceCameraPos);
        UNITY_BRANCH if(cameraDistance<42.){
            float fall=1.-smoothstep(26.,42.,cameraDistance);
            float2 wave=lmSprig180(q,.61,_LMTest17);
            float rod=(1./9.)*fall*(1.-.2*_LMWet-.46*_LMSnow);
            float2 shift=wave*(.0092*rod);
            float bend=saturate(length(i.vertex.xyz)*2.1);
            p+=float3(shift.x,-.094*dot(wave,shift),shift.y);
            p.xz+=.0038*bend*bend*wave*(damp*fall);
        }
    }else if(id==8. || id==9.){
        p.z+=westReach(q,p);
        float phase=seed*6.28318;
        float spread=smoothstep(.23,.78,h);
        p.x+=.098*spread*sin(phase+.51*p.y);
        p.y+=.046*spread*sin(phase+dot(p.xz-q,float2(.95,.66)));
        if(_LMTest17<1.5){
            float wind=crownWind(p)+.086*sin(_Time.y*1.74+q.x*.82+q.y*1.38);
            p.x+=wind*h*h*(.024+.047*_LMWet);
            p.z+=tip*tip*.0014*sin(dot(p.xz,float2(1.389,2.31))+4.*_Time.y+a);
        }
    }else{
        if(atGate)p+=lmMantle180(p,_LMTest17,_LMWet,_LMSnow);
        if(_LMTest17<=1.5){
            float2 wave=lmSprig180(lerp(q,p.xz,.68),seed,_LMTest17);
            float2 side=float2(-wave.y,wave.x);
            float flutter=sin(_Time.y*6.71-dot(p.xz,float2(1.61,1.07))+a*9.46);
            float blade=(id==0.||id==3.||id==10.)?0.:tip*tip;
            float flex=(id==4.||id==5.)?.026:(id==7.?.0048:.0187);
            float weight=h*h*damp;
            float2 draft=weight*(flex*wave+.0054*blade*flutter*side);
            float drop=.48*dot(draft,draft)+.0017*weight*blade*flutter;
            p+=float3(draft.x,-drop,draft.y);
        }
    }
    return p;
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
  struct Output {
    float4 pos:SV_POSITION;
    float3 ws:TEXCOORD0;
    half4 normalAO:TEXCOORD1;
    half4 leaf:TEXCOORD2;
    half4 dye:TEXCOORD3;
    half weight:TEXCOORD5;
    SHADOW_COORDS(4)
  };
  Output vert(OrganIn v){
    UNITY_SETUP_INSTANCE_ID(v);
    Output o=(Output)0;
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float seed=groveSeed(unity_ObjectToWorld._m03_m23);
    float id=role1710(v);
    o.weight=(id==8.||id==9.)?groveWeight(unity_ObjectToWorld._m03_m23):1.;
    if(o.weight<.0001||life1710(id,seed)<.5)return (Output)0;
    float h=v.leaf.w;
    half3 col=v.pigment.rgb*v.pigment.rgb;
    float a=v.leaf.z;
    half variation=.896+.164*seed+.052*a;
    if(id==0.||id==9.||id==13.)col*=.852+.135*h;
    else if(id==8.||id==12.)col*=.91+.23*h;
    else if(id==2. || id==3. || id==11.)col*=half3(1.04,.84+.27*a,.84+.24*seed);
    else{
        if(lmSouthBed180(p)){
            half rear=smoothstep(-284.56,-284.02,p.z);
            half young=rear*smoothstep(.581,.842,p.y+.047*(a-.5));
            half newTip=(1.-rear)*smoothstep(.296,.534,p.y+(.085*a-.04));
            half3 tips=lerp(half3(.148,.218,.022),half3(.352,.415,.054),a);
            col=lerp(col,half3(.062,.048,.018)*(.72+.62*a),rear*.914);
            col=lerp(col,tips,saturate(young+.83*newTip));
        }
        col=foliage(col,seed,id==6.?.015:.169);
    }
    p=organMove(v,p,id,seed);
    o.pos=UnityWorldToClipPos(p);o.ws=p;
    o.normalAO=half4(UnityObjectToWorldNormal(2.*v.tangentAO.xyz-1.),v.tangentAO.w);
    o.leaf=half4((2.*v.leaf.x-1.)*1.38,v.leaf.yzw);
    o.dye=half4(col*variation,id);
    TRANSFER_SHADOW(o)
    return o;
  }
  half4 frag(Output i):SV_Target{
    if(i.weight<.99999)clip(i.weight-stipple(i.pos.xy));
    half3 n=normalize(i.normalAO.xyz);
    float3 toEye=_WorldSpaceCameraPos.xyz-i.ws;
    half dist=max(.001,length(toEye));
    half3 view=toEye/dist;
    half3 sun=_WorldSpaceLightPos0.xyz;
    half visible=SHADOW_ATTENUATION(i);
    half id=i.dye.w;
    half3 c=i.dye.rgb;
    half side=abs(i.leaf.x);
    half t=i.leaf.y;
    half seed=i.leaf.z;
    half h=i.leaf.w;
    half age=frac(seed*1.795+.31);
    half ao=i.normalAO.w;
    bool flower=abs(id-2.)<.25||abs(id-11.)<.25;
    bool woody=id<.5||id==13.||abs(id-9.5)<.7;
    float2 sx=ddx(i.leaf.xy),sy=ddy(i.leaf.xy);
    float3 px=ddx(i.ws),py=ddy(i.ws);
    half scale=length(abs(sx)+abs(sy));
    half close=(1.-smoothstep(.094,.487,scale))*(1.-smoothstep(3.2,12.,dist));
    half vein=(1.-smoothstep(.01,.036+scale*.83,side))*(1.-t*t);
    half branch=frac((t-(.226+.143*age)*side+.067*i.leaf.x)*(5.5+1.52*seed)+.5)-.5;
    half rib=(1.-smoothstep(.013,.133,abs(branch)))*(1.-saturate(side));
    half edge=smoothstep(.89,1.,side);
    half wet=saturate(_LMWet*ao);
    if(dot(n,view)<0.)n=-n;
    half rough=.43+.147*age-.154*wet;
    if(!woody && id!=3.){
        // The shape is modelled. Only the millimetre-scale fibres, vein
        // relief and variations of the wax film are filtered in this lookup.
        half shade=flower?.025:0.;
        half ribbing=flower?0.:(.51*vein+.084*rib);
        c+=close*ribbing*half3(.031,.034,.006);
        UNITY_BRANCH if(close>.009){
            bool stripe=id==4. || id==7. || id==8. || id==12.;
            float2 bias=float2(flower?.5:0.,stripe?.5:0.);
            float2 uv=clamp(float2(.5,.065)+float2(.395,.87)*i.leaf.xy,.012,.988);
            float2 zoom=float2(.1975,.435);
            half4 tissue=tex2Dgrad(_LMTissue1710,bias+.5*uv,sx*zoom,sy*zoom);
            half hDye=tissue.b-.489;
            half wax=tissue.a-.5;
            half3 stain=flower?half3(.78,.90,.76):half3(1.25,1.058,.62);
            c*=1.+close*(stain*hDye+(.093*vein-.039*edge)*(flower?0.:1.));
            rough+=close*(.392*wax+.064*ribbing);
            // Surface gradients let this work on two-sided blades without
            // padding the vertex buffers with tangents.
            float3 U=cross(py,n),V=cross(n,px);
            float guide=dot(U,px)>=0.?1.:-1.;
            float3 tangent=U*sx.x+V*sy.x;
            float3 along=U*sx.y+V*sy.y;
            tangent*=rsqrt(max(dot(tangent,tangent),1e-18));
            along*=rsqrt(max(dot(along,along),1e-18));
            float3 slope=tangent*(2.*tissue.r-1.)+along*(2.*tissue.g-1.);
            n=normalize(n+guide*close*(flower?.57:.916)*slope);
        }
        half underside=smoothstep(.173,.71,-n.y);
        c*=1.+half3(.097,.059,.168)*underside;
        rough+=.103*underside+shade;
    }else rough=.735;
    rough=clamp(rough,.231,.932);
    c*=1.-.121*wet;
    half frost=smoothstep(.3,.87,h)*saturate(n.y*.88+.21)*_LMSnow;
    c=lerp(c,half3(.701,.759,.818),frost);
    int qa=(int)(_LMTest17+.5);
    if(qa>=11&&qa<=13)return foliageCheck(qa,n,visible);
    if(qa==3)return half4(c,1.);
    if(qa==4)return half4(rough.xxx,1.);
    if(qa==5)return half4(n*.5+.5,1.);
    if(qa==8)return half4(i.leaf.xy*.5+.5,seed,1.);
    if(qa==1)c=.38;
    half cosine=dot(n,sun);
    half beam=saturate(.16+.84*cosine);
    half align=saturate(-dot(sun,view));
    half back=(woody?.015:flower?.637:.437)*saturate(.064-cosine)*(.75+.88*align*align);
    half3 transmit=lerp(half3(1.087,1.024,.713),half3(1.04,.91,.89),flower?1.:0.);
    half3 H=sun+view;H*=rsqrt(max(.0001,dot(H,H)));
    half sheen=pow(saturate(dot(n,H)),max(13.,148.-157.*rough));
    half rim=1.-saturate(dot(view,n));rim*=rim;
    half3 sky=groveSky(saturate(.45+.29*n.y+.31*h));
    sky*=.42+.69*ao;
    half3 key=_LightColor0.rgb*(visible*(.47+.53*ao));
    half3 result=c*(sky+key*(.084+.748*beam+back*transmit));
    if(flower)result+=sky*rim*(.011+.014*t)*half3(1.,.824,.774);
    result+=key*(.019+.037*(1.-rough)+.09*wet)*sheen*ao*beam;
    result+=sky*(.009*rim*rim*ao);
    return half4(aerial(result,i.ws),1.);
  }
  ENDCG
 }
 Pass {
  Tags { "LightMode"="ShadowCaster" }
  ColorMask 0 ZWrite On
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vdepth
  #pragma fragment fdepth
  #pragma multi_compile_instancing
  #pragma multi_compile_shadowcaster
  float4 vdepth(OrganIn v):SV_POSITION {
    UNITY_SETUP_INSTANCE_ID(v);
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float seed=groveSeed(unity_ObjectToWorld._m03_m23);
    float id=role1710(v);
    if(life1710(id,seed)<.5)return 0.;
    if(id==8.||id==9.){
        float2 q=unity_ObjectToWorld._m03_m23;
        float w=abs(UNITY_MATRIX_P._m33)>.5?groveShadowWeight(q):groveWeight(q);
        if(w<.001)return 0.;
    }
    float4 clipPos=UnityWorldToClipPos(organMove(v,p,id,seed));
    if(abs(UNITY_MATRIX_P._m33)>.5)clipPos=UnityApplyLinearShadowBias(clipPos);
    return clipPos;
  }
  half4 fdepth():SV_Target{return 0.;}
  ENDCG
 }
}
}
