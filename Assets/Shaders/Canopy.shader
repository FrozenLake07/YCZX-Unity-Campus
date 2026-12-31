Shader "Luming/Canopy" {
Properties {
 [NoScaleOffset] _LM1710Leaf ("Attached leaves · form and sky",2D)="black"{}
 [NoScaleOffset] _LM177Layers ("Spring florets · linear",2DArray)=""{}

 [NoScaleOffset] _LM177PlantColour ("Understory · pigment and shape",2D)="white"{}
 [NoScaleOffset] _LM177PlantFrame ("Understory · normal and openness",2D)="white"{}
 _MainTex ("Baked canopy",2D)="white"{}}
SubShader {
 Tags {"RenderType"="TransparentCutout" "Queue"="AlphaTest"}
 Cull Off
 CGINCLUDE
 #include "Luming.cginc"
 #include "Grove.cginc"
 #ifndef SHADOW_COORDS
 #define SHADOW_COORDS(idx)
 #endif
 #ifndef TRANSFER_SHADOW
 #define TRANSFER_SHADOW(o)
 #endif
 sampler2D _MainTex;
 UNITY_DECLARE_TEX2DARRAY(_LM177Layers);
 sampler2D _LMCrowns;
 float _LMCrownsReady, _LM3DBeds1710;
 struct Vin {float4 vertex:POSITION;float4 uv:TEXCOORD0;half4 tint:COLOR;
    #if defined(LM_LEAF_CELLS_1710) && defined(SHADER_API_D3D11)
    float4 lmBase:TEXCOORD1;
    float4 lmSpan:TEXCOORD2;
    #endif
 };
 struct VOut {
    float4 pos:SV_POSITION;
    float4 uv:TEXCOORD0;
    float3 ws:TEXCOORD1;
    half4 tint:COLOR;
    SHADOW_COORDS(2)
    float4 paramsTree:TEXCOORD3;
    half3 crown:TEXCOORD4;
    #if defined(SHADER_API_D3D11)
    float coverage179:SV_CullDistance0;
    #endif
    float4 overhead:TEXCOORD5;
    #if defined(LM_LEAF_CELLS_1710) && defined(SHADER_API_D3D11)
    nointerpolation float4 lmBase:TEXCOORD6;
    nointerpolation float4 lmSpan:TEXCOORD7;
    nointerpolation float4 lmLoad:TEXCOORD8;
    nointerpolation float2 lmRock:TEXCOORD9;
    #endif
 };
 #include "Leaf180.cginc"
 VOut vert(Vin v){
    VOut o=(VOut)0;
    int code=(int)(v.tint.a*255+.5);
    // Legacy plant projections survive only in the planar lake reflection
    // and on hardware with no instancing support. Depth follows colour.
    bool trunk=code>=32;
    int family=trunk?code-32:code;
    bool replaceable=family==1||family==3||family==4||
                     (family==0&&_LMGardenReady>.5)||((family==2||family==5)&&_LMPinesReady>.5);
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float2 root=v.uv.zw;
    float2 span=p.xz-root;
    float2 eye=_WorldSpaceCameraPos.xz-root;
    float2 lateral=span*rsqrt(max(.000001,dot(span,span)));
    float2 facing=eye*rsqrt(max(.000001,dot(eye,eye)));
    float h=frac(v.uv.y*4);
    float seed=code<6||trunk?groveSeed(root):saturate((v.tint.r-.775)*4.35);
    // The atlas has a small, species-specific offset at the trunk.
    float pivot=code==1?.02014:code==3?.017:code==4?.03742:code==0?.0316:
                code==2?-.00384:code==5?.00219:0.;
    float x=frac(v.uv.x*4)-.5+pivot;
    float edge=0;
    o.overhead=0.;
    half3 dome=0.;
    if(trunk){
        // The trunk in the texture already forks. Only the root cylinder
        // needs to be solid. Taper its upper ring inside the painted stem.
        // The campus has root rings below +0.03 m and top rings above +1 m.
        if(p.y>.55){
            p.xz=root+span*.14;
            p.y=p.y*.51-.13;
        }
    }else{
        if(code<6){
            // Keep each original axis and pivot. From above, a strictly
            // vertical baked canopy collapses to a radial line. Incline the
            // crowns around their own centre, independent of camera azimuth.
            float width=length(span)/max(.07,abs(x));
            float centre=p.y-(h-.63)*width;
            // The canopy-top projection is visible only from above. Looking
            // up from the road at a tall tree must not lift its entire
            // billboard or turn the painted trunk into a hanging branch.
            float rise=max(0.,_WorldSpaceCameraPos.y-centre);
            float altitude=rise*rsqrt(max(.001,rise*rise+dot(eye,eye)));
            float tilt=abs(UNITY_MATRIX_P._m33)>.5?0.:smoothstep(.34,.91,altitude)*.882;
            float2 axis=lateral*sign(x);
            float2 across=float2(-axis.y,axis.x);
            float stroke=(h-.63)*width;
            if(_LMCrownsReady>.5){
                // At steep elevation use the real projection of this source
                // crown, centred on the original root. Only one of the three
                // planes carries the top, so a trunk cannot lie on its side.
                float blend=smoothstep(.31,.90,altitude);
                if(abs(UNITY_MATRIX_P._m33)>.5)blend=0.;
                float2 q=frac(v.uv.xy*4.);
                float2 unit=axis*(q.x-.5)+across*(q.y-.5);
                float spin=seed*6.283185;
                float2 preferred=float2(cos(spin),sin(spin));
                float primary=step(.8660254,abs(dot(axis,preferred)));
                float row=step(2.5,(float)code);
                float2 cell=float2((float)code-row*3.,row);
                o.overhead=float4((cell+q)*float2(1./3.,.5),blend,primary);
                p.xz=lerp(p.xz,root+unit*(width*1.34),blend);
                p.y=lerp(p.y,centre+width*.081,blend);
                dome=half3(unit.x*1.63,.43,unit.y*1.63);
            }else{
                p.xz+=across*(stroke*tilt);
                p.y-=stroke*(1.-sqrt(max(.001,1.-tilt*tilt)));
            }
        }
        if(code==3)p.z+=westReach(root,p);
        if(code<6){
            // Match the lateral envelope of the solid branch LOD.
            float wave=crownWind(p)+.086*sin(_Time.y*1.74+root.x*.82+root.y*1.38);
            if(_LMTest17<1.5)p.x+=wave*(.024+_LMWet*.047)*h*h;
        }else{
            bool bush=(code==6||code==7)&&v.tint.b<.251;
            bool cap=bush&&v.tint.b>.15;
            if(code==13 && v.tint.b>.15)h=.256;
            if(cap)h=.652;
            float2 draft=lmWind180(p.xz,seed,_LMTest17);
            float spring=bush?.018:(code==14?.027:(code==13?.004:.009));
            float bend=spring*(1.+.58*_LMWet)*(1.-.61*_LMSnow);
            if(bush){
                // The two upper corners twist in opposite directions. A
                // lower edge remains planted and the top view rides with it.
                float side=2.*x;
                float lean=side*(.018+.016*seed);
                float2 turn=float2(2.*seed-1.,1.-2.*abs(2.*seed-1.));
                p.xz+=turn*lean*h;
                p.y+=cap?lean*(frac(4.*v.uv.y)-.5):-.29*abs(lean)*h;
                bend*=1.+side*.22;
            }
            p.xz+=draft*bend*h*h;
        }
        if(code<6){
            // Reduce the dark stripe made by a crossed card almost edge-on.
            float above=max(0.,_WorldSpaceCameraPos.y-5.);
            float top=smoothstep(.28,.87,above*rsqrt(max(.001,above*above+dot(eye,eye))));
            edge=smoothstep(.806,.954,abs(dot(lateral,facing)))*(1.-top);
        }
    }
    #if defined(LM_LEAF_CELLS_1710) && defined(SHADER_API_D3D11)
    o.coverage179=.9999;
    patch1710(v,p,o,seed);
    #endif
    o.pos=UnityWorldToClipPos(p);
    o.ws=p;o.uv=v.uv;o.tint=v.tint;
    o.paramsTree=float4(replaceable?groveWeight(root):0,seed,h,edge);
    if((code==8||code==9)&&_LMShrubReady>.5)
       o.paramsTree.x=1.-_GroveMirror;
    // The stem is a real octagonal mesh. The other triangles cut the crown
    // through its axis, so reconstruct a soft convex normal across each card.
    // Keep the broad lobe centred on the tree. The remaining small view
    // term softens the join where the projections cross the central axis.
    float2 face=trunk?lateral:lateral*abs(x)*2.33+facing*.23;
    o.crown=half3(face.x,trunk?.035:(h-.614)*2.56,face.y);
    o.crown=lerp(o.crown,dome,o.overhead.z);
    o.paramsTree.z=lerp(h,.75,o.overhead.z);
    // The stipple maximum is .9995. Only discard *whole* primitives
    // proven empty in the current pass, including in camera depth.
    #if defined(SHADER_API_D3D11)
    #if defined(LM_LEAF_CELLS_1710) && defined(SHADER_API_D3D11)
    o.coverage179=min(o.coverage179,.9999-o.paramsTree.x);
    #else
    o.coverage179=.9999-o.paramsTree.x;
    #endif
    #endif
    TRANSFER_SHADOW(o);
    if(code>=6&&code<=15&&_LM3DBeds1710>.5&&_GroveMirror<.5)
        o.pos=float4(0.,0.,-3.,1.);
    return o;
 }
 // Offset small groups of leaves in atlas space, anchored to each tree.
 // The base and first main stems remain in their original positions.
 float2 plantUV(VOut i,int code){
    float2 uv=i.uv.xy;
    if(code<6 && _LMQuality>.5){
        float2 q=frac(uv*4.);
        float2 d=q-.5;
        float seed=i.paramsTree.y;
        float phase=seed*6.283;
        float roll=smoothstep(.29,.73,q.y);
        float2 bend=float2(sin(q.y*14.7+phase)+.48*sin(q.x*8.2-phase),cos(q.x*13.2+phase));
        float2 margin=saturate((.48-abs(d))*8.);
        uv+=.25*margin*roll*(bend*float2(.009,.011)+d*(seed-.5)*.060);
    }
    return uv;
 }
 half alphaLimit(int plant){
    if(_LMSeason>2.5 && plant<5 && plant!=2)return .624;
    if(plant==8||plant==9)return .235;
    return plant>=6?.312:.36;
 }
 // Use the baked leaf transparency to erode grazing cards instead of
 // leaving a screen-door pattern against bright walls. Small shrub cards
 // do not contain a root attribute, so recover the plane from derivatives.
 half facingLimit(VOut i,int code){
    float edge=i.paramsTree.w;
    if(code>=6 && abs(UNITY_MATRIX_P._m33)<.5){
        float3 axis=cross(ddx(i.ws),ddy(i.ws));
        float3 view=_WorldSpaceCameraPos-i.ws;
        float f=abs(dot(axis,view))*rsqrt(max(1.e-16,dot(axis,axis)*dot(view,view)));
        edge=1.-smoothstep(.028,.24,f);
    }
    half threshold=alphaLimit(code)+edge*.794;
    half apex=code==2||code==5?.047:(_LMSeason>2.5?.536:.238);
    return lerp(threshold,apex,i.overhead.z*i.overhead.w);
 }
 #include "Understory177.cginc"
 #if defined(LM_LEAF_CELLS_1710) && defined(SHADER_API_D3D11)
 #ifndef SHADOW_ATTENUATION
 #define SHADOW_ATTENUATION(i) 1.
 #endif
 // Resolve the exact measured surface in camera and shadow/depth passes.
 // The sky visibility and four grazing lobes were integrated once per leaf.
 half4 cellLight1710(VOut i,Ray1710 ray,Hit1710 h,float3 ws,half shadow) {
    int id=max(h.key,0);
    float4 centre=row1710(id),u=row1710(id+1),v=row1710(id+2);
    float4 sheet=row1710(id+3),sides=row1710(id+4);
    float2 axis=i.lmSpan.xy;
    float3 dim=float3(i.lmBase.w,i.lmSpan.zw);
    float3 longAxis=normalize(u.xyz);
    float3 crossAxis=normalize(v.xyz);
    float2 motion=float2(u.w,v.w);
    float flutter=.68*dot(i.lmRock,motion);
    float2 q=h.uv;
    half seed=i.paramsTree.y;
    half tone=frac(centre.w);
    half height=saturate(centre.z);
    half age=frac(.23*floor(centre.w)+.49*tone);
    half red=step(6.5,i.tint.a*255.);
    half batch=frac(7.03*tone+age*.248);
    half side=clamp(q.y*14.,-1.,1.);
    half lateral=abs(q.y);
    // Only projected, resolvable veins get relief. Use physical leaf width
    // in the camera plane instead of fwidth() across unrelated leaf hits.
    half px=length(ws-_WorldSpaceCameraPos)/max(1.,_ScreenParams.y*abs(UNITY_MATRIX_P._m11));
    half footprint=px*length(v.xyz/dim);
    half fine=1.-smoothstep(.021,.137,footprint);
    half lane=(q.x-lateral*(.39+.17*age+.12*q.x)+.087*q.y)*(2.27+batch*1.52);
    half arc=frac(lane+.5)-.5;
    half spine=(1.-smoothstep(.014,.048+footprint*.35,lateral))*(1.-q.x*.57);
    half rib=(1.-smoothstep(.012,.108,abs(arc)))*(1.-lateral);
    half corrugation=fine*(1.-lateral)*arc*(.5-abs(arc));
    // Analytic plane derivative plus shallow convex tip and edge curl.
    float3 normal=sheet.xyz-u.xyz*flutter;
    float hinge=(.67+.34*tone)*length(motion);
    normal+=v.xyz*(side*hinge)+crossAxis*(q.y*(.115+.177*age)+.041*q.x+.39*corrugation*side)
           +longAxis*(q.x*(.104+.19*batch)+q.x*q.x*.11-.63*corrugation);
    float3 worldN=world1710(normal/dim,axis);
    worldN.y-=dot(worldN.xz,i.lmLoad.xy)/dim.z;
    float3 radial=world1710(centre.xyz-float3(.5,.5,.34),axis);
    half3 n=normalize(normalize(worldN)+.55*radial);
    half3 eye=-ray.v;
    half3 light=_WorldSpaceLightPos0.xyz;
    half lower=step(dot(n,eye),-.001);
    // Back and front have related pigment, with paler undersides. Do not
    // mirror the shape or vary the world-space normal as the camera walks by.
    half openSky=sheet.w;
    half outer=saturate(.25*height+.47*openSky+.34*age+.21*seed-.145);
    // The current growth flushes copper, then darkens. Mix the older
    // olive leaves into the crown instead of tinting the entire shrub red.
    half inherited=.078*seed+.23*age+.189*tone+.388*openSky+.24*height;
    half flush=smoothstep(.386,.689,inherited+.17*(batch-.5));
    half3 green=lerp(half3(.014,.046,.0085),half3(.164,.319,.041),outer*outer);
    green*=half3(.82+.41*seed,.88+.145*i.tint.g,1.17-.38*batch);
    half3 older=lerp(half3(.018,.058,.016),half3(.137,.061,.016),batch);
    half3 crimson=lerp(half3(.164,.014,.016),half3(.469,.069,.024),.58*outer+.42*tone);
    crimson*=half3(.904+.165*seed,.48+.942*batch,.73+.74*age);
    half3 pigment=lerp(green,lerp(older,crimson,flush),red);
    if(ws.x>18.67&&ws.x<20.38&&ws.z>-175.95&&ws.z< -170.45){
        half tip=saturate(.86*height+.21+.23*seed)*(_LMSeason<1.5?1.:.63);
        pigment=lerp(pigment,pigment*half3(1.92,1.461,.58)+half3(.0339,.0396,.0006),tip);
    }
    half margin=smoothstep(.835,.995,h.boundary);
    half waxiness=saturate(.55*age+.48*batch+.16*red-.23*lower);
    pigment*=.812+.258*tone+.245*openSky+.079*lower+.09*q.x-.059*lateral;
    pigment=foliage(pigment,seed,.116*(1.-red));
    half3 sap=lerp(half3(.29,.413,.079),half3(.54,.219,.064),red);
    pigment=lerp(pigment,sap,fine*(.283*spine+.082*rib+.071*margin));
    pigment*=lerp(.69,1.,smoothstep(.04,.52,height));
    half wet=saturate(_LMWet*(.67+.33*openSky));
    pigment*=1.-.119*wet;
    half rough=clamp(.545+.107*(1.-openSky)-.15*waxiness-.14*wet+fine*.054*rib,.25,.76);
    if(_LMSnow>.01) {
        half frost=smoothstep(.26,.83,height)*saturate(n.y*.88+.25)*_LMSnow;
        pigment=lerp(pigment,half3(.694,.756,.812),frost);
        rough=lerp(rough,.82,frost);
    }
    int qa=(int)(_LMTest17+.5);
    if(qa>=11&&qa<=13)return foliageCheck(qa,n,shadow);
    if(qa==3)return half4(pigment,1.);
    if(qa==4)return half4(rough.xxx,1.);
    if(qa==5)return half4(n*.5+.5,1.);
    if(qa==8)return half4((.33+.335*age).xxx,1.);
    if(qa==1)pigment=.38;
    float2 sun=direction1710(light,axis).xy;
    float4 f=max(0.,float4(sun,-sun))+.001;
    half visibility=lerp(dot(sides,f)/dot(f,float4(1.,1.,1.,1.)),openSky,saturate(light.y*light.y));
    half dp=dot(n,light);
    half trans=saturate(-dot(light,eye));trans*=trans;trans*=trans;
    half wrap=saturate(.36+.64*dp);
    half rim=trans*saturate(.73-.48*dp)*(.57+.46*openSky);
    half3 H=light+eye;H*=rsqrt(max(.0001,dot(H,H)));
    half fres=1.-saturate(abs(dot(eye,n)));
    fres*=fres;
    half wax=pow(saturate(dot(n,H)),lerp(136.,16.,rough))*(.025+.046*waxiness+.08*wet);
    half gleam=fres*fres*(.0028+.01*openSky)*(.55+.56*waxiness);
    half3 sky=groveSky(.46*height+.54*saturate(n.y*.72+.37));
    sky*=.526+.684*openSky;
    half3 beam=_LightColor0.rgb*(shadow*(.32+.68*visibility));
    half3 col=pigment*(sky+beam*(.139+.612*wrap+.354*rim));
    col+=beam*(wax*openSky*wrap)+sky*gleam;
    // Gentle forward scattering in backlit tips, including the underside.
    col+=beam*pigment*(rim*openSky*(.166+.58*flush));
    half coverage=_LMQuality>.5?saturate(.51+(1.-h.boundary)/max(.018,2.*footprint)):1.;
    return half4(aerial(col,ws),coverage);
 }
 half4 query1710(VOut i,bool shade,out float depth){
    half4 value=half4(0.,0.,0.,0.);
    depth=i.pos.z;
    Ray1710 ray=ray1710(i);
    if(i.lmLoad.z<1. && stipple(i.pos.xy)>=i.lmLoad.z){
        float2 uv;
        float3 p=cap1710(ray,uv);
        half slope=abs(dot(ray.v,normalize(float3(-.064,1.,-.103))));
        clip(slope-.053);
        float slot=floor(i.tint.b*255.+.5);
        float row=floor(slot*.125);
        float2 coord=(float2(slot-8.*row,row)+uv)*.125;
        float mip=clamp(log2(max(1.,distance(p,_WorldSpaceCameraPos)*520./max(1.,_ScreenParams.y*i.lmBase.w*.46))),0.,4.);
        half4 pigment=tex2Dlod(_LM177PlantColour,float4(coord,0.,mip));
        clip(pigment.a-.32);
        depth=surface1710(p,!shade);
        if(shade) {
            half3 top=pigment.rgb*(groveSky(.82)+_LightColor0.rgb*(.43*SHADOW_ATTENUATION(i)));
            value=half4(aerial(top,p),1.);
        }
    } else {
        int kind=(int)(i.lmLoad.w-.5);
        Hit1710 hit=scan1710(ray,kind,i.lmRock);
        clip((float)hit.key+.5);
        float3 ws=ray.eye+hit.t*ray.v;
        depth=surface1710(ws,!shade);
        if(shade)value=cellLight1710(i,ray,hit,ws,SHADOW_ATTENUATION(i));
    }
    return value;
 }
 #endif

 half4 treePanel(VOut i,int plant){
    half4 c=half4(0.,0.,0.,0.);
    UNITY_BRANCH if(hasBotanical(i,plant)) c=botanicalPanel(i,plant);
    else{
    c=tex2D(_MainTex,plantUV(i,plant));
    UNITY_BRANCH if(i.overhead.z>0.){
        half4 above=tex2D(_LMCrowns,i.overhead.xy);
        above.a*=saturate(i.overhead.w);
        c=lerp(c,above,i.overhead.z);
    }
    }
    return c;
 }
 void cardCoverage(VOut i){
    float reject=i.paramsTree.x;
    if(reject>0.)clip(stipple(i.pos.xy)-reject);
 }
 ENDCG
 Pass {
  Tags {"LightMode"="ForwardBase"}
  AlphaToMask On
  CGPROGRAM
  #pragma target 3.5
  #pragma multi_compile_local __ LM_LEAF_CELLS_1710
  #pragma target 4.5 LM_LEAF_CELLS_1710
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
  bool lmMottoTree177(float2 root){return all(abs(root-float2(12.362,-171.519))<.016);}
  // L35 A court
  bool lmCourtTree179(float2 root){return (all(abs(root-float2(36.137,-13.303))<.016) || all(abs(root-float2(22.135,-181.42))<.016));}
  half4 frag(VOut i
    #if defined(LM_LEAF_CELLS_1710) && defined(SHADER_API_D3D11)
    ,out float depth1710:SV_Depth
    #endif
  ):SV_Target{
    #if defined(LM_LEAF_CELLS_1710) && defined(SHADER_API_D3D11)
    depth1710=i.pos.z;
    UNITY_BRANCH if(i.lmLoad.w>.5)return query1710(i,true,depth1710);
    if(i.lmLoad.z>0.)clip(stipple(i.pos.xy)-i.lmLoad.z);
    #endif
    int plant=(int)(i.tint.a*255+.5);
    cardCoverage(i);
    half h=i.paramsTree.z;
    half seed=i.paramsTree.y;
    half3 n=i.crown*rsqrt(max(.002,dot(i.crown,i.crown)));
    half sun=saturate(dot(n,_WorldSpaceLightPos0.xyz)*.67+.44);
    half shadow=SHADOW_ATTENUATION(i);
    int qa=(int)(_LMTest17+.5);
    if(plant>=32){
       // Match the wash and upper bark of the atlas so that the actual stem
       // does not read as a dark vertical bar through the lower crown.
       half3 bark=plant==35?half3(.084,.074,.057):half3(.037,.031,.023);
       half wash=(plant==33||plant==35)?1.-smoothstep(.37,.85,i.ws.y):0.;
       if(plant==32&&bankWhiteTree(i.uv.zw))wash=1.-smoothstep(.60,.66,i.ws.y);
       if(plant==32&&lmMottoTree177(i.uv.zw))wash=1.-smoothstep(.696,.748,i.ws.y);
       if(plant==32&&lmCourtTree179(i.uv.zw))wash=1.-smoothstep(.996,1.048,i.ws.y);
       // LM179 west pigment. The model exposes bark below the fork in autumn.
       if(plant==35 && _LMSeason>1.5 && _LMSeason<2.5 && westRow(i.uv.zw)){
           wash=0.;
           bark=half3(.202,.175,.131);
       }
       half barkR=.78;
       float separation=length(i.ws-_WorldSpaceCameraPos);
       UNITY_BRANCH if(_LMQuality>.5&&separation<19.){
           // Directional furrows remain vertical even when the branch bends.
           float2 along=float2(abs(n.x)>abs(n.z)?i.ws.z:i.ws.x,i.ws.y);
           half4 flake=UNITY_SAMPLE_TEX2DARRAY(_LM177Layers,float3(along*float2(3.48,1.22),11.))-.5;
           half fade=1.-smoothstep(10.,19.,separation);
           if(plant==32&&lmMottoTree177(i.uv.zw))wash=1.-smoothstep(.696,.748,i.ws.y+.083*flake.r);
       if(plant==32&&lmCourtTree179(i.uv.zw))wash=1.-smoothstep(.996,1.048,i.ws.y+.083*flake.r);
           wash*=lerp(1.,saturate(.94+flake.a*1.16),fade);
           bark*=1.+fade*(1.36*flake.a-.16*flake.b);
           barkR+=.38*fade*flake.b;
           float3 stepN=abs(n.x)>abs(n.z)?float3(0.,flake.g*.67,flake.r):float3(flake.r,flake.g*.67,0.);
           n=normalize(n+stepN*(1.42-.81*wash)*fade);
           sun=saturate(dot(n,_WorldSpaceLightPos0.xyz)*.67+.44);
       }
       bark=lerp(bark,half3(.412,.432,.407),wash);
       bark*=(.94+.08*seed)*(1.-.21*_LMWet);
       if(qa>=11&&qa<=13)return foliageCheck(qa,n,shadow);
       if(qa==3)return half4(bark,1);
       if(qa==4)return half4(barkR.xxx,1);
       if(qa==5)return half4(n*.5+.5,1);
       if(qa==1)bark=.38;
       bark*=groveSky(.48)+_LightColor0.rgb*sun*(.11+.89*shadow);
       return half4(aerial(bark,i.ws),1);
    }
    half4 c=treePanel(i,plant);
    bool pine=plant==2||plant==5||plant==6||plant==7||plant==8;
    half edge=facingLimit(i,plant);
    // Subpixel twigs receive sample coverage in the main MSAA passes.
    // Keep the exact original threshold on 1x surfaces and mirrors.
    half fw=clamp(fwidth(c.a),.065,.56);
    half bladeWidth=min(fw,max(.002,1.94*min(edge,1.-edge)));
    half coverage=(_LMQuality>.5&&_GroveMirror<.5)?
        saturate(.5+(c.a-edge)/bladeWidth):step(edge,c.a);
    clip(coverage-.025);
    UNITY_BRANCH if(hasBotanical(i,plant)) {
        half4 result=botanicalLight(i,plant,c.rgb,shadow,qa);
        return half4(result.rgb,coverage);
    }
    if(qa>=11&&qa<=13)return foliageCheck(qa,n,shadow);
    half3 rgb=c.rgb*i.tint.rgb;
    half green=saturate((c.g-c.r*.72)*34+.18)*smoothstep(.04,.35,h);
    half3 illum;
    if(plant<6){
       // The atlas already contains baked light. Compress the highlights,
       // then recover a little sky colour inside its nearly black leaf mass.
       half top=smoothstep(.22,.97,h);
       half leafy=smoothstep(.19,.49,h);
       half3 skylift=lerp(half3(.018,.014,.010),half3(.029,.048,.019),leafy);
       if(pine)skylift*=half3(.73,.83,.81);
       rgb=rgb*(1.37+top*.14)/(1.+1.16*rgb)+.103*sqrt(max(0.,rgb))+skylift;
       float phase=seed*6.283;
       half patch=sin(i.ws.x*1.72+i.ws.z*1.17+phase)*sin(i.ws.y*2.85-i.ws.z*1.33+phase);
       rgb*=lerp(half3(.89,.96,.964),half3(.991,1.018,.871),top)*(.921+.158*seed+.115*patch*leafy);
       half crown=saturate(.69*leafy+.54*green);
       if(pine)rgb=foliage(rgb,seed,green*.09);
       else rgb=lerp(rgb,leafSeason(rgb,seed,saturate(c.g*2.9+top*.31)),crown);
       if(plant==3 && _LMSeason>1.5 && _LMSeason<2.5 && westRow(i.uv.zw)){
           // Preserve the relief already photographed into the atlas. Most
           // of the lower crown lies below .02 linear green. Recover that
           // contrast before tinting, with a soft shoulder in sunlit gaps.
           half energy=dot(c.rgb,half3(.23,.68,.09));
           half detail=sqrt((24.*energy)/(1.+21.*energy));
           half pattern=saturate(.084+.783*detail+.142*patch+.092*top);
           half under=.096+1.057*detail;
           half3 local=westLeaf(rgb,i.uv.zw,i.ws,seed,pattern,top);
           rgb=lerp(rgb,local*under,crown);
       }
       half back=saturate(dot(normalize(i.ws-_WorldSpaceCameraPos),_WorldSpaceLightPos0.xyz));
       back*=back;
       // Painted bark in the atlas includes a black silhouette at its outer
       // edge. Fill it from the same wash colour used by the solid stem.
       if(plant==1||plant==3){
           half endWash=plant==1?.117:.149;
           half wash=1.-smoothstep(endWash-.009,endWash+.006,h);
           if(plant==3 && _LMSeason>1.5 && _LMSeason<2.5 && westRow(i.uv.zw)){
               // The source RGBA has baked lime on its lower trunk. Keep
               // its texture value, and match the tapered stem beneath it.
               half foot=(1.-smoothstep(.133,.199,h))*(1.-i.overhead.z);
               half3 baseBark=half3(.202,.175,.131)*(.433+1.24*c.g);
               rgb=lerp(rgb,baseBark,foot);
           }else rgb=lerp(rgb,half3(.422,.438,.413),wash*.68);
       }
       if(plant==0&&(bankWhiteTree(i.uv.zw)||lmMottoTree177(i.uv.zw))){
           half wash=(1.-smoothstep(.60,.66,i.ws.y))*(1.-i.overhead.z);
           rgb=lerp(rgb,half3(.416,.425,.409),wash*.78);
       }
       if(plant==0&&lmCourtTree179(i.uv.zw)){
           half lime179=(1.-smoothstep(.996,1.048,i.ws.y))*(1.-i.overhead.z);
           rgb=lerp(rgb,half3(.416,.425,.409),lime179*.78);
       }
       // Reuse filtered atlas values as an openness estimate. Keep the
       // painted trunk opaque and put transmission on lit outer shoots.
       half openShoot=saturate(.27+.34*top+.15*patch+.35*(1.-c.a)+1.16*c.g);
       half shelter=lerp(1.,.81+.31*openShoot,crown);
       half direct=(.31+.416*sun)*(.66+.34*top);
       half through=back*back*leafy*(.069+.184*openShoot);
       half winter=_LMSeason>2.5?1.-.155*leafy:1.;
       illum=groveSky(top)*shelter+_LightColor0.rgb*winter*
          (direct*(.19+.81*shadow)*shelter+half3(1.12,1.05,.72)*through*shadow);
    }else{
       // Small shrubs, reeds and flowers share the second half of the atlas.
       // These meshes don't have a root packed in UV.zw.
       // Recover green detail in the dark undergrowth. The crossed shrubs
       // use a different part of the atlas and have no near instanced LOD.
       half sprout=smoothstep(.04,.38,h);
       half chroma=saturate((c.g-.63*c.r)*13.);
       half3 floorCol=lerp(half3(.029,.019,.011),half3(.029,.054,.016),chroma);
       rgb=rgb*1.18/(1.+.76*rgb)+floorCol*(.61+.42*sprout);
       if(plant==8||plant==9){
           // Stems stay warm. In summer only the desiccated upper blades
           // take on a muted olive tint, preserving the original flower heads.
           half stem=saturate((c.r-c.g)*4.+.22);
           half live=smoothstep(.12,.68,h)*(1.-.57*stem);
           half luma=dot(rgb,half3(.23,.68,.09));
           half3 shoot=luma*half3(.87,1.31,.55)+half3(.006,.021,.005);
           rgb=lerp(rgb,shoot,live*.81);
           green=max(green,live);
       }
       if(plant==6||plant==12||plant==13){
           half soft=lerp(.016,.031,sprout);
           rgb+=half3(.49,1.,.39)*soft;
       }
       half tint=green*((plant==6||plant==7)?.15:1.);
       if(_LMSeason>1.5 && _LMSeason<2.5)tint*=1.-.87*westBank(i.ws.xz);
       rgb=foliage(rgb,seed,tint);
       rgb*=half3(.99,1.033,.975)*(.91+.53*h)*(.943+.112*seed);
       illum=groveSky(h)+_LightColor0.rgb*(.35+.27*h)*(.215+.785*shadow);
    }
    rgb*=1.-.141*_LMWet;
    if(_LMSnow>.01){
       half crust=saturate((c.g*4.8+.28)*h*1.14)*.82;
       rgb=lerp(rgb,half3(.694,.756,.812),crust*_LMSnow);
    }
    if(qa==3)return half4(rgb,1);
    if(qa==4)return half4(.54,.54,.54,1);
    if(qa==5)return half4(n*.5+.5,1);
    if(qa==8){
        float2 b=floor(i.uv.xy*32.);
        return half4(lerp(.094,.69,frac((b.x+b.y)*.5)*2.).xxx,1);
    }
    if(qa==1)rgb=.38;
    return half4(aerial(rgb*illum,i.ws),coverage);
  }
  ENDCG
 }
 Pass{
  Tags {"LightMode"="ShadowCaster"}
  ZWrite On
  CGPROGRAM
  #pragma target 3.5
  #pragma multi_compile_local __ LM_LEAF_CELLS_1710
  #pragma target 4.5 LM_LEAF_CELLS_1710
  #pragma vertex vshadow
  #pragma fragment fshadow
  #pragma multi_compile_shadowcaster
  VOut vshadow(Vin v){
    VOut o=vert(v);
    // Suppress the old tree's sun silhouette wherever solid branches cast
    // their own. Perspective depth and the colour pass use the same mask.
    if(abs(UNITY_MATRIX_P._m33)>.5){
        int code=(int)(v.tint.a*255+.5);
        int family=code>=32?code-32:code;
        bool solid=family==1||family==3||family==4||(family==0&&_LMGardenReady>.5)
                   ||((family==2||family==5)&&_LMPinesReady>.5);
        o.paramsTree.x=solid?groveShadowWeight(v.uv.zw):0.;
        #if defined(SHADER_API_D3D11)
        #if defined(LM_LEAF_CELLS_1710) && defined(SHADER_API_D3D11)
    o.coverage179=min(o.coverage179,.9999-o.paramsTree.x);
    #else
    o.coverage179=.9999-o.paramsTree.x;
    #endif
        #endif
        o.paramsTree.w=0.;
        o.pos=UnityApplyLinearShadowBias(o.pos);
    }
    return o;
  }
  float4 fshadow(VOut i
    #if defined(LM_LEAF_CELLS_1710) && defined(SHADER_API_D3D11)
    ,out float depth1710:SV_Depth
    #endif
  ):SV_Target{
    #if defined(LM_LEAF_CELLS_1710) && defined(SHADER_API_D3D11)
    depth1710=i.pos.z;
    UNITY_BRANCH if(i.lmLoad.w>.5)return query1710(i,false,depth1710);
    if(i.lmLoad.z>0.)clip(stipple(i.pos.xy)-i.lmLoad.z);
    #endif
    int plant=(int)(i.tint.a*255+.5);
    cardCoverage(i);
    if(plant>=32)return 0;
    half threshold=facingLimit(i,plant);
    if(abs(UNITY_MATRIX_P._m33)>.5)threshold=max(threshold,plant<6?.47:.36);
    clip(treePanel(i,plant).a-threshold);return 0;
  }
  ENDCG
 }
}
}
