Shader "Luming/Surfaces" {
Properties {
    _VeneerBase ("Desk veneer",2D)="white"{}
    _VeneerNormal ("Desk OpenGL normal",2D)="gray"{}
    _LMSatin ("Surface roughness (BC4)",2DArray)=""{}
    _LMStudy ("Classroom print",2D)="white"{}
    _MixBase ("MixBase",2D)="gray"{}
    _MixNormal ("MixNormal",2D)="gray"{}

    _SoilBase ("SoilBase",2D)="gray"{}
    _SoilNormal ("SoilNormal",2D)="gray"{}

    _LeafBedBase ("LeafBedBase",2D)="gray"{}
    _LeafBedNormal ("LeafBedNormal",2D)="gray"{}

    _GrainBase ("GrainBase",2D)="gray"{}
    _GrainNormal ("GrainNormal",2D)="gray"{}

    _TarNormal ("TarNormal",2D)="gray"{}

    _MortarNormal ("MortarNormal",2D)="gray"{}

    _PaveNormal ("PaveNormal",2D)="gray"{}

    _Cliff ("Cliff",2D)="gray"{}
    _CliffNormal ("CliffNormal",2D)="gray"{}

    _Plaster ("Plaster",2D)="gray"{}
    _PlasterNormal ("PlasterNormal",2D)="gray"{}

    _Chips ("Chips",2D)="gray"{}
    _LMGallery ("馆内图版", 2D)="white"{}
    _LM12Badge ("校徽", 2D)="white"{}
    _Grass ("草坪",2D)="white"{}
    _Plaza ("中轴广场",2D)="white"{}
    _Pin ("教学街",2D)="white"{}
    _LMWeave ("庭院双砖 · 颜色",2D)="gray"{}
    _LMWeaveNormal ("庭院双砖 · 法线",2D)="gray"{}
    _LMWeaveRough ("庭院双砖 · 粗糙度",2D)="gray"{}
    _LMKnot ("庭院嵌石 · 颜色",2D)="gray"{}
    _LMKnotNormal ("庭院嵌石 · 法线",2D)="gray"{}
    _LMKnotRough ("庭院嵌石 · 粗糙度",2D)="gray"{}
    _Amber ("杏棕分界",2D)="white"{}
    _Lakeside ("湖岸石砖",2D)="white"{}
    _Cement ("旧混凝土",2D)="white"{}
    _SouthField ("南园树下及草边遮蔽",2D)="white"{}
    _Plinth ("地面与墙脚",2D)="black"{}
    _Seats ("教室家具接触阴影",2D)="black"{}
    _Street ("Asphalt",2D)="white"{}
    _Stone ("Paving",2D)="white"{}
    _Wood ("Timber",2D)="white"{}
    _Wall ("Plaster",2D)="white"{}
    _Rock ("Boulder",2D)="white"{}
}
SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry"}
 Cull Off
 Pass {
  Tags {"LightMode"="ForwardBase"}
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
  #pragma multi_compile_instancing
  #include "Luming.cginc"
  #include "LotusSeason.cginc"
  sampler2D _Street, _Stone, _SouthField,_Wood,_Wall,_Rock;
  UNITY_DECLARE_TEX2D(_Grass);
  UNITY_DECLARE_TEX2D(_LM12Badge);
  UNITY_DECLARE_TEX2D_NOSAMPLER(_LMGallery);
  UNITY_DECLARE_TEX2D_NOSAMPLER(_Plaza);
  UNITY_DECLARE_TEX2D_NOSAMPLER(_Pin);
  UNITY_DECLARE_TEX2D_NOSAMPLER(_LMWeave);
  UNITY_DECLARE_TEX2D_NOSAMPLER(_LMWeaveNormal);
  UNITY_DECLARE_TEX2D_NOSAMPLER(_LMWeaveRough);
  UNITY_DECLARE_TEX2D_NOSAMPLER(_LMKnot);
  UNITY_DECLARE_TEX2D_NOSAMPLER(_LMKnotNormal);
  UNITY_DECLARE_TEX2D_NOSAMPLER(_LMKnotRough);
  UNITY_DECLARE_TEX2D_NOSAMPLER(_Amber);
  UNITY_DECLARE_TEX2D_NOSAMPLER(_Lakeside);
  UNITY_DECLARE_TEX2D_NOSAMPLER(_Cement);
  UNITY_DECLARE_TEX2D_NOSAMPLER(_Seats);
  UNITY_DECLARE_TEX2D(_Plinth);
  #include "Materials.cginc"
  #define LM_LAKE_WALL
  #include "Facade15.cginc"
  #include "LumingCloth.cginc"
  #include "Weathering.cginc"
  #include "Facings.cginc"
  #include "Indoor.cginc"
  #include "Classroom176.cginc"
  #include "Veneer176.cginc"
  #include "StudyWing176.cginc"
  #include "Frontage176.cginc"
  Texture2D _LMDesks;
  struct inputVertex { float4 vertex:POSITION; float3 botanical:NORMAL; float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
  struct passData {float4 pos:SV_POSITION; float3 ws:TEXCOORD0; float3 relative:TEXCOORD2; half2 finish:TEXCOORD3; float3 botanical:TEXCOORD4; half4 tint:COLOR0; SHADOW_COORDS(1)};
  passData vert(inputVertex v){
    UNITY_SETUP_INSTANCE_ID(v);
    cloth13(v.vertex,v.color.a);
    if(_LMSeason<2.5 && v.color.a<.001 && all(abs(v.color.rgb*255.-float3(27.,69.,58.))<.49)){
        // The two trunk wraps at the sports hall are only present in the winter reference.
        float3 wrap=mul(unity_ObjectToWorld,v.vertex).xyz;
        if(wrap.y<.81 && wrap.x>62.3 && wrap.x<66.8 && wrap.z< -124.85 && wrap.z> -129.4)v.vertex=float4(0,0,0,0);
    }
    if(abs(v.color.a*255.-36.)<.45){
        // Lower the sprigs into the underlying hedge at their distance limit.
        float3 root=unity_ObjectToWorld._m03_m13_m23;
        float reach=_LMQuality>1.5?23.:12.;
        v.vertex.z-=.152*smoothstep(reach-5.,reach,distance(root,_WorldSpaceCameraPos));
    }
    if(abs(v.color.a*255.-5.)<.45 && all(abs(v.color.rgb*255.-float3(80,67,55))<.45) && v.vertex.y>.74)v.vertex.y=.34;
    passData o;o.pos=UnityObjectToClipPos(v.vertex);
    o.ws=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.relative=o.ws-_WorldSpaceCameraPos;
    o.botanical=0.;
    if(!lmFloweringVisible(v.color.a,_LMSeason))o.pos=0.;
    bool cherry=abs(v.color.a*255.-197.5)<.9 || abs(v.color.a*255.-200.)<.5;
    if(cherry || abs(v.color.a*255.-243.5)<.91 || abs(v.color.a*255.-248.)<.5 || abs(v.color.a*255.-199.)<.5 || abs(v.color.a*255.-195.)<.5)o.botanical=mul(v.botanical,(float3x3)unity_WorldToObject);
    if(abs(v.color.a*255.-185.)<.5){
        if(!lmLotusVisible(v.color.b,_LMSeason))o.pos=0.;
        o.botanical=mul(v.botanical,(float3x3)unity_WorldToObject);
    }
    // 校徽的 UV 各占 12 位。先在顶点阶段还原，再作透视插值。
    if(abs(v.color.a*255.0-190.0)<.5){
        float3 q=floor(v.color.rgb*255.0+.5);
        float hi=floor(q.b*(1./16.));
        float2 tex=(q.rg*16.+float2(hi,q.b-hi*16.))*(1./4095.);
        o.tint=half4(tex,0.,v.color.a);
    }else if(lmIsPrint(v.color.a*255.) || abs(v.color.a*255.-191.)<.5 || cherry || abs(v.color.a*255.-187.)<.5 || abs(v.color.a*255.-183.)<.5 || abs(v.color.a*255.-185.)<.5){
        // Cherry, willow, maple and lotus surfaces encode UV in RG and a palette selector in B.
        o.tint=v.color;
        if(abs(v.color.a*255.-185.)<.5 && v.color.b*255.<15.5){
            float2 q=v.color.rg*2.-1.;
            float radial=length(q);
            o.tint.rg=.5+.5*q*(radial*sqrt(radial));
        }
    }else o.tint=half4(GammaToLinearSpace(v.color.rgb),v.color.a);
    o.finish=0.;
    if(abs(v.color.a*255.-8.)<.5)o.finish=lmFinish(v.color.rgb);
    else if(v.color.a*255.<.5)o.finish.y=lmSolidFinish(v.color.rgb);
    TRANSFER_SHADOW(o);return o;
  }
  // Broad analytic fill around the pavilion eaves and the residence portico.
  half pool(float3 p,float3 normal,float3 lamp,float inv){
      float3 d=lamp-p;
      half attenuation=saturate(1-dot(d,d)*inv);
      return attenuation*attenuation*(.32+.68*saturate(dot(normal,d)*rsqrt(.03+dot(d,d))));
  }
  // Narrow metal divider in polished terrazzo, integrated over the pixel footprint.
  half divider16(float2 metres,float pitch){
      float2 px=max(fwidth(metres),.0003);
      float2 off=abs(frac(metres/pitch+.5)-.5)*pitch;
      float2 lineCoverage=lmBand(off,float2(.00145,.00145),px);
      return max(lineCoverage.x,lineCoverage.y);
  }
  half aggregate16(float2 q,half coarse){
      float2 rot=mul(float2x2(.8,-.6,.6,.8),q)+float2(.271,.389);
      half pepper=LM_WRAP(_Chips,rot*.884).r-.508;
      half flakes=LM_WRAP(_Chips,q.yx*float2(-.407,.407)+.112).r-.508;
      return clamp(1.+(coarse-.508)*2.76+pepper*2.51+flakes*1.64,.28,1.96);
  }
  // A two-colour checker, one cell per authored module. Red and green
  // increase along local U and V. A one-metre grid is used for solid colours.
  half3 lmInspectUV(float2 uv,float3 p,half3 base,int k,int solid,float3 an){
      float2 q=uv;
      if(k==21){
          // One visible checker for each pair between the two amber edges.
          q=(frac(lmPavingUV(uv,k))*lmCourtPeriod-lmCourtBand*.5)*20./(lmCourtPeriod-lmCourtBand);
      }else if(k==0 && an.y>.92 && lmInlay(p,base)){
          q=lmInlayUV(uv);
      }else if(k==0 && solid>=24 && solid<=27){
          q=lmBankUV(uv,solid);
      }else if(k==0 && solid>0){
          q=solid<=2 && an.y<.4?uv/lmSolidPitch(solid):solid==9?uv/2.3:solid==10?uv*2.4:uv*.5;
      }else if(k>=20 && k<=28){
          q=lmPavingUV(uv,k)*(k==20?13.:k==22?12.:k==24?8.:1.);
      }else if(k==2||k==41)q=uv/3.;
      else if(k==3)q=uv/(lmBrickPaver(base)?3.1:2.3);
      else if(k==4||k==5||k==179)q=(k==4?uv:uv.yx)*float2(.53,1.77);
      else if(k==15)q=uv*2.4;
      else if(k==16)q=uv*.54945;
      else if(k==9 && p.y<.04 && an.y>.91 && lmColour(base,float3(165.,160.,151.)))q=uv/float2(2.81,3.34);
      else if(an.y<.4 && lmTileWall(k,base))q=uv/lmFacingPitch(k,base);
      else if(k==9||k==32)q=uv*.5;
      else if(k>=37 && k<=40)q=(uv-float2(0.,4.174))/(k==37?float2(.3,.15):k==38?float2(2.4,.6):float2(.54,1.105));
      else if(k==190||k==191||lmIsPrint(k))q=base.rg;
      float2 index=floor(q);
      half odd=step(.5,frac(.5*(index.x+index.y)));
      half3 checker=lerp(half3(.046,.067,.096),half3(.502,.585,.733),odd);
      checker.rg+=.214*frac(q);
      return checker;
  }
  float _LMTest17;
  #include "RockPine.cginc"
  #include "SnowCover.cginc"
  #include "Willow.cginc"
  #include "Maple.cginc"
  #include "Lotus.cginc"
  #include "CherryLights.cginc"
  #include "Skiff.cginc"
  #include "LakeLights.cginc"
  #include "CourtLights.cginc"
  #include "Fieldhouse.cginc"
  half4 frag(passData i):SV_Target {
    float3 p=i.ws;
    // Obtain the geometric normal before adding any detail. Camera-relative
    // derivatives keep coplanar panels stable on the far edges of the map.
    float3 n=normalize(cross(ddy(i.relative),ddx(i.relative)));
    half3 v=normalize(-i.relative);
    n=dot(n,v)<0?-n:n;
    bool moulded=abs(i.tint.a*255.-243.)<.49;
    bool seat=abs(i.tint.a*255.-244.)<.49;
    if((moulded||seat||abs(i.tint.a*255.-248.)<.49) && dot(i.botanical,i.botanical)>.1){
        float3 shell=normalize(i.botanical);
        n=dot(shell,n)<0.?-shell:shell;
    }
    float3 an=abs(n);
    bool topPlane=an.y>max(an.x,an.z)+.004;
    bool sidePlane=an.x>an.z+.006;
    float2 uv=topPlane?p.xz:(sidePlane?p.zy:p.xy);
    half3 b=i.tint.rgb;
    int k=(int)(i.tint.a*255+.5);
    // Only the decals on the eleven trees along the curved walk use this colour.
    // Keep the bark and the permanently whitewashed campus trees independent.
    if(k==194){ b=_LMSeason<.5?b:half3(.653,.648,.594); k=0; }
    if(seat||moulded)k=17;
    bool vineBlade=k==192;
    if(vineBlade || k==196)k=10;
    if(k==193)k=4;
    bool pergolaGranite=k==176;
    if(pergolaGranite) k=3;
    int solid=k==0?(int)(i.finish.y+.5):0;
    // A service-yard substrate triangle spans the laboratory path and its buried base.
    // Continue the world grid across the last exposed corner without changing the kerb.
    if(k==9 && n.y>.986 && abs(p.y+.45)<.00035 && p.x> -144.1 && p.x< -74.9 &&
       p.z> -143.1 && p.z< -36.99 && all(abs(b-GammaToLinearSpace(half3(165.,160.,151.)/255.))<.002)) k=20;
    float dist=length(_WorldSpaceCameraPos-p);
    half sh=SHADOW_ATTENUATION(i);
    half3 l=_WorldSpaceLightPos0.xyz;
    float diffuse=saturate(dot(n,l));
    UNITY_BRANCH if(k==187)return lmWillow(p,n,v,l,sh,b,dist);
    UNITY_BRANCH if(k==181)return lmLakeLamp(p,n,l,sh,b);
    UNITY_BRANCH if(k==182)return lmSkiff(p,n,v,l,sh,b,dist);
    UNITY_BRANCH if(k==199)return lmPrunusBark(p,n,i.botanical,v,l,sh,b,dist);
    if(k==195 && dot(i.botanical,i.botanical)>.06){
        n=normalize(i.botanical);
        n=dot(n,v)<0?-n:n;
        diffuse=saturate(dot(n,l));
    }
    UNITY_BRANCH if(k==197 || k==198 || k==200)return lmPrunus(p,n,i.botanical,v,l,sh,b,k!=197);
    UNITY_BRANCH if(k==185)return lmLotus(p,n,i.botanical,v,l,sh,b,dist);
    UNITY_BRANCH if(k==183)return lmMaple(p,n,v,l,sh,b,dist);
    if(_LMTest17==8. && k==178)return half4(lmPineCheck(p,n),1.);
    if(_LMTest17==11.)return lmGeometryTest(11.,n,diffuse,sh);
    if((k==6 || k==7 || k==36) && (_LMTest17==12. || _LMTest17==13.))
        return lmGeometryTest(_LMTest17,n,diffuse,sh);
    if((k==6 || k==7 || k==36) && _LMTest17>=3. && _LMTest17<=8.){
        // Early-return materials have no separable GGX roughness channel.
        if(_LMTest17==3.)return half4(b,1.);
        if(_LMTest17==5.)return half4(.5+.5*n,1.);
        if(_LMTest17==8.)return half4(lmInspectUV(uv,p,i.tint.rgb,k,solid,an),1.);
        return half4(0.,0.,0.,1.);
    }
    if(k==36){
       // Dense two-sided waxy leaves. Root darkening comes from the vertex gradient.
       float mottled=.55+.45*sin(dot(p,float3(7.2,2.1,3.7)));
       float proximity=1.-smoothstep(_LMQuality>1.5?17.:8.,_LMQuality>1.5?23.:12.,dist);

       half3 leaf=foliage(b,mottled,.84)*(.75+.34*mottled);
       leaf*=lerp(.57,1.,saturate((p.y+.32)*1.62));
       half3 lit=leaf*((.221+.074*n.y)*(1.-_LMNight*.84)+_LightColor0.rgb*sh*(.33+.61*abs(dot(n,l))));
       lit+=_LightColor0.rgb*sh*.054*pow(saturate(dot(n,normalize(l+v))),19.);
       lit=lerp(lit,half3(.45,.54,.62)*(.37+sh)*(1.-_LMNight*.87),_LMSnow*smoothstep(.36,.94,n.y));
       lit=lerp(leaf*(.14+.36*sh)*(1.-_LMNight*.82),lit,proximity);
       return half4(aerial(lit,p),1);
    }
    half2 slope=0;
    half rough=.66;
    half reflectivity=.029;
    half plinthMask=0.,deskMask=0.;
    half geom=diffuse;
    float spec=.035, gloss=22;
    half4 field=daylightGrid(p,n);
    float detail=(_LMQuality>.5?1.-smoothstep(24.,58.,dist):0.);
    half3 indirect=0, courtLight=0;
    UNITY_BRANCH if((k>=201 && k<=209)||(k>=216 && k<=225)){
      lmStudyMaterial(k,p,uv,n,v,l,b,rough,slope,reflectivity,indirect);
    }else if(k>=245 && k<=252){
      lmVeneer(k,p,n,v,b,rough,slope,reflectivity,indirect);
      spec=.102;gloss=63.;
    }else if((k>=210 && k<=215)||(k>=226 && k<=242)){
      lmFrontageMaterial(k,p,uv,n,v,l,b,rough,slope,reflectivity,indirect);
    }else if(k==191){
      b=UNITY_SAMPLE_TEX2D_SAMPLER(_LMGallery,_LM12Badge,i.tint.rg).rgb;
      spec=.018;gloss=19.;
    }else if(k==190){
      // Cyan ring and lettering are from the school header, laid on matte white stock.
      half4 mark=UNITY_SAMPLE_TEX2D(_LM12Badge,i.tint.rg);
      b=lerp(half3(1.,1.,1.),mark.rgb,mark.a)*.907;
      spec=.024;gloss=24.;
    }else if(k>=37 && k<=40){
      // Arena, in metres. Integrate the joints over a pixel so they stay put in motion.
      float2 q=uv-float2(0.,4.174);
      float2 pitch=k==37?float2(.30,.15):k==38?float2(2.4,.6):float2(.54,1.105);
      float2 bevel;
      float2 seam=lmJoint(q,pitch,k==37?float2(.0016,.0016):float2(.003,.003),bevel);
      half grain=LM_WRAP(_Chips,uv*.79).r-.508;
      if(k==37){
        half mortar=seam.x+seam.y-seam.x*seam.y;
        b*=1.+.048*grain-.348*mortar;
        slope=.129*bevel+.083*(LM_WRAP(_PlasterNormal,uv*.5).rg-.5);
        rough=lerp(.281+.083*grain,.748,mortar); spec=.083;gloss=76.;reflectivity=.043;
      }else if(k==38){
        b*=(.99+grain*.192)*(1.-max(seam.x*.36,seam.y)*.37);
        slope=(LM_WRAP(_PlasterNormal,uv*.68).rg-.5)*.163;
        rough=.796;spec=.014;
      }else if(k==39){
        b*=(1.+.29*(LM_WRAP(_Chips,q*float2(2.12,.165)).r-.5))*(1.-max(seam.x,seam.y*.52)*.55);
        spec=.063;gloss=53.;rough=.43;
      }else{
        b*=(1.+.15*grain)*(.985+.226*sin(q.x*20.7));
        rough=.94;spec=.007;
      }
    }else if(k==33){
      float2 weave=uv*2.6;
      slope=(LM_WRAP(_PlasterNormal,weave).rg-.5)*.295;
      b*=.947+.094*LM_WRAP(_Chips,weave).r;
      rough=.594;
      // Diffuse transmission of a thin textile when viewed from the shaded side.
      diffuse=.23+.68*abs(dot(n,l));geom=saturate(dot(n,l));
      indirect+=b*half3(.314,.248,.198)*(1.-_LMNight)*(.38+.62*saturate(-dot(n,l)));
      if(b.r>.52&&b.g<.25)b*=half3(1.13,.695,.79);
    }else if(k==34 || k==195){
      // Lilac racemes, cherry stamens and fallen petals. Preserve the white
      // throats and closed violet tips in direct light and in the lee of a beam.
      bool pedicel=b.b<.205 && b.b<b.r && b.r<.285;
      half back=saturate(dot(-v,l));
      half transmitted=pedicel?.055:(.17+.21*back*back);
      diffuse=.25+.63*abs(dot(n,l));
      indirect+=b*transmitted*(1.-_LMNight)*(.53+.47*saturate(-dot(n,l)));
      rough=pedicel?.74:.63;spec=.022;reflectivity=.017;
    }else if(k==35){
      float2 q=uv*.452;
      b=LM_WRAP(_SoilBase,q).rgb*half3(.91,.886,.824);
      b*=clamp(.64+1.6*LM_WRAP(_LeafBedBase,uv*.373).g,.67,1.41);
      slope=(LM_WRAP(_SoilNormal,q).rg-.5)*1.19;
      rough=.396+.584*LM_ROUGH(1,q).r;
    }else if(k==1||k==13){
      float2 bend=uv*.407;
      float sway=sin(dot(bend,float2(3.43,1.216)))*sin(dot(bend,float2(-.824,2.67)));
      half3 turf=UNITY_SAMPLE_TEX2D(_Grass,uv*(1./2.47)+float2(.033,.036)*sway).rgb;
      half3 mottled=UNITY_SAMPLE_TEX2D(_Grass,uv*float2(.058,-.067)+.201).rgb;
      float tint=clamp((mottled.g-.21)*2.46,-.29,.29);
      b=turf*half3(.95-tint*.55,1.04-tint*.3,1.008-tint*.22);
      float2 uLeaf=mul(float2x2(.797,-.604,.604,.797),uv)*.409+.021*sway;
      half3 moss=LM_WRAP(_LeafBedBase,uLeaf).rgb;
      half textureTone=clamp(.447+2.064*moss.g,.574,1.58);
      b*=textureTone*half3(.904,.792,.852)*(1.+.069*sway);
      float dry=clamp((mottled.r-.202)*1.66,-.186,.205);
      b*=half3(1+dry,1.-.42*dry,1.);
      slope=mul(float2x2(.797,.604,-.604,.797),LM_WRAP(_LeafBedNormal,uLeaf).rg-.5)*1.135;
      rough=.412+.537*LM_ROUGH(2,uLeaf).r;
      if(k==13){
        float3 field=tex2D(_SouthField,saturate((p.xz-float2(15,-269))/62.)).rgb;
        b*=lerp(half3(1,1,1),half3(1.253,.872,.699),field.b);
        half3 soil=lerp(half3(.047,.022,.006),half3(.202,.138,.073),saturate(turf.g*1.42));
        b=lerp(b,soil,field.g)*field.r;
      }
      half3 season=_LMSeason<.5?half3(.93,1.087,.968):_LMSeason<1.5?half3(1,1,1):_LMSeason<2.5?half3(1.375,.919,.753):half3(1.29,.95,.845);
      float vgrass=dot(b,half3(.253,.63,.117));
      b=lerp(b*season,half3(1.17,.957,.581)*vgrass,step(2.5,_LMSeason)*.758);
      // Only the cut edge of the turf shows the soil. Do not tint the walking surface.
      if(k==1 && abs(n.y)<.13 && p.y>-.319 && p.y<-.206 && p.x>13.8 && p.x<93 && abs(p.x-p.z-148.3)<8.2){
        half lip=smoothstep(-.256,-.219,p.y+.042*(turf.g-.24));
        b=lerp(half3(.083,.051,.029)*(.59+1.82*turf.g),b,lip);
      }
      bool hedge=all(abs(i.tint.rgb-GammaToLinearSpace(half3(65.,91.,40.)/255.))<.002);
      if(hedge){
         float bushes=valueNoise(uv*2.02)*.54+.46*valueNoise(uv*.49);
         b=foliage((.16+.16*bushes)*b*half3(.68,.85,.742),bushes,.84);
         b*=lerp(.43,1.,saturate((p.y+.34)*1.88));
      }else{
         half3 cut=LM_WRAP(_LeafBedBase,uv*.789).rgb;
         b=lerp(b,b*clamp(.69+cut.g*1.43,.65,1.36),.39);
         b*=half3(.485,.588,.558)*(.784+.372*valueNoise(p.xz*.267));
         slope*=.66;
      }
      spec=.014;gloss=12;
    }else if(k>=20&&k<=28){
      UNITY_BRANCH if(k==21){
          float2 pavingUV=lmPavingUV(uv,k);
          b=LM_WRAP(_LMWeave,pavingUV).rgb;
          rough=LM_WRAP(_LMWeaveRough,pavingUV).r;
          slope=lmCourtSlope(LM_WRAP(_LMWeaveNormal,pavingUV).rg);
      }else lmPaving(uv,k,_LMQuality,b,rough,slope);
      if(k==23 && n.y>.92)lmCourtCrossCuts(p,b,rough,slope);
      gloss=k==23?47:34;spec=.036;reflectivity=.038;
    }else if(k==14){
      half g=UNITY_SAMPLE_TEX2D(_Grass,uv/1.87).g;
      b*=clamp(.73+g*.99,.78,1.19);spec=.017;
    }else if(k==15){
      // The eastern courts share the track's latitude but use court paint.
      bool track=p.x>=144. && p.z< -101. && !lmColour(i.tint.rgb,float3(229.,224.,209.));
      lmSports(uv,p.x<131.1 && p.z< -102.,track,b,rough,slope);
      spec=.027;gloss=19.;reflectivity=.036;
    }else if(k==16){
      // Classroom terrazzo. Isolate the 3.3 mm finish from stairs, galleries and A1 hall.
      bool blockB=p.z>20.;
      bool mid=(p.x> -18.116 && p.x<15.116);
      float storey=(p.y-(blockB?1.9:0.)-.0033)/3.8;
      float floorID=floor(storey+.5);
      float depth=(p.z-(blockB?42.:0.))*((blockB||mid)?1.:-1.);
      bool bays=(p.x> -50.8&&p.x< -24.2)
             || (mid&&(blockB||floorID>.5))
             || (blockB?(p.x>19.487&&p.x<52.27):(p.x>21.2&&p.x<50.8));
      bool classroom=bays&&depth> -2.469&&depth<5.795&&n.y>.98
                     &&floorID>=0.&&floorID<5.&&abs(storey-floorID)<.0025;
      half binder=.171+.39*(LM_WRAP(_Plaster,uv*.5).g-.368);
      half chips=LM_WRAP(_Chips,uv*.54945).r;
      half patina=LM_ROUGH(5,uv*.489).r;
      slope=(LM_WRAP(_PlasterNormal,uv*.5).rg-.5)*.177;
      rough=.248+.211*patina+.11*(.5-chips);
      reflectivity=.041;
      half contact=1.;
      UNITY_BRANCH if(classroom){
        // A green / A grey / B, each split at the central partition, lower-left origin.
        float bank=blockB?4.:((floorID>.5&&floorID<2.5)?2.:0.);
        float east=step(-1.5,p.x);
        float2 aouv=float2(p.x+52.5-50.*east,depth+3.3+10.*(bank+east))*float2(1./56.,1./60.);
        half baked=UNITY_SAMPLE_TEX2D_SAMPLER(_Seats,_Plinth,aouv).r;
        // Furniture is culled by room bounds. Dissolve the shadow before the far limit.
        half reach=_LMQuality<.5?8.:(_LMQuality<1.5?18.:25.);
        contact=1.-baked*(1.-smoothstep(.68*reach,reach,dist));
        deskMask=1.-contact;
        if(_LMTest17==3.)contact=1.;
        // Reuse mip-filtered aggregate and cement. No view-dependent noise on grazing rays.
        half chips16=aggregate16(uv,chips);
        half cement=chips16+clamp((binder-.171)*.88,-.054,.065);
        half joint=divider16(float2(p.x,depth)+float2(.46,2.455),1.18);
        float toWall=min(5.795-depth,depth+2.469);
        half band=1.-smoothstep(.103,.112,toWall);
        // Preserve the dark, sparse stone inclusions and pale aggregate at grazing angles.
        half silica=LM_WRAP(_Chips,uv.yx*float2(.71,-.71)+.172).r-.508;
        half3 stoneTint=half3(.982,.964,.951)+silica*half3(.138,.057,-.056);
        cement=clamp(.96+(cement-1.)*.87,.31,1.835);
        b*=stoneTint*half3(1.226,1.263,1.314)*cement*contact*(1.-.242*joint);
        b*=lerp(half3(1.,1.,1.),half3(.476,.511,.518),band);
        rough=clamp(.204+.144*patina+.025*(chips16-.99)+.061*joint,.211,.439);
        slope*=.481;
        reflectivity=.048;
      }else if(n.y>.98 && p.y>3.800 && p.y<3.808 && p.x> -13.727 && p.x<36.24
              && p.z> -59.494 && p.z< -42.5){
        // Pale polished terrazzo on the 2F admin concourse. Rose edging is physical.
        half quartz=aggregate16(uv,chips);
        half mix16=clamp(1.+(quartz-1.)*1.03+(binder-.171)*.54,.29,1.712);
        half strip=divider16(p.xz+float2(13.59,42.928),1.38);
        b*=half3(.998,1.019,1.054)*mix16*(1.-.18*strip);
        rough=clamp(.186+.112*patina+.034*(quartz-.99)+.038*strip,.187,.37);
        slope*=.375;
        reflectivity=.057;
      }else{
        b*=.871+.244*binder+.804*(chips-.507);
      }
      if(an.y>.93&&_LMQuality>.5)indirect+=.011*b.g*half3(1,1.15,1.37);
      spec=.091*contact;gloss=62;
    }else if(k==17){
      lmResin(p,uv,n,v,b,rough,slope,spec,gloss,reflectivity,moulded,seat);
    }else if(k==18){
      b*=.848+.273*tex2D(_Wall,uv*.738).g;
      spec=.024;gloss=16;
    }else if(k==29){
      spec=.125;gloss=64;
      b=lerp(b,half3(.508,.57,.557),.27);
    }else if(k==30){
      float s=sin(p.y*27.1+_Time.y*3.8+sin(dot(p.xz,float2(25.3,13.74))));
      float c=cos(p.x*16.+p.z*7.2+_Time.y*2.91+s);
      b*=.76+.23*s+.09*c;
      indirect+=half3(.085,.119,.131)*(.45+.19*s+.12*c)*(1-_LMNight);
      spec=.431;gloss=123;

    }else if(k==2 || k==41){
       half3 paint=b;
       if(k==41)b=GammaToLinearSpace(half3(86.,89.,91.)/255.);
       lmAsphalt(uv,b,rough,slope);
       // The existing approach road has worn wheel paths and a dusty shoulder.
       if(p.x< -16. && p.x> -153.&&abs(p.z+155.)<5.994){
          float across=abs(p.z+155.);
          float track=abs(across-1.72);
          float polished=1-smoothstep(.061,.627,abs(track-.723));
          float sand=smoothstep(5.48,6.,across);
          b*=1.-.141*polished+.116*sand;
          rough=clamp(rough+.074*sand-.114*polished,.33,.91);
       }
       if(_LMQuality>.5){
          half dust=LM_WRAP(_SoilBase,uv*.073).r;
          half sparkle=LM_WRAP(_Chips,uv*.81).r-.508;
          float2 street=abs(p.xz-float2(-147.,-155.));
          if(p.x< -19. && p.x> -164. && street.y<16.){
              float edge=abs(street.y-6.);
              float through=smoothstep(3.5,5.5,street.x);
              float margin=through*exp2(-edge*4.3)*(.34+min(.80,5.1*dust));
              b=lerp(b,half3(.18,.149,.105)*(.74+sparkle),.35*margin);
              rough=lerp(rough,.9,margin*.52);
          }
       }
       reflectivity=.034;
       if(k==41){
           lmRoadPaint(uv,paint,b,rough,slope);
           reflectivity=.042;
       }
    }
    else if(k==178){
      lmPineBark(p,n,b,rough,slope);
      spec=.012;gloss=11.;reflectivity=.015;
    }
    else if(k==3){
      // tag 3 is shared by the old pavers and solid cut stone.
      if(lmBrickPaver(i.tint.rgb)){
          float2 stoneUV=uv/3.1;
          half3 quartz=tex2D(_Stone,stoneUV).rgb;
          half grain=LM_WRAP(_Chips,uv*1.04).r-.508;
          b*=clamp(.624+min(.95,quartz*1.64)+.419*grain,.429,1.234);
          rough=clamp(.322+.535*LM_ROUGH(6,stoneUV).r+.26*grain,.543,.91);
          slope=(LM_WRAP(_PaveNormal,stoneUV).rg-.5)*1.23;
      }else{
          // Wisteria travertine, granite stair treads, risers and landing
          // strips already have individually authored joints and divisions.
          bool westLanding=p.x> -66.1 && p.x< -63.5 && p.z>24.64 && p.z<28.8 && abs(p.y-2.85)<.02;
          // The curved west link and its stone coping continue beyond the
          // teaching block. Do not split a single slab at x = -65 m.
          bool westArc=p.x> -111. && p.x< -64. && p.z> -43. && p.z<29. && p.y>3.5 && p.y<6.8 &&
                       lmColour(i.tint.rgb,float3(182.,173.,166.));
          bool gallery=westLanding || westArc || (p.y>.1 && p.z> -43. && p.z<49. && abs(p.x)<65.);
          lmCutStone(uv,pergolaGranite?.594:(gallery?.485:.623),b,rough,slope);
          if(pergolaGranite){
              half grain=LM_WRAP(_Chips,uv*.684).r-.508;
              half flakes=LM_WRAP(_Chips,uv*1.26).r-.508;
              // P33 flame-textured granite. The clipped slabs already have
              // individual 4.5 mm joints. No second square grid over the curved path.
              half crystals=LM_WRAP(_Chips,float2(uv.x+uv.y,uv.y-uv.x)*.457).r-.508;
              half grainTint=clamp(1.+3.3*flakes+1.04*grain+1.52*crystals,.297,1.79);
              b*=grainTint*half3(.976,.994,1.044);
              rough=clamp(rough+.22*flakes+.16*crystals,.487,.844);
              slope+=half2(crystals,flakes)*.24;
          }
          b*=half3(.733,.714,.689);
      }
      gloss=38.;spec=.052;reflectivity=.039;
    }
    else if(k==180){
      spec=.063;gloss=62.;rough=.316;
    }else if(k==4||k==5||k==179){
      float2 q=(k==4?uv:uv.yx)*float2(.53,1.77);
      half c=tex2D(_Wood,q).g;
      b*=.61+min(.92,4.13*c);gloss=38;spec=.065;
      rough=clamp(.419-c*.33,.29,.48);
      float ridge=tex2D(_Wood,q+float2(0,.00142)).g-c;
      slope=(k==5?float2(ridge,0):float2(0,ridge))*.756;
      float2 oak=q*float2(.96,.321);
      half grain=LM_WRAP(_GrainBase,oak).g;
      float wear=(p.z<44 && p.z>6 && p.x>56)?.62:.23;
      b*=lerp(1.,clamp(.53+6.59*grain,.51,1.71),wear);
      float2 scuff=LM_WRAP(_GrainNormal,oak).rg-.5;
      slope+=(k==5?scuff.yx:scuff)*wear*.869;
      rough=lerp(rough,LM_ROUGH(3,oak).r,wear);
      if(k==179){
          slope=slope.yx*.40;
          rough=clamp(.24+rough*.24,.26,.39);
      }
    }else if(k==32){
      // Mineral grains, varying at two scales. Fade the rough relief by pixel footprint.
      half fine=LM_WRAP(_Chips,uv*.866).r*.193;
      slope=(LM_WRAP(_PlasterNormal,uv*.54).rg-.5)*1.31;
      rough=.42+LM_ROUGH(8,uv*.54).r*.472;
      b*=.826+.295*LM_WRAP(_Plaster,uv*.54).r;
      half binder=LM_WRAP(_Plaster,uv*.50).g*.466;
      half patch=.18+.19*(valueNoise(uv*float2(.73,.31)+.36)-.5);
      b*=clamp(.862+.73*fine+.118*binder+.076*patch,.88,1.16);
      half coarseVisible=1-smoothstep(.002,.017,max(length(ddx(uv)),length(ddy(uv))));
      diffuse*=1+coarseVisible*clamp((fine-.099)*1.8,-.145,.132);
      spec=.021;gloss=12;
    }else if(k==31){
      spec=.22;gloss=86;
    }else if(k==6){
      return half4(aerial(lmClosedWindow(p,n,v,b,dist,field.x,sh,l,_LightColor0.rgb),p),1);
    }else if(k==7) return half4(aerial(b*(2.41+_LMLit*.89)*(1.-.964*lmLateCourt(p)),p),1);
    else if(k==8){
       rough=i.finish.y;
       spec=lerp(.104,.44,i.finish.x);
       gloss=lerp(126.,29.,rough);
       reflectivity=.041;
    }
    else if(k==9 && n.y>.91 && p.y<.04 && all(abs(b-GammaToLinearSpace(half3(.64706,.62745,.59216)))<.003)){
      concreteDetail(uv,b,slope,rough);
    }
    else if(k==9||k==19){
      float2 plaster=uv*.5;
      half3 finish=LM_WRAP(_Plaster,plaster).rgb;
      half softFinish=smoothstep(.1,.45,field.x);
      b*=lerp(.917+min(.141,finish*.153),.731+min(.439,finish*.443),softFinish);
      if(n.y>.921 && p.y<.14)b*=.881+.213*LM_WRAP(_Chips,uv*.79).r;
      rough=.375+.478*LM_ROUGH(8,plaster).r;
      slope=(LM_WRAP(_PlasterNormal,plaster).rg-.5)*.775;
      if(an.y<.4 && lmTileWall(k,i.tint.rgb)){
          float2 bevel;
          float2 lines=lmJoint(uv,lmFacingPitch(k,i.tint.rgb),float2(.00185,.0016),bevel);
          half grout=lines.x+lines.y-lines.x*lines.y;
          b*=1.-.303*grout;
          slope*=.192+.46*grout;
          slope+=bevel*.173;
          rough=lerp(.428+.19*(finish.g-.368),.729,grout);
          reflectivity=lerp(.043,.03,grout);
      }}
    else if(k==10||k==12){
      diffuse=.299+.594*abs(dot(n,l));spec=.026;
      if((n.y>.94&&p.y<.52) || (k==10 && abs(n.y)<.14 && p.x< -17 && p.y<.02 && abs(abs(p.z+155.)-10.)<1.26)){
         float2 bed=uv*.578;
         float textureTone=clamp(.46+2.16*LM_WRAP(_LeafBedBase,bed).g,.48,1.85);
         b*=textureTone*half3(.785,.807,.701);
         slope=(LM_WRAP(_LeafBedNormal,bed).rg-.5)*1.342;
      }
      rough=.694;
      // The P33 vine has overlapping, thin leaflets around the timber
      // pergola. Preserve transmitted skylight on their lower faces.
      if(k==10 && p.x>84. && p.x<92. && p.z> -5.4 && p.z<2.6 && p.y<3.38 && b.g>b.r*1.19){
          half blade=smoothstep(.59,1.32,p.y);
          half through=pow(saturate(dot(-v,l)),2.4);
          b*=lerp(half3(1.28,1.36,1.08),half3(1.54,1.72,.89),blade);
          diffuse=lerp(diffuse,.56+.49*abs(dot(n,l))+through*.24,blade);
          spec=.043;
          rough=.616;
      }
      if(vineBlade){
        // The spring flush is pale alongside the first flowers, turning ochre in autumn.
        half value=dot(b,half3(.28,.58,.14));
        b=lerp(b,value*(_LMSeason<.5?half3(.98,1.26,.39):half3(1.62,.94,.275)),_LMSeason<.5?.41:_LMSeason>1.5?.74:0.);
        diffuse=.48+.50*abs(dot(n,l)); rough=.61;
      }else b=foliage(b,.5,k==12?.09:saturate((b.g-b.r*.65)*28));
      if(k==10 && b.r>b.g*1.35 && b.r>.052){
        half value=dot(b,half3(.48,.39,.13));
        half3 seasonal=_LMSeason<.5?half3(1.38,1.13,.411):_LMSeason<1.5?half3(.521,1.108,.32):_LMSeason<2.5?half3(2.29,.32,.081):half3(.83,.592,.417);
        b=lerp(b,value*seasonal,_LMSeason>1.5&&_LMSeason<2.5?.37:.745);
        }
        if(_LMSeason>2.5 && k==10 && p.x>54 && p.x<60 && p.z< -129 && p.z> -137 && p.y>1 && p.y<8){
            half twig=dot(b,half3(.33,.54,.13));
            b=lerp(b,half3(1.85,.63,.32)*twig,.91);
      }
    }
    else if(k==11){
      float2 stoneUV=uv*.314;
      half3 chips=LM_WRAP(_Cliff,stoneUV).rgb;
      b*=.268+min(1.58,chips*3.74);
      b*=lerp(half3(.73,.882,.618),half3(1,1,1),smoothstep(-.32,.31,p.y));
      slope=(LM_WRAP(_CliffNormal,stoneUV).rg-.5)*1.71;
      rough=clamp(LM_ROUGH(7,stoneUV).r,.45,.96);
    }
    if(solid>0)lmSolid(uv,solid,an.y<.4,b,rough,slope,reflectivity);
    if((k==10 || k==0) && b.g>b.r*1.062 && b.g>b.b*1.79 && p.z< -220.){
       b=lerp(b,half3(.119,.248,.034),.331);
       diffuse=.47+.47*abs(dot(n,l));geom=diffuse;
       indirect+=half3(.017,.031,.004)*(.42+.58*(1.-geom))*(1.-_LMNight);
    }
    #include "Hedge176.cginc"
    #include "GateHedge176.cginc"
    // Bonded masonry and water staining around the four recessed basins.
    float2 poolDelta=abs(p.xz-float2(0,-108.765));
    float radius=max(poolDelta.x,poolDelta.y);
    if(radius<11.145 && p.y<.69 && p.y> -1.705 && k!=1 && k!=10 && k!=12){
        float elevation=p.y+1.424;
        half grain=LM_WRAP(_MixBase,uv*.557).r;
        half variation=LM_ROUGH(5,uv*float2(.37,.91)).r;
        if(an.y<.20){
            float2 tile=uv*float2(.843,3.)+float2(.18,1.272);
            if(length(poolDelta)<3.62)tile.x=atan2(p.z+108.765,p.x)*3.183099;
            tile.x+=.5*frac(.5*floor(tile.y))*2.;
            float2 edge=abs(frac(tile+.5)-.5);
            float2 width=max(.0001,fwidth(tile));
            float2 grout=1.-smoothstep(.0007,.004+width,edge);
            float gap=max(grout.x,grout.y)*(1.-smoothstep(.035,.19,max(width.x,width.y)));
            half stain=1.-smoothstep(.018,.224,elevation-.15*grain-.023*variation);
            half3 stone=half3(.26,.27,.253)*clamp(.734+1.95*grain,.74,1.37);
            stone*=.875+.22*speckle(floor(tile))-.48*gap;
            b=lerp(b,stone,.69);
            b*=lerp(half3(1,1,1),half3(.33,.42,.316),stain);
            rough=lerp(.61+.20*variation,.26,stain);
            slope+=(LM_WRAP(_MixNormal,uv*.764).rg-.5)*.548;
            b*=.84+.16*smoothstep(.02,.69,elevation);
        }else if(abs(elevation-1.)<.005){
            half patina=LM_ROUGH(0,p.xz*.48).r;
            b*=clamp(.78+.171*patina+.94*grain,.82,1.172);
            slope+=(LM_WRAP(_MixNormal,p.xz*.516).rg-.5)*.37;
            rough=lerp(rough,.29+.263*patina,.58);
        }
    }
    if(_LMQuality>1.5 && _LMWet>.812 && n.y>.994 && dist<14. && p.y<1. && k!=1 && k!=13 && k!=10 && k!=12){
       float roofHeight=tex2Dlod(_LMRoof,float4(mapUV(p),0,0)).r*63.75-8;
       if(roofHeight-p.y<.32){
          float2 ring=pavementWater(p.xz,dist);
          slope+=ring;
          indirect+=half3(.143,.188,.232)*smoothstep(.023,.168,length(ring))*(1.-_LMNight*.82);
       }
    }
    // Match the red teaching galleries and paler links separately from the white classroom floors.
    bool inBlock16=abs(p.x)<65. && p.z> -42.6 && p.z<50. && p.y>-.16;
    bool westFlight=p.x> -66.2 && p.x< -63.45 && p.z>21.1 && p.z<26.4 && p.y>2.60 && p.y<5.76;
    bool redHall=(inBlock16||westFlight) && n.y>.974 && k==9 && all(abs(i.tint.rgb-GammaToLinearSpace(half3(183.,122.,113.)/255.))<.003);
    bool stairs16=(inBlock16||westFlight) && (n.y>.974 || an.y<.065) && k==0 && all(abs(i.tint.rgb-GammaToLinearSpace(half3(166.,94.,86.)/255.))<.003);
    if(redHall||stairs16){
       half flake=aggregate16(uv,LM_WRAP(_Chips,uv*.54945).r);
       half pat=LM_ROUGH(5,uv*.5).r;
       float rowDist=min(abs(p.z),abs(p.z-42.));
       bool link16=rowDist>5.75;
       // Existing floorjoint / aluminium strips provide the actual grid here.
       half3 pigment=stairs16?half3(.395,.146,.121):(link16?half3(.448,.335,.313):half3(.49,.217,.195));
       float toEdge=min(abs(rowDist-2.557),abs(rowDist-5.478));
       half margin=link16||stairs16?0.:1.-smoothstep(.072,.087,toEdge);
       b=lerp(pigment,half3(.128,.163,.157),margin)*lerp(1.,flake,link16?.884:.626);
       rough=clamp(.215+pat*.189+.04*(flake-1.),.24,.46);
       slope=(LM_WRAP(_PlasterNormal,uv*.5).rg-.5)*.105;
       reflectivity=.046;
    }
    // Individually laid slabs and the arena nosing, skirting and stone wall
    // share the original colour tag with unrelated objects elsewhere.
    bool cutWalk=k==0 && n.y>.92 && p.y<.79 && lmColour(i.tint.rgb,float3(187.,181.,165.));
    bool hallStone=k==0 && p.x>73. && p.x<142. && p.z< -122. && p.z> -245. && p.y<5. &&
        (lmColour(i.tint.rgb,float3(188.,169.,150.)) || lmColour(i.tint.rgb,float3(115.,109.,104.)) ||
         lmColour(i.tint.rgb,float3(185.,168.,155.)));
    if(cutWalk||hallStone){
        lmCutStone(uv,cutWalk?.69:.602,b,rough,slope);
        reflectivity=.039;
    }
    // ce0131 display plinth. Preserve the curved nose geometry and use
    // the same warm mineral finish on the horizontal and vertical faces.
    if(k==0 && p.x> -12.6 && p.x<4.1 && p.z>32.72 && p.z<35.82 &&
        p.y<.46 && all(abs(i.tint.rgb-GammaToLinearSpace(half3(150.,159.,162.)/255.))<.002)){
        half chip=LM_WRAP(_Chips,uv*.714).r-.508;
        half stone=LM_WRAP(_Plaster,uv*.5).g-.368;
        b=GammaToLinearSpace(half3(161.,154.,144.)/255.)*(1.+.51*chip+.56*stone);
        slope=(LM_WRAP(_PlasterNormal,uv*.5).rg-.5)*.386;
        rough=clamp(.579+.27*chip+.26*stone,.485,.725);
        reflectivity=.04;
    }
    if(k==0 && n.y>.92 && lmInlay(p,i.tint.rgb)){
        float2 patchUV=lmInlayUV(uv);
        b=LM_WRAP(_LMKnot,patchUV).rgb;
        rough=LM_WRAP(_LMKnotRough,patchUV).r;
        slope=lmCourtSlope(LM_WRAP(_LMKnotNormal,patchUV).rg);
        reflectivity=.039;
    }
    half3 edgeInfo=edgeAtlas(p,n,dist);
    if(_LMTest17==3.)edgeInfo=0.;
    half classroomOcclusion=0., classroomMask=0.;
    half3 classroomReturn=0.;
    bool insideRoom=abs(p.x)<53.95 && (abs(p.z)<5.69 || abs(p.z-42)<5.69);
    bool sand16=an.y<.43 && i.tint.r>.47 && i.tint.g>.386 && i.tint.b>.245 && i.tint.b<i.tint.r*1.09
                && (k==9||k==19||k==32||k==0) && p.y>-.49 && p.y<44. && p.z<99. && p.z> -250.;
    bool exposed16=!insideRoom||min(abs(p.z),abs(p.z-42.))>5.405;
    half wall16=sand16?(exposed16?1.:.18):0.;
    if(_LMQuality>.5){
        if(!insideRoom && (k==9 || k==19 || k==32) && an.y<.38)
            ceramic(uv,k,p,edgeInfo,i.tint.rgb,dist,b,rough,slope);
        if(n.y>.87 && p.y<.78 && (k==2||k==3||(k>=20&&k<=28)))
            walkingSurface(p.xz,k,dist,edgeInfo,b,rough);
        if(k==0 && all(abs(i.tint.rgb-GammaToLinearSpace(half3(115.,163.,207.)/255.))<.002)){
            half dye=speckle(floor(float2(p.x/2.43,p.y/3.8)));
            b=lerp(b,half3(.182,.222,.235),.57)*(.55+.25*dye);
            b*=.921+.156*LM_WRAP(_Plaster,uv*1.29).r;
        }
        if(k==8){
            half oxid=LM_ROUGH(5,uv*float2(.16,.29)).r;
            b*=.823+oxid*.204;
            half grit=LM_WRAP(_Chips,uv*1.31).r-.508;
            rough=clamp(rough+(oxid-.768)*.243+edgeInfo.z*.114+grit*.119,.117,.673);
            slope=(LM_WRAP(_PlasterNormal,uv*1.163).rg-.5)*(.053+.311*rough);
        }
        if(k==0 && solid==0 && !cutWalk && !hallStone && b.r>.22 && abs(b.g-b.r)<.113 && abs(b.b-b.g)<.159){
            float2 plaster=uv*.392;
            b*=.834+.207*LM_WRAP(_Plaster,plaster).r;
            slope+=(LM_WRAP(_PlasterNormal,plaster).rg-.5)*.47;
        }
    }
    b*=lerp(half3(1.,1.,1.),half3(1.346,1.292,1.194),wall16);
    // Reuse exactly the same projection as the texture, including diagonals.
    float2 bump=slope*detail;
    float3 offset=topPlane?float3(bump.x,0,bump.y):(sidePlane?float3(0,bump.y,bump.x):float3(bump,0));
    float3 micro=normalize(n+offset-n*dot(offset,n));
    if(_LMTest17==9.)micro=n;
    if(_LMTest17==12. || _LMTest17==13.)return lmGeometryTest(_LMTest17,micro,diffuse,sh);
    if(detail>0)diffuse=max(0,diffuse+(saturate(dot(micro,l))-geom)*smoothstep(.0,.13,geom));
    half3 skylight=lerp(half3(.352,.431,.541),half3(.253,.309,.427),_Dusk);
    skylight=lerp(skylight,half3(.448,.292,.328),_After.x*.71);
    half3 ambient=lerp(half3(.176,.157,.132),skylight,saturate(.59+n.y*.51));
    half3 shine=spec*pow(saturate(dot(n,normalize(l+v))),gloss)*diffuse;
    half up=saturate(n.y);
    // Horizontal sections at two elevations retain open doorways and pilotis.
    // Short weathering follows the foot of each wall, including shaded returns.
    UNITY_BRANCH if (p.y<.49 && p.y>-.64 && p.x> -171 && p.x<282 && p.z> -305 && p.z<147
                     && k!=10 && k!=12 && k!=6 && k!=8 && k!=31 && k!=30){
        float2 foot=(p.xz+float2(172.,306.))*(9./4096.);
        half edge=UNITY_SAMPLE_TEX2D(_Plinth,foot).r;
        half heightBlend=1.-smoothstep(-.12,.49,p.y);
        half damp=edge*heightBlend*lerp(.44,1.,up);
        plinthMask=damp;
        if(_LMTest17==3.)damp=0.;
        half dirt=saturate(.63+tex2D(_Wall,uv*1.33).r*1.36);
        // A narrow weathered edge on stone, increasing with near-ground moisture.
        float seal=damp*damp*(.56+.39*dirt);
        if(_LMQuality>.5 && damp>.016 && k!=1 && k!=13){
            half old=LM_WRAP(_SoilBase,uv*.709).r;
            seal*=clamp(.48+4.1*old,.49,1.48);
            b*=1.-half3(.105,.147,.196)*seal;
            ambient*=1.-.084*seal;
        }
        b*=1.-half3(.14,.175,.19)*damp*dirt;
        ambient*=1.-.34*damp;
        shine*=1.-.71*damp;
    }
    ambient*=indirectTint(field,up);
    half3 directShare=1.;
    if(k==0 || k==3 || k==9 || k==19 || k==20 || k==21 || k==23 || k==32)
        lmCourtDaylight(p,up,l,b,field,directShare,indirect);
    half daylightRatio=(1.-_LMNight)*(1.-_LMCloud*.79);
    ambient*=lerp(1.,lerp(lerp(.56,1.09,wall16),.79,up),daylightRatio);
    ambient+=wall16*half3(.056,.052,.043)*(1.-_LMNight)*(.61+.39*daylightRatio);
    if(redHall||stairs16)ambient+=half3(.073,.079,.089)*(1.-_LMNight);
    ambient*=1.-saturate(edgeInfo.x*.651+edgeInfo.y*.267)*lerp(.874,.48,wall16);
    half lampEnergy=field.a*(1.-.84*lmPortico(p));
    indirect+=b*half3(1.,.875,.677)*min(.41,lampEnergy*.54);
    float localHeight=min(3.8,abs(p.y+.37));
    ambient*=.82+.18*saturate(localHeight*1.91+up*.87);
    // Soft daylight and fluorescent bounce under the eaves. Use room axes and
    // actual floor heights instead of adding a realtime light to each seat.
    if(abs(p.x)<57.26&&p.z> -6.04&&p.z<48.03){
      float row=(p.z>35.95)?42.:0.;
      float side=(row>0.||(p.x> -18.116&&p.x<15.116))?1.:-1.;
      float across=(p.z-row)*side;
      float level=p.y-(row>0.?1.9:0.);
      float height=frac((level+.023)/3.8)*3.8;
      half cabin=smoothstep(-2.84,-2.11,across)*(1-smoothstep(5.52,6.12,across));
      half foyer=(row<.01&&abs(p.x+1.48)<16.85&&level<3.76)?0:1;
      cabin*=foyer*step(.005,level+.06)*(1-step(18.949,level));
      classroomMask=cabin;
      if(_LMQuality>.5 && _LMEdgesReady>.5 && cabin>.02 && height>.14 && height<1.53 && up>.59 && dist<21.){
          float layer=floor((level+.023)/3.8)+5.*step(20.,p.z);
          float2 coord=float2((p.x+54.)/108.,(p.z-row+6.+layer*12.)/120.);
          half2 hit=_LMDesks.SampleLevel(lm_linear_clamp_sampler,coord,0).rg;
          half match=1.-smoothstep(.017,.127,abs(hit.x*1.47-height+.023));
          classroomOcclusion=hit.g*match*cabin*(1.-smoothstep(12.,21.,dist));
      }
      half windowLight=smoothstep(-1.94,5.7,across);
      half daylight=.39+1.55*windowLight+.093*(1-smoothstep(-2.51,1.3,across));
      half atWall=smoothstep(.01,.76,min(height,3.8-height));
      half bounce=(.211+.077*n.y)*(.69+.31*max(atWall,abs(n.y)))*(.79+.344*field.y);
      ambient*=lerp(1,half3(.88,.827,.74),cabin);
      indirect+=b*half3(1.02,1.,.9)*bounce*cabin*lerp(daylight,.933,_LMLit);
      if(cabin>.1){
          indirect+=cabin*lmStudyLight(p,n,v,micro,b,k,side,across,row,height,_LMCloud);
          // Diffuse skylight falls off towards the gallery. Desks reflect the high windows.
          float3 wr=reflect(-v,micro);
          float zSide=side*wr.z;
          float travel=(5.795-across)/max(.1,zSide);
          float ht=height+travel*wr.y;
          float soft=.4+.075*travel;
          float win=smoothstep(.09,.38,zSide)*smoothstep(.89-soft,.89+soft,ht)*(1.-smoothstep(3.1-soft,3.1+soft,ht));
          float sunSide=saturate(side*l.z);
          half offWhite=1.-.46*_LMCloud;
          half3 scatter=half3(.222,.249,.284)*offWhite*(.37+.63*sunSide);
          indirect+=cabin*(1.-_LMNight)*scatter*windowLight*(b*(.74+.43*n.z*side)+win*(k==17?.0:k==16?.727:.091));
          if(k==16 && up>.98){
             float2 lightHit=p.xz+wr.xz*((3.17-height)/max(.08,wr.y));
             float2 span=abs(frac((lightHit-float2(.23,row))*float2(.311,.371)+float2(0,.27))-.5);
             half panel=(1.-smoothstep(.005,.18,span.y))*(1.-smoothstep(.17,.408,span.x));
             half lamp=(.003+.036*panel)*smoothstep(.22,.72,wr.y)*(.59+.41*_LMLit);
             indirect+=half3(.94,.989,1.)*lamp*cabin;
          }
          if(k==17 && (moulded||seat)){
              classroomReturn=lmResinLights(p,height,across,row,side,micro,v,rough,win,windowLight,seat)*cabin;
          }
      }
      if(height>.25&&height<3.63&&cabin>.08){
          float jointMask=saturate(1-abs(across-1.57)*.237);
          indirect+=b*cabin*half3(.082,.083,.068)*max(0.,jointMask)*smoothstep(2.27,3.34,height);
      }
    }
    // Indirect light from the existing floodlighting and concourse strips.
    if(p.x>82.26 && p.x<127.74 && p.z> -214.94 && p.z< -169.22 && p.y>4.12 && p.y<18.05){
        float arenaEdge=min(19.39-abs(p.x-105.),17.824-abs(p.z+189.535));
        half court=smoothstep(-.07,.07,arenaEdge);
        float span=abs(p.x-105.)>19.32?(p.z+212.17)/4.05:(p.x-105.)/4.12;
        half underLamp=.5+.5*cos(6.2831853*span);
        half pool=(.097+.047*underLamp)*(.86+.14*n.y);
        half bounce=lerp(pool,(.258+.068*n.y)*(1.-.38*smoothstep(12.,18.,p.y)),court);
        indirect+=b*half3(1.0,.973,.928)*bounce*(.94+.22*_LMLit);
    }
    // Cool borrowed light on the high landing next to the bow window.
    if(p.x> -18.9&&p.x<33.6&&p.z> -56.4&&p.z< -38.7&&p.y>-.48&&p.y<23.1){
       float portal=smoothstep(-46.1,-40.2,p.z)*(1.-smoothstep(2.1,4.4,abs(p.x-25.674)));
       float hall=(1.-smoothstep(-54.5,-46.5,p.z))*smoothstep(-16.,-13.,p.x)*(1.-smoothstep(13.,16.,p.x));
       float inLevel=smoothstep(3.62,3.8,p.y)*(1.-smoothstep(7.85,8.15,p.y));
       float poolOfLight=(.13+.16*max(hall,portal))*inLevel+.121*portal;
       float edge=smoothstep(-18.9,-17.8,p.x)*(1.-smoothstep(32.6,33.6,p.x))*smoothstep(-56.4,-54.3,p.z)*(1.-smoothstep(-39.7,-38.7,p.z));
       indirect+=b*half3(1.,.973,.889)*poolOfLight*edge*(1.-_LMNight);
    }
    float2 weatherUV=mapUV(p);

    half exposure=1;
    UNITY_BRANCH if(_LMWet+_LMSnow+_LMLit>.001){
      half roof=tex2Dlod(_LMRoof,float4(weatherUV,0,0)).r*63.75-8;
      exposure=1-smoothstep(.25,.76,roof-p.y);
      if(_LMSnow>.01){
        lmSnowCover(p,n,v,weatherUV,k,exposure,b,rough,micro,indirect);
      }
      if(_LMWet>.01&&up>.51&&exposure>.01){
        float2 rip=p.xz*.98;
        float shimmer=sin(rip.x*2.22+sin(rip.y*1.54))+sin(rip.y*3.8+sin(rip.x*4.2));
        float wet=exposure*_LMWet*(k==2||k==41||k==3||k==11||(k>=20&&k<=28)?.93:k==1||k==10||k==12||k==13||k==14?.25:.64);
        b*=1-.43*wet;
        half reflectance=.051+.41*pow(1-saturate(dot(n,v)),3);
        half3 reflected=lerp(hazeTint(),half3(.191,.26,.356)*(1-_LMNight),saturate(v.y));
        float patch=smoothstep(.20,.79,LM_ROUGH(5,rip*.23).r+.14*shimmer);
        rough=lerp(rough,.172+.156*patch,wet);
        indirect+=reflected*reflectance*wet*(.69+.249*patch);
      }
      if(_LMLit>.001){
        half lamp=tex2Dlod(_LMGlow,float4(weatherUV,0,0)).r;
        half outerHeight=tex2Dlod(_LMRoof,float4(weatherUV+n.xz*.0025,0,0)).r*63.75-8;
        half inside=(1-exposure)*smoothstep(.3,1.59,min(outerHeight,roof)-p.y);
        half3 localLamp=0;
        if(p.z< -209 && p.x>18 && p.x<69){
          float3 bulb=float3(p.x<42.47?38.078:46.79,4.175,p.z< -229.69?-232.655:-226.725);
          half warm=pool(p,n,bulb,.015)*1.78+pool(p,n,float3(42.47,3.96,-229.69),.012)*1.42;
          warm+=pool(p,n,float3(42.45,4.46,-225.4),.072)*1.7;
          localLamp=half3(1,.516,.189)*warm;
        }
        if(p.x>155 && p.z> -27 && p.z<38){
          half warm=pool(p,n,float3(178.27,5.34,10.44),.0056)*2.08+pool(p,n,float3(181.11,5.75,6.07),.0039)*1.31;
          warm+=pool(p,n,float3(192.42,5.93,1.17),.006)*1.12+pool(p,n,float3(201.31,2.24,17.73),.009)*1.02;
          localLamp=half3(1,.541,.201)*warm;
          localLamp+=half3(.24,.621,.817)*pool(p,n,float3(217.21,2.24,6.67),.005)*1.35;
        }
        courtLight=lmCourtLight(p,n);
        // The XZ light mask describes bulbs at ground level. At the portico,
        // the same samples would light the upper storeys even through the slab.
        half portico=lmPortico(p);
        lamp*=1.-portico;
        inside*=1.-.87*portico;
        localLamp+=lmLakeBounce(p,n);
        indirect+=b*localLamp*_LMLit;
        half3 light=lerp(half3(.568,.34,.129),half3(.618,.547,.374),inside);
        indirect+=b*_LMLit*(light*(lamp*.54+.32*inside)+half3(.092,.106,.13)*inside);
      }
    }
    ambient*=lerp(1,half3(.982,1.05,1.114),_LMCloud)*lerp(1,half3(.137,.217,.34),_LMNight);
    // QA codes 3-8 report linear quantities before the film pass. 9 and 10
    // change one source of variation at a time under the original lighting.
    if(_LMTest17==3.)return half4(saturate(b),1.);
    if(_LMTest17==4.)return half4(saturate(rough.xxx),1.);
    if(_LMTest17==5.)return half4(.5+.5*micro,1.);
    if(_LMTest17==6.)return half4(edgeInfo.x,edgeInfo.y,max(max(plinthMask,deskMask),classroomOcclusion),1.);
    if(_LMTest17==7.)return half4(0.,0.,0.,1.);
    if(_LMTest17==8.)return half4(lmInspectUV(uv,p,i.tint.rgb,k,solid,an),1.);
    if(_LMTest17==10.)rough=.5;
    if(_LMQuality>.5 && k!=10 && k!=12 && k!=1 && k!=13){
        half3 f0=lerp(reflectivity.xxx,b,i.finish.x);
        // The conductor's coloured specular response replaces diffuse
        // energy. Intact paint keeps its neutral Fresnel and full pigment.
        b*=1.-i.finish.x;
        half variance=saturate(dot(ddx(micro),ddx(micro))+dot(ddy(micro),ddy(micro)));
        half filtered=min(.98,sqrt(rough*rough+.133*variance));
        half3 fresnelSpec=highlight(micro,l,v,filtered,f0);
        shine=lerp(shine,fresnelSpec,.899)*smoothstep(0.,.09,geom);
        float rim=pow(1.-saturate(dot(micro,v)),4.);
        half3 flash=lerp(f0,half3(1.,1.,1.),rim*(1-filtered));
        half3 reflected=reflect(-v,micro);
        float zenith=saturate(reflected.y*.86+.29);
        half3 dome=lerp(half3(.225,.21,.18),skylight*1.753,zenith);
        if(k==8 && i.finish.x>.4){
            // The nearby buildings and sky use the same reflection space
            // as the window panes. Matte lacquer stays on the diffuse path.
            half outer,clearSky;
            half3 sharp=lmReflection(p,micro,reflected,dist,outer,clearSky);
            half spread=smoothstep(.13,.47,filtered);
            dome=lerp(sharp,dome,.32+.68*spread);
        }
        indirect+=dome*flash*(1.-.905*filtered)*(.071+.765*field.x+.082*field.y)*(1.-_LMNight*.914);
    }
    if(_LMQuality>.5)indirect+=roomLight(p,n,v,b,k);
    // Low western light catches glazed edging and polished hard surfaces.
    if(_After.x>.002 && k!=6 && rough<.71 && field.x>.22){
       float3 r=reflect(-v,micro);
       float facing=pow(saturate(dot(r,normalize(float3(_After.z,.161,_After.w)))),7.);
       indirect+=half3(.76,.236,.084)*facing*field.x*_After.x*(.71-rough)*(.18+.93*pow(1.-saturate(dot(n,v)),3.));
    }
    // Sunlight and skylight remain separate. Occlusion also attenuates bounced light.
    half contact=saturate(.74*edgeInfo.x+.411*edgeInfo.y);
    // Separate wall-mounted lamps from the all-evening fluorescent fill.
    half afterSchool=lmLateCourt(p);
    indirect*=lerp(half3(1.,1.,1.),half3(.032,.017,.012),afterSchool);
    ambient*=lerp(half3(1.,1.,1.),half3(.32,.24,.19),afterSchool);
    indirect+=b*courtLight;
    indirect*=1.-lerp(.715,.42,wall16)*contact;
    half3 radiance=(b*ambient+indirect)*(1.-lerp(.224,.109,wall16)*contact)
        +(b*diffuse*directShare+shine)*_LightColor0.rgb*sh*(1.-.192*edgeInfo.y);
    radiance*=1.-lerp(.168,.027,wall16)*daylightRatio*max(0.,field.x);
    // Cast bronze strokes catch the sky and the light apron around the gate.
    if(k==8 && p.x> -22.45 && p.x< -8.62 && p.z> -282.59 && p.z< -282.319 && p.y>.79 && p.y<1.979){
       half3 rr=reflect(-v,micro);
       half sheen=.27+.65*smoothstep(-.11,.28,rr.y);
       half edgeFlash=exp2(-12.7*abs(rr.y-.213));
       half env=.24+.76*(1.-_LMNight)*(.99-.248*_LMCloud);
       half fres=pow(1.-saturate(dot(v,micro)),3.);
       half3 alloy=half3(.907,.684,.331);
       half weathered=.905+.11*LM_WRAP(_Chips,uv*.828).r;
       radiance=radiance*.813+env*weathered*alloy*(sheen*.311+.721*edgeFlash+.172*fres);
    }
    // Soft return light from the pale paving under the first canteen canopy.
    UNITY_BRANCH if(abs(p.z-16.73)<5.63 && p.x>234.76 && p.x<239.67 && p.y>-.43 && p.y<4.19){
        half boundary=1.-smoothstep(4.43,5.63,abs(p.z-16.73));
        half sunlit=(1.-_LMNight)*(.91-.41*_LMCloud)*(.68+.64*saturate(-l.x));
        half frontOpening=(.37+.63*max(0.,-n.x))*(1.-.48*sh);
        half transom=smoothstep(2.66,3.259,p.y);
        half crest=transom*smoothstep(.02,.32,b.r-b.g);
        half3 warmth=half3(1.025,.912,.782);
        half bounce=(sunlit+.068)*boundary*(.34+.78*frontOpening)*(.45+.33*transom+.52*crest);
        bounce*=1.-.31*contact;
        radiance+=b*warmth*bounce;
        if(k==8 || k==6)radiance+=half3(.021,.016,.012)*bounce;
    }
    if(k==234){
        // The frosted cover transmits skylight without changing the opacity of the roof.
        half upUnder=1.-smoothstep(5.221,5.27,p.y);
        radiance+=b*half3(.881,.94,1.)*(.215+.732*(1.-_LMNight)*(1.-.44*_LMCloud)+upUnder*.232*_LMNight);
    }
    UNITY_BRANCH if(p.y>12.142 && p.y<15.158 && p.x>30.8 && p.x<53. && p.z>-61. && p.z< -38.)
        radiance=lmReadingRoom(p,n,v,b,k,radiance,rough,contact);
    radiance*=1.-.815*classroomOcclusion;
    radiance*=1.-classroomMask*(_LMNight*.215+.126);
    // Pigmented polyethylene stays saturated in strong reflected daylight.
    // Keep unpigmented desks grey and leave tube and edge highlights intact.
    if(classroomMask>.05 && (seat||moulded) && b.g>1.28*b.r && b.g>1.54*b.b){
       half dayPoly=(1.-_LMNight)*(1.-.35*_LMCloud);
       half weight=(moulded?.978:.39)*saturate(n.y)*dayPoly;
       float deskAcross=(p.z-(p.z>35.95?42.:0.))*(p.z>35.95 || (p.x> -18.116 && p.x<15.116)?1.:-1.);
       half skyStrip=smoothstep(1.65,4.17,deskAcross);
       half3 pigment=lerp(half3(.741,.926,.403),half3(.888,1.19,.454),skyStrip);
       radiance*=lerp(half3(1.,1.,1.),pigment,weight);
    }
    if(k==249 && classroomMask>.1)
       radiance*=lerp(half3(1.09,1.09,1.13),half3(1.521,1.791,1.812),1.-_LMNight);
    radiance+=classroomReturn*(1.-.891*max(classroomOcclusion,contact));
    if(classroomMask>.025){
       half low=frac((p.y-(p.z>35.95?1.9:0.)+.023)/3.8)*3.8;
       if(low<.14 && n.y>.75)radiance*=.798;

       // Illumination falls off towards sawn edges and between adjacent pale steel supports.
       half waist=1.-smoothstep(.49,.888,frac((p.y+.02-(p.z>20.?1.9:0.))/3.8)*3.8);
       half density=(1.-.72*max(0.,n.y))*waist*classroomMask;
       radiance*=1.-.108*density;
       if(k==17){
           half under=smoothstep(.2,.82,waist)*(1.-max(0.,n.y));
           radiance*=1.-.31*under;
           if(b.g>1.28*b.r && b.g>1.54*b.b)radiance*=half3(.87,1.071,.656);
       }else if(k==202)radiance*=1.-.155*density;
    }
    if(abs(p.x)<18.3 && p.y<3.72 && abs(p.z)<6. && sh<.42)
       radiance+=b*half3(.109,.107,.105)*(1.-_LMNight*.47)*(1.-smoothstep(4.7,6.,abs(p.z)));
    if(p.y<6.4 && abs(p.x-42.49)<6. && abs(p.z+229.72)<5.9)
       radiance+=b*half3(.12,.105,.079)*(1.-_LMNight*.76)*(1.-smoothstep(4.3,5.9,max(abs(p.x-42.49),abs(p.z+229.72))));
    // A localized grey-card test for the A building. Zero during normal play.
    if(_LMTest17==1 && p.z>-9 && p.z<7 && p.x>-56 && p.x<-12 && p.y>.12)
        radiance=.34*(ambient+diffuse*_LightColor0.rgb*sh)*(1.-.18*contact);
    // Daylight from the north return at the admin foyer. View-dependent
    // muntin reflections belong only to the thin acrylic and brushed steel.
    UNITY_BRANCH if(p.y>3.79 && p.y<7.79 && p.x> -21.12 && p.x<33.09 && p.z> -54.54 && p.z< -42.77){
        half sky=(1.-_LMNight)*(1.-.285*_LMCloud);
        half lateral=smoothstep(-50.52,-47.20,p.z);
        half facade=1.-smoothstep(.19,.94,abs(p.x+13.674));
        half ret=facade*smoothstep(.64,.94,n.x);
        half fill=.349*ret*lateral*lateral+.041*ret;
        half stone=smoothstep(27.84,29.58,p.x)*(1.-smoothstep(29.61,30.053,p.x))*smoothstep(-50.8,-49.5,p.z);
        half hallFade=(1.-smoothstep(29.581,30.296,p.x))*smoothstep(-54.52,-54.026,p.z)
           *(1.-smoothstep(14.922,15.092,p.x)*(1.-smoothstep(-50.868,-50.571,p.z)));
        half wash=(.207+.074*sky)*stone;
        half desk=(1.-smoothstep(1.40,5.60,abs(p.x+13.61)))*saturate(.37+.63*n.y);
        half glaze=(k==16||k==210)&&n.y>.98&&p.y<3.81?1.:0.;
        half hue=facade*glaze*(.286+.33*lateral);
        radiance+=b*(half3(.985,1.,1.025)*(sky*(fill+.064*desk)+.228*glaze+.26*hue)
          +half3(1.,.885,.707)*wash)*(1.-.355*contact)*hallFade;
        if(abs(p.x+13.674)<.048 && p.z> -50.30 && p.z< -47.20 && p.y<6.19 && n.x>.69 && (k==8||k==17)){
            half3 rebound=reflect(-v,n);
            float2 at=p.xy+rebound.xy*((-42.72-p.z)/max(.025,rebound.z));
            half pane176=smoothstep(-13.37,-13.14,at.x)*(1.-smoothstep(-7.2,-6.97,at.x))
                *smoothstep(4.33,4.59,at.y)*(1.-smoothstep(7.,7.28,at.y));
            half louvre=1.-smoothstep(.316,.475,abs(frac((at.x+13.37)/.798)-.5))*.828;
            half flash=pane176*louvre*smoothstep(.18,.74,rebound.z)*sky;
            radiance+=half3(.86,.976,1.046)*(.012+.082*flash)+b*(sky*.165+.08);
        }
        half side=ret*(1.-smoothstep(-50.05,-47.99,p.z))*(1.-.5*_LMNight);
        radiance*=1.-half3(.37,.395,.372)*side;
    }
    // Reflected sky from the south reaches the open aisle, two end
    // windows, the soffit and the pale secondary beams behind the shafts.
    UNITY_BRANCH if(p.y>3.79 && p.y<7.814 && abs(p.x-.396)<14.852 && p.z> -59.628 && p.z< -53.70){
        half roof=smoothstep(7.32,7.57,p.y)*saturate(.43-.62*n.y);
        half endPane=smoothstep(12.27,13.79,abs(p.x-.396))*(.29+.71*abs(n.x));
        half south=smoothstep(-59.628,-59.195,p.z)*(1.-smoothstep(-54.605,-53.70,p.z));
        half airLight=(1.-_LMNight)*(1.-.29*_LMCloud);
        half bounceRoof=(.057+.40*roof+.386*endPane+.113*max(0.,n.y));
        radiance+=b*half3(.938,1.002,1.099)*bounceRoof*south*(.18+.82*airLight)*(1.-.506*contact);
    }
    // Track heads wash the walls. The suspended circular fixture falls
    // off above the cabinets. Use the actual 45-degree boundary so that
    // neither exhibits nor warm light continue into the reading hall.
    UNITY_BRANCH if(p.y>3.807 && p.y<7.36 && p.x>15.136 && p.x<35.925 &&
                  p.z> -59.305 && p.z< -42.925 && p.x-p.z<83.846 && (p.x>29.786||p.z< -50.872)){
        float2 delta=p.xz-float2(23.842,-53.064);
        float radius=length(delta);
        half roundWall=(1.-smoothstep(.35,.82,abs(radius-4.56)))*(1.-smoothstep(-1.86,-.46,delta.y));
        half high=smoothstep(4.68,6.87,p.y);
        half cove=roundWall*(.186+.442*high);
        half floorGrazing=1.-smoothstep(.13,.57,abs(p.y-3.818));
        half ledge=smoothstep(6.54,7.09,p.y);
        half east=smoothstep(29.415,30.45,p.x);
        half caseWall=(1.-smoothstep(.24,1.41,abs(p.z+50.983)))*(1.-east);
        half exhibit=max(caseWall,max(1.-smoothstep(.12,.95,min(abs(p.z+43.12),abs(p.z+59.06))),
                                     1.-smoothstep(.1,.92,min(abs(p.x-15.387),abs(p.x-35.67)))));
        float s=abs(n.x)>.71?p.z:p.x;
        half beam=abs(frac((s-20.051)/.868+.5)-.5);
        half foot=1.-smoothstep(.08,.84,abs(p.y-5.982));
        half pool=1.-smoothstep(.02,.54,beam*(.72+.39*high));
        half cone=exhibit*(.13+.16*foot+.43*pool*foot+.091*pool);
        half disc=1.-smoothstep(.41,3.82,length(p.xz-float2(23.85,-54.221)));
        half fill=.176+.163*disc+.104*ledge+.113*floorGrazing;
        half room=(1.-.175*_LMNight)*(1.-.67*contact);
        half3 warm=half3(1.115,.883,.623)*(cove+cone)+half3(1.101,.968,.789)*fill;
        half glint=(k==17||k==8||k==191)?.065:.018;
        float3 toLamp=normalize(float3(23.85,6.70,-54.221)-p);
        half3 shine=reflect(-v,n);
        half hot=smoothstep(.843,.997,dot(shine,toLamp))*disc*glint;
        radiance+=room*(b*warm+half3(1.,.921,.793)*hot);
        if(k==210 && n.y>.98 && abs(p.y-3.818)<.0019){
            // Reflection of the circular diffuser, broadened by the honed
            // finish. No outdoor highlights projected through this room.
            float2 reflected=p.xz+shine.xz*(2.873/max(.065,shine.y));
            half d=length(reflected-float2(23.85,-54.221));
            half discLight=1.-smoothstep(.11,1.50,d);
            half halo=1.-smoothstep(.04,.66,abs(d-2.492));
            radiance+=half3(1.,.939,.797)*(.122*discLight+.023*halo)*room;
        }
    }
    // Interior light from the hall's two banks of diffusers and side glazing.
    if(p.x>78.99 && p.x<131.01 && p.z>-215.42 && p.z<-164.69 && p.y>.126 && p.y<15.8){
        // A 20mm boundary and 3mm half-court stripe on the six blue tabletops.
        if(p.x>114.8 && p.z>-188.1 && p.z<-176.2 && p.y>.903 && p.y<.924 && n.y>.85){
            float2 q=abs(frac((p.xz-float2(115.96,-177.72))/float2(5.82,8.9)+.5)-.5)*float2(5.82,8.9);
            float2 dd=max(.0005,fwidth(q)*.67);
            float2 bounds=smoothstep(float2(.7425,1.35)-dd,float2(.7425,1.35)+dd,q);
            half stripe=1.-smoothstep(.0015-dd.x,.0015+dd.x,q.x);
            b=lerp(b,half3(.849,.856,.855),max(max(bounds.x,bounds.y),stripe)*.91);
            radiance=lerp(radiance,b*.542,max(max(bounds.x,bounds.y),stripe)*.85);
        }
        half ground=1.-smoothstep(3.71,4.10,p.y);
        float2 lamps=(p.xz-float2(109.185,-190.198))/float2(3.40,3.49);
        float2 a=abs(frac(lamps)-.5);
        half pool=1.-smoothstep(.03,.44,dot(a,a));
        half daylight=(1.-_LMNight)*smoothstep(6.,25.,abs(p.x-105.));
        half fill=lerp(.104+.14*daylight,.203+.053*pool+.052*daylight,ground);
        radiance+=b*half3(.956,.982,1.)*fill*(1.-.56*contact)*(.885+.156*n.y)*(1.-_LMNight*.42);
    }
    UNITY_BRANCH if(k==179||k==180)
        radiance=lmHallFinish(p,n,micro,v,rough,radiance,k);
    return half4(aerial(radiance,p),1);
  }
  ENDCG
 }
 Pass{
  Tags { "LightMode"="ShadowCaster" }
  ZWrite On ZTest LEqual Cull Off
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_shadowcaster
  #pragma multi_compile_instancing
  #include "UnityCG.cginc"
  #include "LumingCloth.cginc"
  struct vin{float4 vertex:POSITION;float4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
  #include "LotusSeason.cginc"
  float _LMSeason, _LMQuality;
  float4 vert(vin v):SV_POSITION{UNITY_SETUP_INSTANCE_ID(v);
    if(abs(v.color.a*255.-185.)<.45 && !lmLotusVisible(v.color.b,_LMSeason))return float4(0,0,0,0);
    if(!lmFloweringVisible(v.color.a,_LMSeason))return float4(0,0,0,0);
    if((abs(v.color.a*255.-187.)<.45 || abs(v.color.a*255.-183.)<.45) && _LMSeason>2.5)return float4(0,0,0,0);
    cloth13(v.vertex,v.color.a);
    if(_LMSeason<2.5 && v.color.a<.001 && all(abs(v.color.rgb*255.-float3(27.,69.,58.))<.49)){
        // The two trunk wraps at the sports hall are only present in the winter reference.
        float3 wrap=mul(unity_ObjectToWorld,v.vertex).xyz;
        if(wrap.y<.81 && wrap.x>62.3 && wrap.x<66.8 && wrap.z< -124.85 && wrap.z> -129.4)v.vertex=float4(0,0,0,0);
    }
    if(abs(v.color.a*255.-36.)<.45){
        // Lower the sprigs into the underlying hedge at their distance limit.
        float3 root=unity_ObjectToWorld._m03_m13_m23;
        float reach=_LMQuality>1.5?23.:12.;
        v.vertex.z-=.152*smoothstep(reach-5.,reach,distance(root,_WorldSpaceCameraPos));
    }
    if(abs(v.color.a*255.-5.)<.45 && all(abs(v.color.rgb*255.-float3(80,67,55))<.45) && v.vertex.y>.74)v.vertex.y=.34; return UnityApplyLinearShadowBias(UnityObjectToClipPos(v.vertex));}
  float4 frag():SV_Target{return 0;}
  ENDCG
 }
}
}

