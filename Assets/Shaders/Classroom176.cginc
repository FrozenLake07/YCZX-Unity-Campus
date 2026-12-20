// Printed inks use a second interpretation of the vertex colour on these faces.
// Explicit footprints keep small print stable from the rear row. Six texels of
// gutter are reserved at export, with larger insets at coarser mip levels.
UNITY_DECLARE_TEX2D_NOSAMPLER(_LMStudy);
bool lmIsPrint(float k) {
    return (k>203.5 && k<207.5) || (k>215.5 && k<218.5);
}
half3 lmStudyPage(int k,float3 tint,float3 p) {
    float id=floor(tint.z*255.+.5);
    float2 q=tint.xy;
    if(k==204 && id>1.5){
        // The two moving boards share a single mesh. Distinguish them by the
        // room's centreline: the rail stops just before the two panels meet.
        float middle=p.z>20.?43.673:((p.x> -18.116 && p.x<15.116)?1.673:-1.673);
        id=p.z>middle?2.:3.;
    }
    float2 wh=k==204?float2(1024.,768.):k==206?float2(2048.,768.):float2(512.,640.);
    float2 origin=float2(id*wh.x,k==204?2560.:k==206?3328.:k==205?1920.:(k-216)*640.);
    // Class calendars occupy the right half of the rear-board strip.
    if(k==207){
        wh=float2(512.,768.);
        origin=float2(2048.+id*512.,3328.);
    }
    float2 derivX=ddx(q)*(wh-12.);
    float2 derivY=ddy(q)*(wh-12.);
    float2 margin=min(.23*wh,max(6.,abs(derivX)+abs(derivY)));
    float2 cell=clamp(6.+q*(wh-12.),margin,wh-margin);
    float2 pos=(float2(origin.x,4096.-origin.y-wh.y)+cell)/4096.;
    return _LMStudy.SampleGrad(sampler_Grass,pos,derivX/4096.,derivY/4096.).rgb;
}
half lmInkGrain(float2 uv){
    return LM_WRAP(_Chips,uv*2.19).r-.508;
}
void lmStudyMaterial(int k,float3 p,float2 uv,half3 n,half3 v,half3 l,
             inout half3 colour,inout half rough,inout half2 slope,inout half reflectivity,
             inout half3 added) {
    half grain=lmInkGrain(uv);
    half mottled=LM_WRAP(_Plaster,uv*.571).g-.37;
    half2 ripple=LM_WRAP(_PlasterNormal,uv*.939).rg-.5;
    reflectivity=.039;
    if(lmIsPrint(k)){
        half3 page=lmStudyPage(k,colour,p);
        bool board=k==204 || k==206;
        rough=board?.705:k==217?.48:.795;
        half fibre=grain*(board?.36:.132);
        colour=page*(.982+fibre+mottled*(board?.31:.109));
        if(board){
            float floorY=p.y-(p.z>20.?1.9:0.);
            float height=frac((floorY+.02)/3.8)*3.8;
            half dust=1.-smoothstep(1.036,1.139,height);
            colour+=half3(.013,.014,.011)*dust;
            rough=clamp(rough+.15*grain+.12*mottled,.56,.88);
        }
        slope=ripple*(board?.11:.056);
        return;
    }
    if(k==201){ // Smooth glazed dado and white enamel
        rough=clamp(.31+.11*grain+.19*mottled,.23,.42);
        colour*=.99+.086*mottled+.046*grain;
        slope=ripple*.086;
    }else if(k==202 || k==222){
        half lacquer=k==202?.385:.285;
        rough=clamp(lacquer+.17*grain+.11*mottled,.21,.57);
        slope=ripple*.083;
        reflectivity=k==202?.053:.154;
        colour*=.988+.097*grain+.083*mottled;
    }else if(k==203){
        // Blue roll shade. Simulate diffuse skylight through a woven fabric.
        // Attenuate the transmission from outside, and after the sun sets.
        float2 thread=uv*float2(326.,512.);
        float px=max(fwidth(thread.x),fwidth(thread.y));
        float weave=cos(6.2832*thread.x)*sin(6.2832*thread.y)*(1.-smoothstep(.115,.6,px));
        colour*=.984+.072*weave+.084*grain+.224*mottled;
        rough=.816;
        slope=ripple*.191;
        float side=p.z>20.?1.:((p.x> -18.116 && p.x<15.116)?1.:-1.);
        float inside=smoothstep(-.33,.63,-side*n.z);
        half sun=.79+.54*saturate(side*l.z);
        half gather=1.-smoothstep(.04,.21,abs(frac(uv.y/3.8)-.65));
        added+=colour*half3(.94,1.07,1.105)*inside*(.478+.28*sun-.12*gather)*(1.-_LMNight)*lerp(1.,.61,_LMCloud);
    }else if(k==208){
        rough=.493;
        slope=ripple*.19;
        colour*=1.+grain*.21+mottled*.31;
        // Thin leaves receive light on both faces. Vary the grazing return
        // along each blade so a clump seen against the sun keeps its greens.
        half sunlit=abs(dot(l,n));
        colour*=half3(1.12,1.184,1.16);
        added+=colour*half3(.401,.602,.273)*(.74+.26*sunlit)*(1.-.964*_LMNight);
        added+=half3(.024,.047,.009)*pow(saturate(-dot(v,l)),2.7)*(1.-_LMNight);
    }else if(k==209){
        colour*=.99+.23*mottled+.071*grain;
        rough=.78+.12*grain;
        slope=ripple*.33;
    }else if(k==219){
        float px=max(.00001,fwidth(p.y));
        colour*=.979+grain*.11-.076*(1.-abs(n.y))*sin(4950.*p.y)*(1.-smoothstep(.00043,.00137,px));
        slope=ripple*.136;rough=.82;
    }else if(k==220){
        float2 thread=uv*float2(710.,663.);
        float ease=1.-smoothstep(.15,.84,max(fwidth(thread.x),fwidth(thread.y)));
        float weave=sin(6.2832*thread.x)*sin(6.2832*thread.y)*ease;
        colour*=1.+grain*.307+.149*weave;
        slope=ripple*.31;rough=.77;
    }else if(k==221 || k==223 || k==224 || k==225){
        rough=(k==221?.319:k==223?.478:.677)+.102*grain;
        colour*=.988+grain*.13+.118*mottled;
        slope=ripple*(k==221?.084:.15);
    }
}
// Lit parts of overhead rectangular panels seen in a slightly polished desktop.
// A soft secondary highlight is reserved for the window side of the aisle.
half3 lmStudyLight(float3 p,half3 n,half3 v,half3 micro,half3 pigment,int k,
                   float side,float depth,float row,float height,half cloud) {
    half day=(1.-_LMNight)*(1.-.35*cloud);
    half nearWindow=smoothstep(-2.14,5.713,depth);
    half doorSide=(1.-smoothstep(-2.4,.814,depth));
    half sideLight=.75+.25*n.z*side;
    half bounce=.127+.16*nearWindow+.028*doorSide;
    half3 skyBounce=half3(.917,.974,1.085)*bounce*day*sideLight;
    half whiteWall=.092+.086*saturate(n.y)+.055*max(-n.y,.0);
    half gradient=.52+.48*smoothstep(.01,1.3,height);
    half3 indirect=pigment*(skyBounce+whiteWall*half3(1.,.988,.966)*gradient*lerp(1.,.39,_LMNight));
    half3 wr=reflect(-v,micro);
    float invY=1./max(.055,wr.y);
    float2 at=p.xz+wr.xz*((3.104-height)*invY);
    float2 span=abs(frac((at-float2(.263,row))*float2(.341,.377)+float2(.425,.37))-.5);
    half panels=(1.-smoothstep(.051,.206,span.y))*(1.-smoothstep(.154,.34,span.x));
    half panelSpec=panels*smoothstep(.25,.72,wr.y);
    if(k==202 || k==201 || k==16 || k==221 || k==223){
        half gloss=k==16?.037:k==221?.065:.021;
        half fres=pow(1.-saturate(dot(micro,v)),3.);
        indirect+=half3(.95,.987,1.)*gloss*(panelSpec+.27*fres)*(.91+.09*day);
        if(k==16)indirect+=half3(.017,.024,.018)*nearWindow*fres*day;
    }
    if(k==204||k==206){
        // Low-angle grazing daylight on the rubbed enamel, keeping ink contrast.
        half shine=saturate(side*wr.z)*nearWindow;
        indirect+=half3(.007,.009,.011)*shine*shine*day;
    }
    return indirect;
}


// A neutral dielectric coating on injection-moulded desks. Area hints in the
// visible reference keep the panel streak narrow and soft on the rolled edge.
void lmResin(float3 p,float2 uv,half3 n,half3 v,inout half3 b,
    inout half rough,inout half2 slope,inout float spec,inout float gloss,
    inout half reflectivity,bool top,bool seat){
    float2 mm=uv*float2(6.35,6.1)+float2(-.073,.64)*p.y;
    half grain=LM_WRAP(_Chips,mm).r-.508;
    half smear=LM_ROUGH(5,uv*1.68).r-.482;
    half hairs=LM_ROUGH(8,uv*float2(.86,1.9)).r-.519;
    half2 micro=LM_WRAP(_PlasterNormal,mm*.817).rg-.5;
    half2 draw=LM_WRAP(_PlasterNormal,mul(float2x2(.917,.397,-.397,.917),uv)*float2(.93,2.41)).rg-.5;
    float px=max(length(ddx(uv)),length(ddy(uv)));
    half nearDetail=1.-smoothstep(.00043,.0022,px);
    // Pencil marks polished out by use change the width of the reflection.
    half rub=clamp(.161*hairs+.118*smear+.09*grain,-.097,.121);
    spec=top?.136:.083;gloss=top?89.:46.;
    reflectivity=top?.0392:.037;
    slope=micro*(top?.183:.119)+draw*(top?.054:.067);
    rough=clamp((top?.284:seat?.376:.438)+rub,.217,.591);
    b*=1.+.133*hairs+.091*grain+.117*smear;
    b*=top?.905+.095*saturate(n.y):seat?.897+.089*saturate(n.y):.866;
    if(top){
        float2 mark=mul(float2x2(.799,.601,-.601,.799),uv)*float2(.947,31.);
        half scuff=LM_ROUGH(8,mark).r;
        half trace=smoothstep(.67,.786,scuff)*nearDetail;
        rough+=.052*trace;
        b+=half3(.011,.012,.009)*trace;
    }
}
half3 lmResinLights(float3 p,float h,float across,float row,float side,half3 n,half3 v,
                    half rough,half win,half windowLight,bool seat) {
    float3 r=reflect(-v,n);
    // Four columns of real 1144x266 panels centred on the bay, three rows in depth.
    // Work in a local plan so the bright return ends at the partition.
    float size=8.866667,origin=-37.5;
    float2 lines=float2(1.2502,2.9526);
    if(p.x>=-18.12){
        bool outer=p.x>15.12;
        if(row>20.){
            size=outer?8.19575:8.29225;
            origin=outer?31.780624:-5.638625;
            lines=outer?float2(1.3082,2.8621):float2(1.1946,2.7851);
        }else{
            size=outer?9.866667:8.15;
            origin=outer?36.:-5.575;
            lines=outer?float2(1.3912,3.2856):float2(1.1492,2.714);
        }
    }
    float x=(frac((p.x-origin)/size+.5)-.5)*size;
    float ray=(3.112-h)/max(r.y,.1);
    float2 source=float2(x,across)+ray*float2(r.x,side*r.z);
    float2 u=abs(abs(source.x)-lines);
    float minor=min(u.x,u.y);
    float major=min(abs(source.y-1.658),min(abs(source.y+.9659),abs(source.y-4.2956)));
    half tilt=1.-saturate(dot(n,v));
    half blur=rough*rough*(1.+.117*ray);
    float2 delta=max(float2(0.,0.),float2(minor-.384,major-.063));
    float2 range=float2(.215,.145)+blur*float2(2.6,2.53);
    float2 scaled=delta/range;
    half lamp=exp2(-2.75*dot(scaled,scaled))*smoothstep(.14,.37,r.y);
    half day=(1.-_LMNight)*(1.-.46*_LMCloud);
    half fres=pow(tilt,4.);
    // The wall of high windows only contributes when the reflected ray meets
    // a pane of this room. Shadows in the tray must remain visibly deeper.
    float lateral=x+(5.795-across)*r.x/max(.076,side*r.z);
    half opening=1.-smoothstep(size*.42,size*.55,abs(lateral));
    half frame=.65+.35*smoothstep(.012,.24,abs(frac(lateral*.747+.06)-.5));
    half shine=day*opening*win*frame*(.074+.233*fres)*(.51+.49*windowLight);
    half roll=smoothstep(.059,.29,1.-abs(n.y));
    half gloss=saturate((.558-rough)*3.1);
    half pool=lamp*(.207+roll*.216+.318*fres)*(.859+.141*_LMLit);
    half edge=pow(1.-saturate(dot(v,n)),3.)*(.042+.117*windowLight*day);
    // The rounded mould line mirrors the bright ceiling over a narrow angle.
    half rim=roll*smoothstep(.03,.56,n.y)*smoothstep(.015,.36,r.y);
    edge+=rim*(.036+.128*fres+.052*windowLight*day);
    return (pool*half3(.994,.99,.955)+shine*half3(.879,.954,1.)+edge)*
         (.68+.32*gloss)*(seat?.57:1.);
}

