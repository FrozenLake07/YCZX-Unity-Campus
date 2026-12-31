// The two source projections are perpendicular. Each uses the existing uv and
// a byte slot in COLOR.b. Legacy Atlas entries use blue values of at least 185.
sampler2D _LM177PlantColour;
sampler2D _LM177PlantFrame;
bool hasBotanical(VOut i,int id){
   return id>=6 && id<=15 && i.tint.b<.251;
}
float2 botanicalUV(VOut i){
   float slot=floor(i.tint.b*255.+.5);
   float row=floor(slot*.125);
   return (float2(slot-8.*row,row)+frac(4.*i.uv.xy))*.125;
}
half4 botanicalPanel(VOut i,int id){
   half4 c=tex2D(_LM177PlantColour,botanicalUV(i));
   float2 frame=abs(frac(4.*i.uv.xy)-.5);
   c.a*=1.-smoothstep(.451,.479,max(frame.x,frame.y));
   half seed=i.paramsTree.y;
   // Petal dormancy also affects shadows. Keep the underlying stems and evergreen foliage.
   if(id==11||id==15){
       half vivid=smoothstep(.018,.124,c.r-c.g*(id==15?1.13:1.26));
       half live=_LMSeason<.5?1.:_LMSeason<1.5?(id==15?.97:.42):_LMSeason<2.5?(id==15?.44:.22):0.;
       if(seed>live||live==0.)c.a*=1.-vivid;
   }
   return c;
}
// Reconstruct each quad's own horizontal tangent. Normal texels are in that view's
// plane (X, Z). Openness comes from the individual leaf mesh in the master.
half3 botanicalNormal(VOut i,half2 rg,int species){
   float3 ds=ddx(i.ws),dt=ddy(i.ws);
   float2 a=ddx(i.uv.xy),b=ddy(i.uv.xy);
   float3 t=(ds*b.y-dt*a.y)*sign(a.x*b.y-a.y*b.x);
   t*=rsqrt(max(dot(t,t),1.e-28));
   float3 f=cross(float3(0.,1.,0.),t);
   f*=rsqrt(max(1.e-12,dot(f,f)));
   // Remove the abrupt front/back normal flip at grazing angles.
   float3 view=_WorldSpaceCameraPos-i.ws;
   f*=clamp(dot(f,view)*rsqrt(max(.0001,dot(view,view)))*2.45,-1.,1.);
   half2 m=rg*2.-1.;
   half z=sqrt(saturate(1.-dot(m,m)));
   half3 v=t*m.x+half3(0,m.y,0)+f*z;
   half3 nn=v*.81+half3(0,.34,0)+f*.051;
   bool trimTop179=(species==6||species==7)&&i.tint.b>.15;
   if((species==13 || trimTop179) && i.tint.b>.15){
       // Top bake stores local +X and +Y. Reconstruct world +Y with
       // the original planting azimuth rather than facing the camera.
       float3 side179=float3(-t.z,0.,t.x);
       nn=t*m.x+side179*m.y+float3(0.,.411+z,0.);
   }
   if(trimTop179){
       float2 q=frac(4.*i.uv.xy)-.5;
       half3 crosswise179=half3(-t.z,0.,t.x);
       nn+=t*(1.8*q.x)+crosswise179*(1.8*q.y);
   }else if(species==6 || species==7){
       // The three projections share a centre. Retain their measured normals
       // but turn the outer leaves away from the central stem on either flank.
       half2 radius=frac(4.*i.uv.xy)-half2(.5,.53);
       half shell=saturate(1.-3.7*dot(radius,radius));
       nn+=t*(1.52*radius.x)+half3(0,1.19*radius.y,0);
       nn-=f*((1.-shell)*.37*z);
   }
   return nn*rsqrt(max(.003,dot(nn,nn)));
}
half4 botanicalLight(VOut i,int id,half3 c,half shadow,int qa){
   half3 frame=tex2D(_LM177PlantFrame,botanicalUV(i)).rgb;
   half3 n=botanicalNormal(i,frame.rg,id);
   if(qa>=11&&qa<=13)return foliageCheck(qa,n,shadow);
   half seed=i.paramsTree.y;
   half h=saturate(i.paramsTree.z);
   bool soilCard179=id==13 && i.tint.b>.15;
   if(soilCard179)h=.133+.434*frame.b;
   bool bush=id==6||id==7;
   if(bush && i.tint.b>.15){
       float2 pos179=frac(4.*i.uv.xy)-.5;
       h=saturate(.804-1.372*dot(pos179,pos179)+.168*(frame.b-.7));
   }
   bool stand=id==14;
   half petal=id==11?smoothstep(.022,.125,c.r-c.g*1.16):id==15?smoothstep(.015,.070,c.r-c.g*1.08):0.;
   half raw=dot(c,half3(.24,.67,.09));
   half chlorophyll=saturate((c.g-c.r*.78)*14.)*(1.-petal);
   // The old tint gives each planting a stable pigment through all weather.
   half pigment=.865+.164*seed;
   half3 rgb=c*half3(pigment,.91+.13*i.tint.g,pigment+.042);
   // Use the actual height of the clump. Young growth sees more light
   // than the interior. Retain the existing hue and opacity of petals.
   if(bush || stand || id==12){
       half tip=smoothstep(.081,.734,h);
       half warm=(tip*.34+1.13*(seed-.5)-.11)*chlorophyll;
       rgb*=(1.+half3(.173,.035,-.143)*warm)*lerp(stand?.894:.839,1.046,tip);
   }
   if(bush){
       // Species 6 uses the green leaf plates, 7 the red leaf plates.
       // Vary the age of each flush using openness from the original mesh.
       half clump179=saturate(.57*frame.b+.34*h+.28*seed-.153);
       half3 mature=id==6?half3(.689,.824,.855):half3(.712,.914,1.087);
       half3 tender=id==6?half3(1.136,1.053,.874):half3(1.111,1.196,.874);
       rgb*=lerp(mature,tender,clump179);
       // Low branches and the shaded interior stay visible through the
       // upper projection rather than ending at a dark clipped centre.
       rgb*=.921+.165*seed+.086*frame.b;
   }
   if(id==15 && i.ws.x>19.18 && i.ws.x<22.5 && i.ws.z>-203.1 && i.ws.z< -189.83 && _LMSeason<.5){
       float2 spray=frac(4.*i.uv.xy)*1.136+seed*float2(1.49,2.379);
       half4 cup=UNITY_SAMPLE_TEX2DARRAY(_LM177Layers,float3(spray,8.));
       half shade=saturate(cup.b+dot(cup.rg-.5,half2(.294,-.226)));
       half3 yellow=lerp(half3(.317,.093,.003),half3(.992,.767,.031),saturate(c.g*.78+.313*seed+.64*shade));
       rgb=lerp(rgb,yellow,petal*(.47+cup.a*.462));
   }
   if((bush||id==12) && i.ws.x>18.67 && i.ws.x<20.38 && i.ws.z>-175.95 && i.ws.z< -170.45){
       if(bush){
           half tender=saturate(h*.88+.276+.29*seed)*(_LMSeason<1.5?1.:.63);
           rgb=lerp(rgb,rgb*half3(1.92,1.461,.58)+half3(.0339,.0396,.0006),tender);
       }else{
           rgb=rgb*half3(.612,.758,.55)+half3(.003,.005,.0017);
       }
   }
   if(id==11){
       half3 rose=lerp(rgb,half3(.96,.302,.39)*(.25+1.24*raw),.64*smoothstep(.19,.53,seed));
       rose=lerp(rose,half3(.95,.732,.675)*(.25+1.72*raw),.89*smoothstep(.84,.99,seed));
       rgb=lerp(rgb,rose,petal);
   }
   if(id==13){
       // Diffuse shelter at each root. The two blade forms are sun grass
       // and a cooler woodland grass. Do not expose crossed, lit crests
       // over the much darker ground, especially in spring and after rain.
       half slot179=round(i.tint.b*255.);
       half wood179=step(.5,abs(slot179-(soilCard179?46.:21.)));
       half3 blade179=lerp(half3(.835,.885,.691),half3(.712,.797,.821),wood179);
       half mature179=smoothstep(.08,.844,h);
       half fleck179=saturate(.17+.74*seed+.45*(frame.b-.75));
       half3 living179=lerp(half3(1.05,.91,.799),half3(.794,.969,1.20),fleck179);
       rgb*=blade179*living179*(.491+.536*mature179);
       rgb*=.87+.194*frame.b;
   }
   if(id==12){
       // Arching mondo, narrow grass and fern fronds use different tip
       // colours. The pigment and forked leaf shape come from the source.
       half s179=round(i.tint.b*255.);
       bool mondo179=s179==0.||s179==39.;
       bool fern179=s179==24.||s179==30.||s179==31.||s179==49.||s179==55.||s179==56.;
       half3 hue179=mondo179?half3(.706,.879,1.067):fern179?half3(.804,.951,.923):half3(.901,.946,.939);
       rgb*=lerp(1.,hue179*(.677+.395*smoothstep(.03,.72,h)),chlorophyll);
   }
   half growth=bush?.116:(stand?.83:id==13?.57:.414);
   if(id==12&&_LMSeason>1.5)growth*=1.-.77*westBank(i.ws.xz);
   rgb=foliage(rgb,seed,growth*chlorophyll);
   if(_LMSeason>2.5&&!bush)rgb=lerp(rgb,half3(.984,.786,.568)*raw,.34*chlorophyll);
   half openLeaf=.57+.43*frame.b;
   half basal=lerp(.62,1.,smoothstep(.0,.57,h));
   half moist=saturate(_LMWet*(.7+.3*frame.b));
   rgb=rgb*openLeaf*basal*(1.-.105*moist);
   half rough=clamp(.63-.18*chlorophyll+.13*petal+.087*(1.-frame.b)-.146*moist,.26,.79);
   if(_LMSnow>.01){
      half frost=smoothstep(.26,.83,h)*saturate(n.y*.88+.25)*_LMSnow;
      rgb=lerp(rgb,half3(.694,.756,.812),frost);
      rough=lerp(rough,.82,frost);
   }
   if(qa==3)return half4(rgb,1.);
   if(qa==4)return half4(rough.xxx,1.);
   if(qa==5)return half4(n*.5+.5,1.);
   if(qa==8){
       float2 q=floor(botanicalUV(i)*64.);
       return half4(lerp(.094,.69,frac((q.x+q.y)*.5)*2.).xxx,1);
   }
   if(qa==1)rgb=.38;
   half3 l=_WorldSpaceLightPos0.xyz;
   half3 v=normalize(_WorldSpaceCameraPos-i.ws);
   half dp=dot(n,l);
   half wrap=saturate(.32+.68*dp);
   half through=pow(saturate(-dot(l,v)),4.)*saturate(.73-.53*dp);
   half3 midway=l+v;midway*=rsqrt(max(.0001,dot(midway,midway)));
   half wax=pow(saturate(dot(n,midway)),lerp(88.,13.,rough))*(.026+.048*moist);
   half3 diffuse=groveSky(.54*h+.46*saturate(n.y*.67+.37));
   // Sheltered leaves keep cool sky fill. The upper, open leaf layer
   // admits more transmitted light and carries the visible wax highlight.
   half escape=saturate(.68*frame.b+.32*h);
   half envelope=bush?.73+.36*escape:1.;
   half3 sun=_LightColor0.rgb*(.14+.86*shadow);
   diffuse=diffuse*envelope+sun*(.126+.578*wrap)*envelope;
   half3 beam=_LightColor0.rgb*shadow;
   diffuse+=beam*through*lerp(.106,.37,chlorophyll)*(.51+.64*escape);
   half3 col=rgb*diffuse+beam*(wax*openLeaf*wrap*escape);
   return half4(aerial(col,i.ws),1.);
}
