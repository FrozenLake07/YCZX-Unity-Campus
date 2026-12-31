Shader "Luming/Meadow"
{
 SubShader {
  Tags { "Queue"="Geometry+27" "RenderType"="Opaque" }
  Pass {
   Tags { "LightMode"="ForwardBase" }
   ZWrite On Cull Off
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
   #pragma multi_compile_instancing
   #pragma instancing_options nolightprobe nolightmap
   #include "Luming.cginc"
   #include "Wind180.cginc"
   #include "Grove.cginc"
   float4 _LMGrassRange;
   struct V {float4 vertex:POSITION;half4 color:COLOR;float4 alt:TEXCOORD0;float4 blade:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct F {float4 pos:SV_POSITION;float3 ws:TEXCOORD0;half4 albedo:COLOR0; SHADOW_COORDS(1) half2 detail:TEXCOORD2;};
   F vert(V v){
    UNITY_SETUP_INSTANCE_ID(v);
    F o;
    float3 root=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
    // Bank strips are up to 2.5 m across. Fade each blade into its own
    // contact point instead of sliding the entire bankBlade toward a tile pivot.
    bool bankBlade=v.color.a>.5;
    float3 off=mul((float3x3)unity_ObjectToWorld,v.vertex.xyz);
    float3 axis=unity_ObjectToWorld._m01_m11_m21;
    bool shaped=v.blade.w>.5;
    float3 origin=shaped?root+mul((float3x3)unity_ObjectToWorld,v.blade.xyz):
                  (bankBlade?root+off-axis*v.vertex.y:root);
    float d=distance(origin,_WorldSpaceCameraPos);
    float fade=saturate((_LMGrassRange.y-d)*_LMGrassRange.z);
    fade=fade*fade*(3-2*fade);
    // No partially clipped triangles. Members of the welded blade and its
    // folded ridge all have the same root, and share the same fade distance.
    UNITY_BRANCH if(fade<=0.)return (F)0;
    half dry=saturate(v.alt.w);
    float2 sway=shaped?origin.xz:root.xz+off.xz;
    half green179=.5,lay179=0.,cure179=0.,patch180=0.;
    UNITY_BRANCH if(shaped){
        float2 lawn179=sway;
        // Meadow 17.9. World XZ in metres, also Blender world XY.
        float basin179=sin(dot(lawn179,float2(.437,-.317)));
        float soil179=sin(dot(lawn179,float2(1.613,.943))+1.37*basin179);
        float tuft179=sin(dot(lawn179,float2(4.781,-6.193))+1.6*soil179+.94*basin179);
        patch180=tuft179;
        green179=saturate(.5+.23*basin179+.17*soil179+.19*tuft179);
        float pass179=dot(lawn179,float2(.108,.628))+.072*basin179+.037*soil179;
        lay179=1.-4.*abs(frac(pass179)-.5);
        cure179=_LMSeason<.5?.145-.119*green179:_LMSeason<1.5?.19-.185*green179:
                _LMSeason<2.5?.87-.44*green179:1.-.087*green179;
    }
    half summer=_LMSeason<.5?.055h:_LMSeason<1.5?.018h:_LMSeason<2.5?.82h:.965h;
    if(shaped)summer=cure179;
    if(_LMSeason>1.5 && _LMSeason<2.5)summer=lerp(summer,.154,(1.-dry)*westBank(origin.xz));
    // Pivot.w stores left, right and spine at 1,3,5 plus fractional
    // station along the lamina. Both sides share a single flex profile.
    float lane=floor((v.blade.w-1.)*.5);
    float station=saturate(v.blade.w-1.-lane*2.);
    float height=shaped?station:saturate(v.vertex.y*9.4);
    half seed179=frac(dot(v.blade.xz,float2(173.31,-219.73))+dot(root.xz,float2(.371,-.263)));
    float2 wind180=lmGrass180(shaped?sway:root.xz,seed179,_LMTest17);
    wind180*=(1.+_LMWet*.52)*(1.-dry)*(1.-.51*_LMSnow);
    if(shaped){
        // Work about each measured root in world metres. Adjacent short
        // tillers stay sheltered under a taller, uneven upper canopy.
        float3 span=(root-origin)+off;
        float rise=max(0.,v.vertex.y-v.blade.y)*length(axis);
        float growth=.135*patch180+.19*(seed179-.46)+.118*(green179-.5);
        float exposure=1.;
        if(bankBlade){
            // Shorter clipped blades around the four walks and the two
            // break lines. World-space phase remains continuous at joins.
            float2 bank=abs(origin.xz-float2(0.,-108.765));
            float pathMargin=min(bank.x,bank.y)-.939;
            float rimMargin=min(.676-origin.y,origin.y+.285)*1.86;
            exposure=smoothstep(.003,.105+.038*patch180,min(pathMargin,rimMargin));
            growth-=(1.-exposure)*(.26+.18*seed179);
        }
        float2 set180=float2(.986,-.169)*lay179*.087+float2(.043,-.074)*patch180;
        float flex=(.18+.092*seed179+.042*patch180)*station;
        float2 lean=(set180+wind180*flex)*exposure;
        // Preserve the established wind envelope even on tall wet grass.
        lean*=min(1.,.033/max(.001,rise*max(abs(lean.x),abs(lean.y))));
        // Second-order shortening keeps an outward-bending tip from
        // stretching and lets opposing leaves straighten before folding.
        float drop=dot(span.xz+.5*rise*lean,lean);
        off.y+=rise*growth-clamp(drop,-.15*rise,.24*rise);
        off.xz+=rise*lean;
    }else{
        off.xz+=(.02*wind180+.036*off.xz*(1.-dry))*height*height;
    }
    o.ws=bankBlade||shaped?lerp(origin-axis*.003,root+off,fade):root+off*fade;
    o.pos=UnityWorldToClipPos(o.ws);
    half3 col=lerp(GammaToLinearSpace(v.color.rgb),GammaToLinearSpace(v.alt.xyz),summer);
    col=lerp(col,col*half3(1.198,1.15,.927),step(_LMSeason,.44));
    half lum=dot(col,half3(.24,.63,.13));
    if(_LMSeason>2.5)col=lerp(col,lum*half3(1.24,1.01,.62),.71);
    half ridge=saturate(lane-1.);
    if(shaped){
        // Basal occlusion, waxy folds and occasional pale clipped tips. The
        // linear colour gradient survives even on the shortest understorey.
        half base179=smoothstep(.0,.42,height);
        half tip179=smoothstep(.49,1.,height);
        half straw179=tip179*saturate(4.18*seed179-2.96)*(1.-.57*green179);
        half3 hue179=lerp(half3(1.08,.957,.882),half3(.79,.994,1.071),green179);
        hue179=lerp(hue179,half3(1.,1.,1.),.64*summer);
        col*=hue179*(.621+.486*height)*(.68+.32*base179)*(1.+.095*ridge);
        col*=1.+(.081*(1.-ridge)*(lane*2.-1.))*(1.-.36*height);
        col*=lerp(half3(.85,.924,1.016),half3(1.045,1.021,.92),height);
        col*=1.+straw179*half3(.32,.13,.023);
        col*=.874+.134*green179+.092*seed179;
        // The base of each strip meets the cooler lower bank. Break up its
        // straight crest line without varying the measured bank profile.
        if(bankBlade){
            half crest179=smoothstep(-.285,.676,origin.y);
            col*=lerp(half3(.77,.83,.936),half3(1.08,1.023,.939),crest179);
        }
        col*=1.-_LMWet*(.206+.077*green179-.092*tip179);
    }else{
        // Preserve the authored flowers, clover, stalks and detached litter.
        half rise=.5+.5*sin(dot(sway,float2(1.348,-.785))+.86*sin(sway.x*2.08));
        half3 tint=lerp(half3(.823,.914,1.026),half3(1.047,1.012,.908),rise);
        col*=lerp(tint*(.68+.562*height),half3(.94,.925,.872),dry);
        col*=lerp(.79,1.,max(smoothstep(.0,.21,height),dry))*(1.-.238*_LMWet);
    }
    col=lerp(col,dot(col,half3(.23,.68,.09)).xxx,.066);
    col=lerp(col,half3(.782,.841,.866),_LMSnow*(.68+.27*height));
    o.albedo=half4(col,height*(1.-dry)*saturate((8.8-d)*.16));
    // Signed edges interpolate through zero along the natural midrib,
    // including the three-triangle leaves without a geometric centre rib.
    o.detail=half2(shaped?(1.-ridge)*(2.*lane-1.):1.,height);
    TRANSFER_SHADOW(o);
    return o;
   }
   half4 frag(F i):SV_Target {
    half shadow=SHADOW_ATTENUATION(i);
    half3 sky=lerp(half3(.343,.417,.502),half3(.256,.297,.421),_Dusk);
    sky*=lerp(1,half3(.14,.24,.355),_LMNight);
    sky=lerp(sky,half3(.537,.595,.679),_LMCloud*(1.-_LMNight));
    half direct=.192+.636*saturate(_WorldSpaceLightPos0.y);
    half transmission=0.,glint=0.;
    int qa=(int)(_LMTest17+.5);
    float3 a=cross(ddx(i.ws),ddy(i.ws));
    float3 n=a*rsqrt(max(dot(a,a),1.e-18));
    n*=dot(n,_WorldSpaceCameraPos-i.ws)<0.?-1.:1.;
    if(qa>=11&&qa<=13)return foliageCheck(qa,n,shadow);
    if(qa==3)return half4(i.albedo.rgb,1);
    half vein=1.-saturate(abs(i.detail.x));
    half cuticle=saturate(.695-.14*i.detail.y+.083*vein-.126*_LMWet);
    if(qa==4)return half4(cuticle.xxx,1);
    if(qa==5)return half4(n*.5+.5,1);
    if(qa==8){
        float2 b=floor(i.ws.xz*8.);
        return half4(lerp(.094,.69,frac((b.x+b.y)*.5)*2.).xxx,1);
    }
    if(_LMQuality>.5){
       // Only the nearest blades need the fold light. The root is dark and
       // the thin upper half admits some light from behind, on either face.
       half plane=abs(dot(n,_WorldSpaceLightPos0.xyz));
       half3 eye179=normalize(_WorldSpaceCameraPos-i.ws);
       half back=saturate(dot(-eye179,_WorldSpaceLightPos0.xyz));
       transmission=(back*back)*(.135+.19*plane+.103*vein)*i.albedo.a;
       direct*=1.+(.36*(plane-.5)+.129*(vein*vein-.4))*i.albedo.a;
       // A leaf's folded centre and its waxy upper portion catch the sun at different angles.
       // Clamp to a broad lobe on sub-pixel blades, to avoid sparkling during the walk.
       half3 bisect=normalize(eye179+_WorldSpaceLightPos0.xyz+half3(0.,.00001,0.));
       half hs=saturate(dot(n,bisect));
       hs*=hs;hs*=hs;hs*=hs;
       glint=hs*hs*(1.-cuticle)*(.032+.054*_LMWet)*i.albedo.a*(.56+.44*vein);
    }
    half3 sun=_LightColor0.rgb*(.065+.935*shadow)*(direct+half3(1.06,1.,.61)*transmission);
    half3 albedo=qa==1?half3(.38,.38,.38):i.albedo.rgb;
    half3 col=albedo*(sky+sun+float3(.052,.036,.014)*_LMLit);
    col+=_LightColor0.rgb*(glint*shadow);
    return half4(aerial(col,i.ws),1);
   }
   ENDCG
  }
 }
}
