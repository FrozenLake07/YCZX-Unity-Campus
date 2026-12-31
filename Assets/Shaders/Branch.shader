Shader "Luming/Branch" {
Properties {
 [NoScaleOffset] _LM177Layers ("Spring florets · linear",2DArray)=""{}
 _Bark ("Tree bark",2D)="gray"{} }
SubShader {
 Tags {"RenderType"="Opaque" "Queue"="Geometry"}
 Cull Off
 CGINCLUDE
 #include "Luming.cginc"
 #include "Grove.cginc"
 sampler2D _Bark;
 UNITY_DECLARE_TEX2DARRAY(_LM177Layers);
 sampler2D _LMBarkRough;
 sampler2D _LMSecondBarkN;
 sampler2D _LMPineBark, _LMPineBarkN, _LMPineBarkR;
 sampler2D _LMPineTwig, _LMPineTwigN, _LMPineTwigR, _LMPineAlpha;
 // Use the original OpenGL normal texture with the UV orientation of the
 // source loops. This also handles mirrored and non-uniform root transforms.
 float3 pineDetail(float3 ws,float3 n,float2 uv,float3 bump){
    float3 a=ddx(ws),b=ddy(ws);
    float2 x=ddx(uv),y=ddy(uv);
    float3 p=cross(b,n),q=cross(n,a);
    float3 t=p*x.x+q*y.x;
    float3 w=p*x.y+q*y.y;
    float scale=rsqrt(max(1.e-18,max(dot(t,t),dot(w,w))));
    float3 v=n*max(.24,bump.z)+(t*bump.x+w*bump.y)*scale;
    return v*rsqrt(max(1.e-8,dot(v,v)));
 }
 // A scalar height using metres, projected along the actual growth chart.
 // Differentiate it in the surface plane. The sign of the Jacobian handles
 // the two sides of curved twigs and the leaf reverse without flipping UVs.
 float3 plantRelief(float3 pos,float3 n,float height){
    float3 dx=ddx(pos),dy=ddy(pos);
    float3 a=cross(dy,n),b=cross(n,dx);
    float determinant=dot(a,dx);
    float3 slope=(a*ddx(height)+b*ddy(height))*sign(determinant);
    float jac=max(1.e-12,abs(determinant));
    float3 v=n-slope*min(rcp(jac),.685*rsqrt(max(1.e-24,dot(slope,slope))));
    return v*rsqrt(max(dot(v,v),1.e-20));
 }
 struct Input {
    float4 vertex:POSITION;
    float4 attrib:TEXCOORD0;
    float4 leaf:TEXCOORD1;
    half4 tint:COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
 };
 float3 moveBranch(Input v){
    float h=v.attrib.w;
    // The source mesh already includes the expanded, welded root collars.
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float3 root=unity_ObjectToWorld._m03_m13_m23;
    if(v.tint.a>.0215){
        // Shrub roots are fixed. Let tips across the same bush lag very
        // slightly while the planted mass shares the same wind field.
        float2 draft=lmWind180(lerp(root.xz,p.xz,.54),.5,_LMTest17);
        p.xz+=draft*(.019+.017*_LMWet)*(1.-.54*_LMSnow)*h*h;
        return p;
    }
    if(bankWhiteTree(root.xz)){
        float y=p.y-root.y;
        p.y+=bankHeight(y);
        if(_LMTest17<1.5)p.x+=crownWind(root)*smoothstep(1.52,4.6,y)*(.024+.047*_LMWet);
        return p;
    }
    // The ground ring flares while the original root and first fork stay fixed.
    if(v.tint.a<.0098 && h<.082){
        float2 d=p.xz-root.xz;
        float rib=sin(dot(d,float2(17.6,11.1))+root.x*.37+root.z*.63);
        float base=1.-smoothstep(.003,.079,h);
        p.xz+=d*(.104+.056*rib)*base;
    }
    p.z+=westReach(root.xz,p);
    float turn=groveSeed(root.xz)*6.28318;
    // The planted foot and first fork never drift. Local upper branches lean
    // independently with their own leaf stalks, inside the authored footprint.
    float spread=smoothstep(.23,.78,h);
    float sway=sin(turn+.51*p.y);
    p.x+=.098*spread*sway;
    p.y+=.046*spread*sin(turn+dot(p.xz-root.xz,float2(.95,.66)));
    float wave=crownWind(p)+.086*sin(_Time.y*1.74+root.x*.82+root.z*1.38);
    // Match Twigs178 at the petiole. A blade twists about its midrib and
    // sags at the margins. Chart (0,0) stays welded in both passes.
    if(_LMTest17<1.5)p.x+=wave*h*h*(.024+.047*_LMWet);
    if(v.tint.a>.0098 && v.tint.a<.014){
        float u=v.leaf.x,t=v.leaf.y;
        p.y-=u*u*(.0016+.0017*v.leaf.z+.0013*_LMWet);
        if(_LMTest17<1.5){
            float flutter=sin(_Time.y*3.39+v.leaf.z*45.3+wave);
            float flex=flutter*(.0025+.0028*abs(wave)+.0017*_LMWet)*(1.-.56*_LMSnow);
            p.x+=flex*t*(.58+.42*t);
            p.y+=flex*(.43*t+.63*u);
        }
    }
    return p;
 }
 // Shed whole leaves, never cubical chunks cut out of the tree. A mesh
 // without a blade chart keeps its leaves and falls back to vertex colour.
 bool bookCup(float seed) {return _LMSeason<.5 && seed>0. && seed<.274;}
 half4 rosette(float3 blade,float2 dx,float2 dy){
    float2 st=blade.xy*float2(.069,.197)+frac(blade.z*float2(67.41,91.7));
    half4 cup=_LM177Layers.SampleGrad(sampler_LM177Layers,float3(st,8.),dx*float2(.069,.197),dy*float2(.069,.197));
    clip(cup.a-.455);
    return cup;
 }
 void shed(float variation,float seed,float plane){
    if(_LMSeason>2.5 && variation>0.)clip(frac(variation+seed)-lerp(.69,.994,plane));
 }
 // Trilinear interpolation in the bark itself avoids a vertical texture
 // seam where a pollarded branch leaves the outer edge of the trunk.
 float barkNoise(float3 p){
    float3 q=floor(p),f=frac(p);
    f=f*f*(3.-2.*f);
    float h=dot(q,float3(1.,57.,113.));
    float4 k=h+float4(0.,1.,57.,58.);
    float4 a=frac(sin(k)*43758.5453);
    float4 b=frac(sin(k+113.)*43758.5453);
    float4 v=lerp(a,b,f.z);
    return lerp(lerp(v.x,v.y,f.x),lerp(v.z,v.w,f.x),f.y);
 }
 // A diamond is a chart, not an exact outline. Round the two shoulders
 // of simple leaves. Nine-vertex plane-tree fans retain their lobed contour.
 float4 leafChart(Input v,float3 p){
    if(v.tint.a>.014)return float4(v.leaf.xyz,0.);
    if(v.tint.a<.0098)return v.leaf;
    float side=step(abs(v.leaf.y-.45),.002)*abs(v.leaf.x);
    return float4(v.leaf.xyz,side*saturate((11.5-distance(p,_WorldSpaceCameraPos))*.2));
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
  AlphaToMask On
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #pragma multi_compile_instancing
  #pragma multi_compile_local _ LM_PLANT_179
  #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
  struct Data {
    float4 pos:SV_POSITION;
    float3 ws:TEXCOORD0;
    half4 tint:COLOR;
    half3 normal:TEXCOORD1;
    float4 growth:TEXCOORD2;
    SHADOW_COORDS(3)
    float4 leaf:TEXCOORD4;
    half4 crown:TEXCOORD5;
    float2 root:TEXCOORD6;
  };
  Data vert(Input v){
    UNITY_SETUP_INSTANCE_ID(v);
    #if defined(LM_PLANT_179)
        // Grove validates every source vertex of all seven models.
        v.tint.a=6./255.;
        v.leaf.zw=0.;
    #endif
    Data o;
    float3 root=unity_ObjectToWorld._m03_m13_m23;
    o.root=root.xz;
    float3 p=moveBranch(v);
    float h=v.attrib.w;
    float seed=groveSeed(root.xz);
    // Preserve millimetre differences on a trunk even 300 m from the origin.
    o.pos=UnityWorldToClipPos(p);o.ws=float3(p.x-root.x,p.y,p.z-root.z);
    o.tint=half4(GammaToLinearSpace(v.tint.rgb),v.tint.a);
    o.normal=UnityObjectToWorldNormal(v.attrib.xyz);
    if(bankWhiteTree(root.xz)){
        float sourceY=mul(unity_ObjectToWorld,v.vertex).y-root.y;
        o.normal.y/=bankSlope(sourceY);
        o.normal=normalize(o.normal);
    }
    if(v.tint.a<=.0215 && p.y>6.14 && westRow(root.xz)){
        float3 src=mul(unity_ObjectToWorld,v.vertex).xyz;
        float2 grad=westBend(root.xz,src).yz;
        // Inverse transpose of the actual bough warp. Its determinant
        // is 1 + grad.y, always positive, even at the innermost shoots.
        float3 objectN=o.normal;
        objectN.z/=1.+grad.y;
        objectN.y-=grad.x*objectN.z;
        o.normal=normalize(objectN);
    }
    float coverage=v.tint.a>.0215?1.:groveWeight(root.xz);
    o.growth=float4(coverage,h,seed,1.-saturate((distance(p,_WorldSpaceCameraPos)-4.)*.13));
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
    o.crown=half4(incidence,back*back,saturate(.51+.48*radial.y),v.leaf.w);
    TRANSFER_SHADOW(o);
    return o;
  }
  half4 frag(Data i):SV_Target{
    #if defined(LM_PLANT_179)
        i.tint.a=6./255.;
        i.growth.x=1.;
        i.leaf.zw=0.;
    #endif
    if(i.growth.x<.99999)clip(i.growth.x-stipple(i.pos.xy));
    float2 dCupX=ddx(i.leaf.xy),dCupY=ddy(i.leaf.xy);
    float3 stable=i.ws;
    i.ws.xz+=i.root;
    int kind=(int)(255.*i.tint.a+.5);
    half3 n=i.normal*rsqrt(max(dot(i.normal,i.normal),.0001));
    half3 light=_WorldSpaceLightPos0.xyz;
    half h=i.growth.y,seed=i.growth.z;
    if(i.leaf.w< -1.5)shed(i.leaf.z,seed,i.leaf.w< -2.5?1.:0.);
    half3 c=i.tint.rgb;
    half skyUp=.5+.5*n.y;
    half sun=saturate(.11+.89*dot(n,light));
    half3 transmission=0;
    half shadow=SHADOW_ATTENUATION(i);
    int qa=(int)(_LMTest17+.5);
    float2 checkUV=i.leaf.xy;
    half edge178=1.;
    half rough=.54;
    UNITY_BRANCH if(kind>=4){
       // These are the two authored evergreen forms. The transparency of
       // individual shoots is identical in the colour and depth programs.
       bool twig=kind>=5;
       float2 uv=i.leaf.xy;
       half3 map;
       if(twig){
           half alpha=tex2D(_LMPineAlpha,uv).r;
           half width=clamp(fwidth(alpha),.058,.64);
           edge178=(_LMQuality>.5&&_GroveMirror<.5)?
               saturate(.5+(alpha-.39)/width):step(.39,alpha);
           clip(edge178-.025);
           c*=tex2D(_LMPineTwig,uv).rgb;
           map=tex2D(_LMPineTwigN,uv).xyz*2.-1.;
           rough=tex2D(_LMPineTwigR,uv).r;
       }else if(i.leaf.z>.5){
           // The small tree's secondary bark chart comes from UV_map_01.
           c*=tex2D(_Bark,uv).rgb;
           map=tex2D(_LMSecondBarkN,uv).xyz*2.-1.;
           rough=tex2D(_LMBarkRough,uv).r;
       }else{
           c*=tex2D(_LMPineBark,uv).rgb;
           map=tex2D(_LMPineBarkN,uv).xyz*2.-1.;
           rough=tex2D(_LMPineBarkR,uv).r;
           UNITY_BRANCH if(all(abs(i.root-float2(12.362,-171.519))<.016) && i.ws.y<.834){
               // Same brush line as the reduced canopy. Open fissures show through
               // the whitewash. No additional texture reads or hidden shell.
               float3 foot=float3(stable.x,i.ws.y+.2824,stable.z);
               float waviness=.044*(barkNoise(foot*24.)-.5)+.019*map.y;
               half stripe=1.-smoothstep(.699,.745,i.ws.y+waviness);
               half ridges=dot(c,half3(.2126,.7152,.0722));
               half deposit=saturate(.39+.60*smoothstep(.009,.109,ridges)+.08*map.y);
               half3 lime=half3(.544,.562,.508)*(.931+.136*map.g+.174*ridges);
               c=lerp(c,lime,stripe*deposit);
               c*=lerp(.62,1.,smoothstep(-.028,.132,foot.y));
               rough=lerp(rough,.836,stripe*deposit);
           }
           // L35 A court
           UNITY_BRANCH if((all(abs(i.root-float2(36.137,-13.303))<.016) || all(abs(i.root-float2(22.135,-181.42))<.016)) && i.ws.y<1.14){
               float3 base179=float3(stable.x,i.ws.y+.288,stable.z);
               float lip179=.044*(barkNoise(base179*24.)-.5)+.019*map.y;
               half ridges179=dot(c,half3(.2126,.7152,.0722));
               half coat179=(1.-smoothstep(.999,1.045,i.ws.y+lip179))*
                   saturate(.39+.60*smoothstep(.009,.109,ridges179)+.08*map.y);
               c=lerp(c,half3(.544,.562,.508)*(.931+.136*map.g+.174*ridges179),coat179);
               rough=lerp(rough,.836,coat179);
           }
           if(bankWhiteTree(i.root)){
               // Follow the bark fissures under the patchy coat. All samples
               // are fixed relative to the same trunk even in motion.
               float3 local=i.ws-float3(27.559,-.162,-217.034);
               float irregular=.068*(barkNoise(local*36.)-.5);
               float edge=max(.0025,fwidth(local.y)*.69);
               half area=1.-smoothstep(.8-edge,.8+edge,local.y+irregular);
               half bark=dot(c,half3(.2126,.7152,.0722));
               half coat=area*lerp(.22,.92,smoothstep(.027,.127,bark));
               c=lerp(c,half3(.64,.647,.623),coat);
               c*=lerp(.70,1.,smoothstep(-.02,.09,local.y));
               rough+=.076*coat;
           }
       }
       if(qa!=9)n=pineDetail(stable,n,uv,map);
       half3 eye=normalize(_WorldSpaceCameraPos-i.ws);
       half facing=dot(n,eye);
       n*=facing<0.?-1.:1.;
       rough=qa==10?.5:clamp(rough-.126*_LMWet,.23,.96);
       skyUp=saturate(.46+.38*n.y+.13*h);
       half nl=dot(n,light);
       half3 bisector=eye+light;
       bisector*=rsqrt(max(.0001,dot(bisector,bisector)));
       half spec=pow(saturate(dot(n,bisector)),lerp(62.,9.,rough));
       sun=saturate(.075+.87*nl)+spec*(1.-rough)*.24;
       if(twig){
           half tint=kind==6?.48:i.leaf.z>.5?.58:.085;
           if(kind==6 && _LMSeason>1.5 && _LMSeason<2.5)tint*=1.-.86*westBank(i.root);
           c=foliage(c,seed,tint);
           c*=lerp(half3(.76,.86,.87),half3(1.09,1.06,.90),i.crown.z)*(.96+.16*seed);
           c+=half3(.007,.012,.004)*(.53+.47*h);
           // Blend grazing needles into their parent bough's irradiance.
           // Keep the open rim translucent, with cool fill in the interior.
           half openness=saturate(.37*h+.31*i.crown.z+.32*i.crown.x);
           half blade=saturate(abs(facing)*3.6)*(.84+.16*i.growth.w);
           skyUp=lerp(i.crown.z,skyUp,blade);
           sun=lerp(.18+.52*i.crown.x,sun,blade)*(.71+.37*openness);
           half scatter=saturate(-nl)*blade+.31*i.crown.y;
           transmission=half3(.35,.40,.15)*scatter*(.25+.86*openness);
           c*=.86+.21*openness;
       }
       c*=1.-.18*_LMWet;
       c=lerp(c,half3(.735,.795,.84),_LMSnow*saturate(n.y)*(.36+.57*i.crown.z));
    }else if(kind==3){
       shed(i.leaf.z,seed,i.crown.w);
       bladeEdge(i.leaf);
       half jitter=frac(i.leaf.z+seed*.67);
       half exposed=i.crown.x;
       half top=i.crown.z;
       half front=abs(dot(n,light));
       half3 eye=normalize(_WorldSpaceCameraPos-i.ws);
       half underside=step(dot(eye,n),0.);
       n*=1.-2.*underside;
       half area=.5+.5*top;
       c=leafSeason(c,seed,jitter);
       if(i.crown.w>.5)c=westLeaf(c,i.root,i.ws,seed,jitter,top);
       c*=lerp(half3(1.,1.,1.),half3(1.135,1.146,1.205),underside);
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
       if(i.crown.w>.5 && _LMSeason>1.5 && _LMSeason<2.5 && westRow(i.root))
           transmission+=half3(.47,.43,.195)*i.crown.y*(.42+.58*exposed);
       if(_LMQuality>.5){
          // Screen-filter the midrib and oblique veins before a leaf becomes
          // sub-pixel. Adjacent triangles share the same petiole and tip.
          float x=abs(i.leaf.x),y=i.leaf.y;
          float width=max(fwidth(i.leaf.x),.009);
          half fade=saturate(1.-width*2.2)*i.growth.w*step(.00001,i.leaf.z);
          float axis=1.-smoothstep(.008,.046+width*.48,x);
          float side=abs(frac(y*6.7-x*1.45)-.5);
          side=lerp(side,min(abs(y-x*.624),abs(y-x*.277))*2.9,i.crown.w);
          half veins=(1.-smoothstep(.014,.098+width*.52,side))*saturate(1.-width*6.5);
          c*=1.+fade*(.24*axis+.085*veins-.11*x+.09*(y-.5));
       }
       half veinFold=saturate(1.-abs(i.leaf.x));
       half3 fill=half3(.0075,.0145,.0052)*(.83+.17*jitter);
       c=c*half3(.902,.889,.805)*(.87+.205*pocket)+fill;
       // Spring cream clusters above the stone book. Work in metres
       // to keep the same clumps through a walk and around both faces.
       UNITY_BRANCH if(all(abs(i.root-float2(74.474,-64.169))<.058)){
           c=c*half3(1.044,1.12,.937)+half3(.005,.0078,.0007);
           if(bookCup(i.leaf.z)){
               half4 cup=rosette(i.leaf.xyz,dCupX,dCupY);
               half shade=saturate(cup.b+dot(cup.rg-.5,half2(.294,-.226)));
               half3 cream=lerp(half3(.243,.176,.046),half3(.992,.965,.864),saturate(shade*1.374-.096));
               c=cream*(.749+.301*top)*(.878+.122*front);
               transmission*=half3(1.,.848,.658);
           }
       }
       // Both faces are visible. Warm backlight is confined to the thin blade.
       c*=.968+.067*veinFold;
       transmission*=.84+.24*veinFold;
       transmission+=half3(.22,.26,.096)*saturate(-dot(n,light))*(.57+.43*top);
       rough=lerp(.54,.30,_LMWet);
       half shine=pow(saturate(dot(n,normalize(eye+light))),lerp(22.,58.,_LMWet));
       transmission+=shine*(.093+.158*_LMWet)*exposed*(.26+.74*i.growth.w);
       c*=1.-.16*_LMWet;
       skyUp=lerp(skyUp,saturate(n.y),.21);
       c=lerp(c,half3(.723,.785,.831),_LMSnow*top*(.34+.59*abs(n.y)));
    }else{
       // Real plane-tree bark on vertical world-space projections. Keep the
       // orientation stable across the trunk and blend only near the sides.
       float2 offset=float2(seed*4.59,seed*7.25);
       float2 uvX=stable.zy*float2(1.19,.89)+offset+frac(float2(i.root.y,0.)*float2(1.19,.89));
       float2 uvZ=stable.xy*float2(1.19,.89)+offset+frac(float2(i.root.x,0.)*float2(1.19,.89))+float2(.218,.477);
       half3 barkX=tex2D(_Bark,uvX).rgb;
       half3 barkZ=tex2D(_Bark,uvZ).rgb;
       // At the shoulder of a limb the smooth normal can be almost
       // perpendicular to the real triangle. Trust the projected area there.
       float3 wx=ddx(stable),wy=ddy(stable);
       float3 crossN=cross(wx,wy);
       float area=max(1.e-12,length(crossN));
       half3 face=abs(crossN/area);
       half3 w=face*lerp(abs(n),face,.39);
       w=w*w+face*face*.034;
       w/=max(.00001,w.x+w.y+w.z);
       float2 uvY=stable.xz*float2(1.02,1.12)+offset+frac(i.root*float2(1.02,1.12))+float2(.594,.242);
       half3 barkY=tex2D(_Bark,uvY).rgb;
       checkUV=w.y>max(w.x,w.z)?uvY:w.x>w.z?uvX:uvZ;
       half3 bark=barkZ*w.z+barkX*w.x+barkY*w.y;
       // XY comes from the original Blender ring. Convert to cyclic U
       // per-fragment, avoiding a stripe at atan2's +/-pi boundary.
       float along=smoothstep(.007,.043,length(i.leaf.xy))*step(i.leaf.w,-.5);
       float2 axis=float2(atan2(i.leaf.y,i.leaf.x+1.e-10)*.159154943+.5,i.leaf.z*.89);
       float2 dry=axis+offset;
       float2 gradX=ddx(dry),gradY=ddy(dry);
       gradX.x-=round(gradX.x);
       gradY.x-=round(gradY.x);
       // Reject a collapsed cylindrical chart or a seam that spans an
       // implausible arc. The test is in metres, independent of screen zoom.
       float det=abs(gradX.x*gradY.y-gradX.y*gradY.x);
       float fit=det/area;
       float2 tx=gradX*wy.x-gradY*wx.x;
       float2 ty=gradX*wy.y-gradY*wx.y;
       float2 tz=gradX*wy.z-gradY*wx.z;
       float stretch=(dot(tx,tx)+dot(ty,ty)+dot(tz,tz))/max(1.e-15,det*area);
       along*=smoothstep(.26,.61,fit)*(1.-smoothstep(3.9,6.4,fit))*(1.-smoothstep(4.9,9.6,stretch));
       bark=lerp(bark,tex2Dgrad(_Bark,dry,gradX,gradY).rgb,along);
       if(along>.5)checkUV=axis;
       half textureLight=dot(bark,half3(.33,.59,.08));
       half fissure=1.-smoothstep(.023,.058,textureLight);
       half pale=smoothstep(.088,.150,textureLight);
       half relief=clamp((textureLight-.068)*7.8,-.45,.51);
       rough=clamp(.77-relief*.19-.21*_LMWet,.42,.92);
       // P22/P23. Autumn in these two rows shows the same mottled bark
       // down to the bed. Keep the lime coat elsewhere and in other seasons.
       if(kind==1 && _LMSeason>1.5 && _LMSeason<2.5 && westRow(i.root)){
           kind=2;
           c=half3(.187,.149,.103);
       }
       if(_LMBarkReady>.5){
          half r=tex2D(_LMBarkRough,uvZ).r*w.z+tex2D(_LMBarkRough,uvX).r*w.x+tex2D(_LMBarkRough,uvY).r*w.y;
          r=lerp(r,tex2Dgrad(_LMBarkRough,dry,gradX,gradY).r,along);
          rough=lerp(kind==1?.66:.545,.92,saturate(r))-.213*_LMWet;
       }
       if(qa==10)rough=.5;
       half3 live=bark*half3(1.17,1.29,1.46);
       live=lerp(live,c*(.96+relief),.24);
       if(kind==1){
           // Existing limewash remains species-specific. Cracks reveal the
           // bark through the thin coat and the base darkens at the soil.
           half3 lime=half3(.568,.580,.526)*(.988+.31*relief);
           if(westRow(i.root))lime*=half3(.909,.893,.847);
           half coat=saturate(.986-.43*fissure-.093*pale);
           c=lerp(bark*1.18,lime,coat);
       }else{
           c=live;
           if(kind==2){
               float3 q=i.ws*float3(7.19,5.07,7.19)+seed*37.;
               if(westRow(i.root))q.y=i.ws.y*3.76+seed*37.;
               float mottled=.55*barkNoise(q)+.25*barkNoise(q*2.53)+.14*barkNoise(q*6.1)+.06*barkNoise(q*13.7);
               mottled+=.048*relief;
               float a=max(.014,min(.080,fwidth(mottled)));
               half3 plates=lerp(half3(.103,.097,.072),half3(.214,.195,.139),
                                 smoothstep(.421-a,.421+a,mottled));
               plates=lerp(plates,half3(.288,.289,.207),smoothstep(.509-a,.509+a,mottled));
               plates=lerp(plates,half3(.448,.429,.319),smoothstep(.58-a,.58+a,mottled));
               if(westRow(i.root)){
                   half3 honey=lerp(half3(.201,.144,.093),half3(.458,.378,.241),
                                     smoothstep(.352,.636,mottled+.064*seed));
                   plates=lerp(plates,honey,.61);
               }
               // New shoot bark is darker and less strongly plated.
               half mature=1.-smoothstep(.34,.79,h);
               half shoot=(1.-smoothstep(.012,.036,length(i.leaf.xy)))*smoothstep(.28,.47,h);
               half3 sapwood=half3(.071,.046,.029)*(.88+.24*seed+.29*relief);
               c=lerp(c,plates*(.935+.39*relief),(.119+.741*mature)*(1.-shoot));
               c=lerp(c,sapwood,.81*shoot);
               c*=.89+.11*mature;
           }
           c*=1.-.163*fissure;
       }
       c*=.58+.42*smoothstep(.003,.069,h);
       if(qa!=9){
           float reliefM=relief*(kind==1?.00046:.00119)*i.growth.w;
           n=plantRelief(stable,n,reliefM);
       }
       half3 eye=normalize(_WorldSpaceCameraPos-i.ws);
       half gleam=pow(saturate(dot(n,normalize(eye+light))),lerp(40.,10.,rough));
       sun=saturate(.095+.905*dot(n,light))+.19*(1.-rough)*gleam;
       skyUp=.5+.5*n.y;
       c*=1.-.25*_LMWet;
       c=lerp(c,half3(.71,.762,.804),_LMSnow*saturate(n.y)*.85);
    }
    if(qa>=11&&qa<=13)return foliageCheck(qa,n,shadow);
    if(qa==3)return half4(c,1);
    if(qa==4)return half4(rough.xxx,1);
    if(qa==5)return half4(n*.5+.5,1);
    if(qa==8){
        float2 b=floor(checkUV*8.);
        return half4(lerp(.094,.69,frac((b.x+b.y)*.5)*2.).xxx,1);
    }
    if(qa==1)c=.38;
    half3 ambient=groveSky(skyUp);
    c*=ambient+_LightColor0.rgb*(sun*(.10+.90*shadow)+transmission*shadow);
    return half4(aerial(c,i.ws),edge178);
  }
  ENDCG
 }
 // Perspective camera depth matches colour exactly. The near, solid trees
 // cast their own sun shadows including the openings between branches.
 Pass {
  Tags {"LightMode"="ShadowCaster"}
  ZWrite On ColorMask 0
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vdepth
  #pragma fragment fdepth
  #pragma multi_compile_instancing
  #pragma multi_compile_local _ LM_PLANT_179
  #pragma multi_compile_shadowcaster
  struct DepthOutput {float4 pos:SV_POSITION;float4 state:TEXCOORD0;float4 blade:TEXCOORD1;};
  DepthOutput vdepth(Input v){
    UNITY_SETUP_INSTANCE_ID(v);
    #if defined(LM_PLANT_179)
        // Grove validates every source vertex of all seven models.
        v.tint.a=6./255.;
        v.leaf.zw=0.;
    #endif
    DepthOutput o;
    float2 root=unity_ObjectToWorld._m03_m23;
    float3 p=moveBranch(v);
    o.pos=UnityWorldToClipPos(p);o.blade=leafChart(v,p);
    float coverage=v.tint.a>.0215?1.:groveWeight(root);
    if(abs(UNITY_MATRIX_P._m33)>.5){
        coverage=groveShadowWeight(root);
        o.pos=UnityApplyLinearShadowBias(o.pos);
    }
    bool leaf=v.tint.a>.0098&&v.tint.a<.014;
    bool stalk=v.leaf.w< -1.5;
    float plane=leaf?v.leaf.w:(stalk&&v.leaf.w< -2.5?1.:0.);
    bool floral=leaf && bookCup(v.leaf.z) && all(abs(root-float2(74.474,-64.169))<.058);
    o.state=float4(coverage,(leaf||stalk)?v.leaf.z:0.,groveSeed(root),floral?-2.:v.tint.a>.01765?-1.:plane);
    return o;
  }
  half4 fdepth(DepthOutput i):SV_Target{
    #if defined(LM_PLANT_179)
        // Keep state.x including the orthographic shadow path.
        i.state.yw=float2(0.,-1.);
        i.blade.zw=0.;
    #endif
    if(i.state.x<.99999)clip(i.state.x-stipple(i.pos.xy));
    float2 dx=ddx(i.blade.xy),dy=ddy(i.blade.xy);
    UNITY_BRANCH if(i.state.w< -1.5)rosette(i.blade.xyz,dx,dy);
    else if(i.state.w<-.5)clip(tex2Dgrad(_LMPineAlpha,i.blade.xy,dx,dy).r-.39);
    shed(i.state.y,i.state.z,max(0.,i.state.w));
    bladeEdge(i.blade);
    return 0;
  }
  ENDCG
 }
}
}
