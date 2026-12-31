Shader "Luming/Raceme" {
 Properties {
   _LM179SprigShape ("圆叶轮廓",Range(0,1))=1
   _LM179SprigColour ("叶色收敛",Range(0,1))=1
   _LM179SprigWax ("柔和反光",Range(0,1))=1
   [NoScaleOffset] _LM177Corolla ("Flag, wings and bud · linear",2D)="white"{}
 }
 SubShader {
  Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
  Cull Off
  CGINCLUDE
  #include "UnityCG.cginc"
  #include "Mantle180.cginc"
  // The seven authored points share a leaf id and a root at (191,133).
  // Cup the margins around their vein and bend the distal fan more than
  // the petiole. Use the undeformed position for regional pigments.
  void lmFan180(inout float4 vertex,float4 tint,float3 lamina,float qa,float wet,float snow){
      if(tint.b*255.<=167.5 || tint.a<=.5)return;
      float3 p=mul(unity_ObjectToWorld,vertex).xyz;
      float2 leaf=(tint.rg*255.-float2(191.,133.))/float2(58.,116.);
      float along=saturate(leaf.y);
      float id=floor(tint.b*255.+.5)-168.;
      float seed=(id-12.*floor(id/12.))/11.;
      float3 n=mul((float3x3)unity_ObjectToWorld,lamina);
      n*=rsqrt(max(1.e-5,dot(n,n)));
      float2 air=lmWind180(p.xz,seed,qa)*(1.-.17*wet-.39*snow);
      float2 bend=air*(.003*along+.009*along*along);
      float arch=(.009+.006*seed)*along*(1.-along);
      float curl=leaf.x*(.004*leaf.x+.006*(seed-.5)+.005*air.y);
      float3 off=n*(arch+curl*along)+float3(bend.x,-.23*dot(air,bend),bend.y);
      if(lmSouthBed180(p))off=off*smoothstep(-.085,.04,p.y)+lmMantle180(p,qa,wet,snow);
      vertex.xyz+=mul((float3x3)unity_WorldToObject,off);
  }
  half _LM179SprigShape, _LM179SprigColour, _LM179SprigWax;
  // Gate bed only. Keep full-sized photinia and the four raised islands.
  half lmLowBed179(float3 p){
      return (1.-smoothstep(-284.64,-284.11,p.z))*(1.-smoothstep(.285,.467,p.y));
  }
  // The original fan is typically 72 x 29 mm. Its root is byte (191,133)
  // and its terminal lies at (191,249). Two pairs of small oval leaves
  // surround the original central vein, with one short leaf at its tip.
  half2 lmSprig179(float2 atlas,half seed,half low,half oldMask){
      float2 foot=fwidth(atlas)*float2(255./58.,255./116.);
      half closeView=saturate(1.57-6.31*max(foot.y,.36*foot.x));
      half form=low*_LM179SprigShape;
      half weight=form*closeView;
      half distant=oldMask*(1.-.134*form);
      if(weight<.001)return half2(distant,1.);
      half age=seed-.5;
      half2 q=(atlas*255.-float2(191.,133.))*float2(1./58.,1./116.);
      q*=half2(1.-.18*age,1.+.136*age);
      half u=abs(q.x);
      half y=q.y-.202*u-.077*age*q.x;
      half2 side=half2((u-.415)*2.68,(y-.208-.257*step(.3365,y))*9.40);
      half2 endLeaf=half2((q.x-.08*age)*3.22,(q.y-.735)*7.23);
      half rib=min(1.-14.*u,9.*(.703-q.y));
      half oval=1.-min(dot(side,side),dot(endLeaf,endLeaf));
      half cut=clamp(max(rib,oval),-1.,1.);
      half pigment=.692+.349*saturate(oval)+.121*saturate(q.y);
      pigment*=lerp(.82,1.,smoothstep(.02,.29,q.y));
      // Preserve derivative-based sample coverage and drop back to filtered
      // source coverage once individual leaves are smaller than a pixel.
      return half2(lerp(distant,.468+.431*cut,weight),lerp(1.,pigment,weight));
  }
  ENDCG
  Pass {
   Tags {"LightMode"="ForwardBase"}
   // Thin petal cutouts use sample coverage in the MSAA path only.
   AlphaToMask On
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #include "Luming.cginc"
   #include "Grove.cginc"
   sampler2D _LM177Corolla;
   struct Input {float4 vertex:POSITION;float4 tint:COLOR;half4 lamina:TEXCOORD1;};
   struct Out {
      float4 pos:SV_POSITION;
      float3 relative:TEXCOORD0;
      half4 anthocyanin:COLOR;
      float3 uv:TEXCOORD2;
      half4 arch:TEXCOORD3;
      SHADOW_COORDS(1)
   };
   Out vert(Input v){
      Out o;
      o.arch.w=0.;
      float3 planted=mul(unity_ObjectToWorld,v.vertex).xyz;
      lmFan180(v.vertex,v.tint,v.lamina.xyz,_LMTest17,_LMWet,_LMSnow);
      o.pos=UnityObjectToClipPos(v.vertex);
      bool blade=v.tint.a>.5;
      bool evergreen=v.tint.b*255.>167.5&&blade;
      if(!evergreen&&_LMSeason>(blade?2.5:.5))o.pos=0.;
      o.relative=mul(unity_ObjectToWorld,v.vertex).xyz-_WorldSpaceCameraPos;
      float packedDye=floor(v.tint.b*255.+.5);
      float dyeCode=evergreen?packedDye-168.:packedDye;
      int k=(int)floor(dyeCode/(evergreen?12.:24.));
      // Exact sRGB source pigments in material slot order. The neutral guide
      // at the throat is localised by the nectar mask, never a white triangle.
      half3 dye;
      if(blade){
          if(k==0) dye=half3(59,83,42);
          else if(k==1) dye=half3(73,97,44);
          else if(k==2) dye=half3(77,106,49);
          else if(k==3) dye=half3(93,124,57);
          else if(k==4) dye=half3(103,132,60);
          else if(k==5) dye=half3(119,151,73);
          else dye=half3(139,161,77);
      }else{
          if(k==0) dye=half3(112,101,73);
          else if(k==1) dye=half3(136,144,89);
          else if(k==2) dye=half3(120,89,147);
          else if(k==3) dye=half3(156,122,185);
          else if(k==4) dye=half3(178,148,209);
          else if(k==5) dye=half3(196,171,223);
          else if(k==6) dye=half3(214,193,233);
          else if(k==7) dye=half3(227,213,240);
          else if(k==8) dye=half3(241,232,247);
          else dye=half3(232,219,243);
      }
      half3 base=GammaToLinearSpace(dye/255.);
      if(blade){
          half y=dot(base,half3(.28,.58,.14));
          base=lerp(base,y*(_LMSeason<.5?half3(.98,1.26,.39):half3(1.62,.94,.275)),_LMSeason<.5?.41:_LMSeason>1.5?.74:0.);
      }
      if(evergreen) {
          base=GammaToLinearSpace(dye/255.);
          base=lerp(base,base*half3(1.01,1.12,.79),saturate(planted.y*.69+.54));
          base=lerp(base,base*half3(.884,.843,.792),saturate(_LMSeason-2.));
      }
      if(evergreen){
          float3 place=planted;
          // Name wall: very fine, low groundcover in front of a dark row
          // with yellow growing tips. The two small clumps sit within it.
          if(place.z< -282.245 && place.z> -292.519 && abs(place.x)>8.58 &&
             abs(place.x)<37.19 && place.y>-.37 && place.y<1.012){
              float2 a=place.x<0.?(place.xz-float2(-13.239,-285.31))/float2(.765,.558):
                                   (place.xz-float2(17.26,-285.73))/float2(.905,.445);
              float2 b=place.x<0.?(place.xz-float2(-16.754,-286.932))/float2(1.012,.644):
                                   (place.xz-float2(25.13,-286.446))/float2(.716,.534);
              half scallop=sin((abs(place.x)+.866*(place.y-.35))*6.1);
              half mantle179=smoothstep(-284.59,-284.021,place.z+.042*scallop);
              half crown=smoothstep(-283.932,-283.352,place.z);
              float groupD2=min(dot(a,a),dot(b,b));
              half group=1.-(place.x<0.?smoothstep(.54,1.27,sqrt(groupD2)):smoothstep(.39,1.141,groupD2));
              half leafID=(dyeCode-12.*k)/11.;
              half tip=smoothstep(.606,.804,place.y+.038*scallop+.103*(leafID-.5))*crown;
              half newTip=(1.-smoothstep(1.4,3.,_LMSeason)*.764)*
                      saturate(lerp(tip*.96+group*(.31+.48*leafID),
                                    tip*.88+group*(.247+.413*leafID),_LM179SprigColour));
              o.arch.w=lmLowBed179(place);
              half3 subdued=half3(.014,.027,.004)+base*half3(.159,.213,.115);
              half3 first=lerp(base*half3(.529,.646,.432),subdued,o.arch.w*_LM179SprigColour);
              half3 deep=base*lerp(half3(.357,.322,.414),half3(.712,.218,.389),smoothstep(.75,.97,leafID));
              base=lerp(lerp(first,deep,mantle179),lerp(half3(.408,.444,.072),half3(.306,.323,.062),_LM179SprigColour)*(.724+.421*leafID),newTip);
          }
      }
      o.anthocyanin=half4(base,evergreen?(dyeCode-12.*k)/11.:(dyeCode-24.*k)/23.);
      o.uv=float3(v.tint.xy,blade?1.:0.);
      o.arch.xyz=mul((float3x3)unity_ObjectToWorld,v.lamina.xyz);
      TRANSFER_SHADOW(o);
      return o;
   }
   half4 frag(Out i):SV_Target{
      half4 q=tex2D(_LM177Corolla,i.uv.xy);
      half2 gateSprig=lmSprig179(i.uv.xy,i.anthocyanin.a,i.arch.w,q.b);
      q.b=gateSprig.x;
      float3 a=ddx(i.relative),b=ddy(i.relative);
      float2 fold=float2(ddx(q.r),ddy(q.r))*.0012455;
      half feather=saturate(.5+(q.b-.468)/max(.06,fwidth(q.b)));
      half coverage=_LMQuality>.5 ? feather : step(.468,q.b);
      clip(coverage-.041);
      half seed=i.anthocyanin.a;
      half floret=step(.035,seed);
      float3 crossAB=cross(b,a);
      float sq=max(dot(crossAB,crossAB),1.e-25);
      float3 base=crossAB*rsqrt(sq);
      float3 gradient=(cross(a,base)*fold.y+cross(base,b)*fold.x)*rsqrt(sq);
      gradient*=rsqrt(max(1.,dot(gradient,gradient)*2.13));
      // Keep the visible side of the petal towards the eye on either graphics API.
      base*=dot(base,i.relative)>0.?-1.:1.;
      float3 normal=i.arch.xyz;
      normal*=rsqrt(max(1.e-5,dot(normal,normal)));
      normal*=dot(normal,base)<0.?-1.:1.;
      float w=smoothstep(.04,.46,dot(normal,base))*floret;
      float3 curved=lerp(base,normal,w*(lerp(.869,.751,i.uv.z)-.236*i.arch.w));
      half3 n=normalize(curved-floret*gradient);
      half blossom=floret*(1.-i.uv.z);
      half3 col=i.anthocyanin.rgb*gateSprig.y*lerp(1.,.54+.73*q.g+.167*seed,floret);
      // Preserve the warm nectar guide independently of the violet edge.
      half edgeTint=saturate((q.g-.51)*2.);
      col*=1.-blossom*(.066+.084*saturate(col.g));
      col*=lerp(1.,half3(.911+.164*edgeTint,.848+.194*edgeTint,1.077),blossom);
      col=lerp(col,half3(1.,.876,.579),q.a*(.853-.134*seed));
      // The same corolla map reserves its last quadrant for the leaflets.
      half young=i.uv.z*saturate(.34+.71*seed+.27*(q.g-.5));
      col*=lerp(half3(1.,1.,1.),half3(1.18,1.166,.911),young);
      half sh=SHADOW_ATTENUATION(i);
      int qa=(int)(_LMTest17+.5);
      if(qa==9)n=base;
      half wet=saturate(_LMWet*(1.-_LMSnow));
      half snow=saturate(_LMSnow*(n.y*.85+.21));
      col=lerp(col*(1.-.132*wet),half3(.735,.77,.81),snow);
      half rough=lerp(lerp(.75,.537+.109*seed-.174*(q.g-.5)+.094*i.arch.w*_LM179SprigWax,floret),.334,wet);
      if(qa==10)rough=.56;
      if(qa==3)return half4(col,1.);
      if(qa==4)return half4(rough.xxx,1.);
      if(qa==5)return half4(n*.5+.5,1.);
      if(qa==8)return half4(frac(i.uv.xy*12.),.42,1.);
      if(qa>=11&&qa<=13)return foliageCheck(qa,n,sh);
      if(qa==1)col=.38;
      half3 v=normalize(-i.relative);
      half3 l=_WorldSpaceLightPos0.xyz;
      half3 h=l+v;h*=rsqrt(max(.0001,dot(h,h)));
      half3 direct=_LightColor0.rgb*(.081+.919*sh);
      half nl=dot(n,l);
      half back=saturate(-dot(v,l));
      half through=floret*(.131+.129*back*back)*saturate(.39-.6*nl)*(.31+.69*sh)*(1.-_LMNight);
      half3 ambient=groveSky(saturate(n.y*.42+.537))*(.79+.058*floret);
      half spec=pow(saturate(dot(n,h)),lerp(81.,12.,rough))*(.018+.064*wet)*(1.-.68*i.arch.w*_LM179SprigWax);
      half petalSun=.148+.571*saturate(nl)+.366*saturate(-nl);
      half3 light=ambient+direct*lerp(petalSun,.40+.53*abs(nl),i.uv.z)+through*lerp(1.,.71,i.uv.z);
      light+=i.uv.z*(1.-_LMNight)*(.112+.214*back*back)*(.31+.69*saturate(-nl))*half3(.86,1.21,.68);
      // The outer skin of the trellis receives bounced light from the pale
      // stone floor and the sky between the slats. The dark stems remain solid.
      half reach=saturate(.52+.21*(i.relative.y+_WorldSpaceCameraPos.y));
      half sky=reach*(1.-_LMNight)*(1.-.38*_LMCloud);
      half amber=back*back*through;
      light+=(.092+.21*abs(nl)+.51*amber)*sky*i.uv.z*half3(1.13,1.14,.54);
      light+=blossom*sky*(.117+.146*edgeTint+.137*back*back)*half3(.994,.917,1.176);
      return half4(aerial(col*light+spec*direct,i.relative+_WorldSpaceCameraPos),coverage);
   }
   ENDCG
  }
  Pass {
   Tags {"LightMode"="ShadowCaster"}
   AlphaToMask Off Cull Off
   ZWrite On ZTest LEqual
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_shadowcaster
   #include "UnityCG.cginc"
   sampler2D _LM177Corolla;
   float _LMSeason,_LMTest17,_LMWet,_LMSnow;
   struct ShadowInput {float4 vertex:POSITION;float4 tint:COLOR0;half4 lamina:TEXCOORD1;};
   struct ShadowPlate {float4 pos:SV_POSITION;float4 motif:TEXCOORD0;};
   ShadowPlate vert(ShadowInput v){
     ShadowPlate o;
     o.motif=float4(v.tint.rg,0.,0.);
     float3 place=mul(unity_ObjectToWorld,v.vertex).xyz;
     lmFan180(v.vertex,v.tint,v.lamina.xyz,_LMTest17,_LMWet,_LMSnow);
     o.pos=UnityApplyLinearShadowBias(UnityObjectToClipPos(v.vertex));
     bool evergreen=v.tint.b*255.>167.5&&v.tint.a>.5;
     if(!evergreen&&_LMSeason>(v.tint.a>.5?2.5:.5))o.pos=0.;
     if(evergreen){
        if(place.z< -282.245 && place.z> -292.519 && abs(place.x)>8.58 &&
           abs(place.x)<37.19 && place.y>-.37 && place.y<1.012){
           float id=floor(v.tint.b*255.+.5)-168.;
           o.motif.zw=float2((id-12.*floor(id/12.))/11.,lmLowBed179(place));
        }
     }
     return o;
   }
   float4 frag(ShadowPlate i):SV_Target{
     // The directional light sees each tiny floret at a grazing angle.
     // Mip 4 still has 32 texels across each half-atlas silhouette.
     // Keep perspective camera depth on the same sample as ForwardBase.
     half mask;
     if(abs(UNITY_MATRIX_P._m33)>.5)
       mask=tex2Dlod(_LM177Corolla,float4(i.motif.xy,0.,4.)).b;
     else
       mask=tex2D(_LM177Corolla,i.motif.xy).b;
     mask=lmSprig179(i.motif.xy,i.motif.z,i.motif.w,mask).x;
     clip(mask-.468);
     return 1;
   }
   ENDCG
  }
 }
}
