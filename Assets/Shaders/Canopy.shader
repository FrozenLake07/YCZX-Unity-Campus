Shader "Luming/Canopy" {
Properties {_MainTex ("Baked canopy",2D)="white"{}}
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
 sampler2D _LMCrowns;
 float _LMCrownsReady;
 struct Vin {float4 vertex:POSITION;float4 uv:TEXCOORD0;half4 tint:COLOR;};
 struct VOut {
    float4 pos:SV_POSITION;
    float4 uv:TEXCOORD0;
    float3 ws:TEXCOORD1;
    half4 tint:COLOR;
    SHADOW_COORDS(2)
    float4 paramsTree:TEXCOORD3;
    half3 crown:TEXCOORD4;
    float4 overhead:TEXCOORD5;
 };
 VOut vert(Vin v){
    VOut o;
    int code=(int)(v.tint.a*255+.5);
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
        float localPhase=code<6?root.x*.82+root.y*1.38:seed*6.283;
        float wave=crownWind(p)+.086*sin(_Time.y*1.74+localPhase);
        if(_LMTest17<1.5)p.x+=wave*((.042+_LMWet*.088)*h*h);
        if(code<6){
            // Reduce the dark stripe made by a crossed card almost edge-on.
            float above=max(0.,_WorldSpaceCameraPos.y-5.);
            float top=smoothstep(.28,.87,above*rsqrt(max(.001,above*above+dot(eye,eye))));
            edge=smoothstep(.806,.954,abs(dot(lateral,facing)))*(1.-top);
        }
    }
    o.pos=UnityWorldToClipPos(p);
    o.ws=p;o.uv=v.uv;o.tint=v.tint;
    o.paramsTree=float4(replaceable?groveWeight(root):0,seed,h,edge);
    if((code==8||code==9)&&_LMShrubReady>.5)
       o.paramsTree.x=1.-_GroveMirror;
    // The stem is a real octagonal mesh. The other triangles cut the crown
    // through its axis, so reconstruct a soft convex normal across each card.
    float2 face=trunk?lateral:lateral*abs(x)*2.33+facing*.39;
    o.crown=half3(face.x,trunk?.035:(h-.614)*2.56,face.y);
    o.crown=lerp(o.crown,dome,o.overhead.z);
    o.paramsTree.z=lerp(h,.75,o.overhead.z);
    TRANSFER_SHADOW(o);return o;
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
 half4 treePanel(VOut i,int plant){
    half4 c=tex2D(_MainTex,plantUV(i,plant));
    UNITY_BRANCH if(i.overhead.z>0.){
        half4 above=tex2D(_LMCrowns,i.overhead.xy);
        above.a*=saturate(i.overhead.w);
        c=lerp(c,above,i.overhead.z);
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
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
  half4 frag(VOut i):SV_Target {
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
       bark=lerp(bark,half3(.412,.432,.407),wash);
       bark*=.94+.08*seed;
       if(qa>=11&&qa<=13)return foliageCheck(qa,n,shadow);
       if(qa==3)return half4(bark,1);
       if(qa==4)return half4(.77,.77,.77,1);
       if(qa==5)return half4(n*.5+.5,1);
       if(qa==1)bark=.38;
       bark*=groveSky(.48)+_LightColor0.rgb*sun*(.11+.89*shadow);
       return half4(aerial(bark,i.ws),1);
    }
    half4 c=treePanel(i,plant);
    bool pine=plant==2||plant==5||plant==6||plant==7||plant==8;
    clip(c.a-facingLimit(i,plant));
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
           half pattern=saturate(c.g*2.26+.193*patch+.252*top);
           half under=saturate(.303+3.89*c.g+.116*top);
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
           rgb=lerp(rgb,half3(.422,.438,.413),wash*.68);
       }
       if(plant==0&&bankWhiteTree(i.uv.zw)){
           half wash=(1.-smoothstep(.60,.66,i.ws.y))*(1.-i.overhead.z);
           rgb=lerp(rgb,half3(.416,.425,.409),wash*.78);
       }
       half direct=(.31+.416*sun+.164*back*back*leafy)*(.66+.34*top);
       if(_LMSeason>2.5)direct*=1.-.155*leafy;
       illum=groveSky(top)+_LightColor0.rgb*direct*(.19+.81*shadow);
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
    return half4(aerial(rgb*illum,i.ws),1);
  }
  ENDCG
 }
 Pass{
  Tags {"LightMode"="ShadowCaster"}
  ZWrite On
  CGPROGRAM
  #pragma target 3.5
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
        o.paramsTree.w=0.;
        o.pos=UnityApplyLinearShadowBias(o.pos);
    }
    return o;
  }
  float4 fshadow(VOut i):SV_Target{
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
