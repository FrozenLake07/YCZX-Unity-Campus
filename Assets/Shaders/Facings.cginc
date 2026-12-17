// World scale, in metres. The depth gate prevents the front elevation from
// darkening an interior room or a second surface behind the street facade.
Texture2D _LMEdges;
float _LMEdgesReady;
half3 edgeAtlas(float3 p,float3 n,float distanceToEye){
    if(_LMEdgesReady<.5 || _LMQuality<.5 || abs(p.x)>63.84)return 0;
    int j=-1;
    float2 coords=0;
    float depth=0,span=0;
    if(n.y>.67 && p.y<1.07 && p.y> -1.91 && p.z> -133.8 && p.z<57.77){
        depth=1.09-p.y;span=3.;
        coords=float2((p.x+64.)/128.,(2304.+(p.z+134.)*8.)/3840.);
    }else if(abs(n.z)>.71 && p.y>-.98 && p.y<22.72){
        if(n.z<0){
            if(p.z> -10 && p.z< -1.45){j=0;depth=p.z+10.;span=8.55;}
            if(p.z>32 && p.z<40.55){j=2;depth=p.z-32.;span=8.55;}
            if(p.z> -68 && p.z< -53.5){j=4;depth=p.z+68.;span=14.5;}
        }else{
            if(p.z>1.45 && p.z<10){j=1;depth=10.-p.z;span=8.55;}
            if(p.z>43.45 && p.z<52){j=3;depth=52.-p.z;span=8.55;}
            if(p.z> -47.5 && p.z< -35){j=5;depth=-35.-p.z;span=12.5;}
        }
        if(j<0)return 0;
        coords=float2((p.x+64.)/128.,(384.*j+(p.y+1.)*16.)/3840.);
    }else return 0;
    float mip=clamp(log2(max(1.,distanceToEye*.013)),0.,1.8);
    half4 data=_LMEdges.SampleLevel(lm_linear_clamp_sampler,coords,mip);
    float same=1.-smoothstep(.041,.175,abs(data.r*span-depth));
    return data.gba*same;
}
float valueNoise(float2 u){
    float2 k=floor(u),a=frac(u);a=a*a*(3.-2.*a);
    return lerp(lerp(speckle(k),speckle(k+float2(1,0)),a.x),
                lerp(speckle(k+float2(0,1)),speckle(k+1.),a.x),a.y);
}
// Coverage of a strip in metres, including sub-pixel joints at grazing angles.
float2 lmBand(float2 position,float2 halfWidth,float2 footprint){
    return min(saturate((halfWidth+.5*footprint-abs(position))/footprint),2.*halfWidth/footprint);
}
// One coverage and a signed normal for each axis. The left and right bevels
// point into the joint, cancelling when the footprint covers both of them.
float2 lmJoint(float2 uv,float2 pitch,float2 halfWidth,out float2 bevel){
    float2 px=max(fwidth(uv),.00005);
    float2 q=(frac(uv/pitch+.5)-.5)*pitch;
    float2 visible=1.-smoothstep(.36,.92,px/pitch);
    float2 strip=halfWidth*.57,centre=halfWidth+strip;
    bevel=(lmBand(q+centre,strip,px)-lmBand(q-centre,strip,px))*visible;
    return lerp(2.*halfWidth/pitch,lmBand(q,halfWidth,px),visible);
}
bool lmColour(half3 pigment,float3 srgb8){
    return all(abs(pigment-GammaToLinearSpace(srgb8/255.))<.001);
}
bool lmTileWall(int k,half3 pigment){
    // The warm colour family also includes stair paint, roof tiles and plaster.
    return k==19 || (k==9 && (lmColour(pigment,float3(227.,212.,179.)) ||
          lmColour(pigment,float3(235.,222.,193.)) || lmColour(pigment,float3(228.,212.,177.)) ||
          lmColour(pigment,float3(224.,211.,184.)) || lmColour(pigment,float3(207.,204.,192.))));
}
float2 lmFacingPitch(int k,half3 pigment){
    // Vertical trims and the short bricks along the bridge are separate slots.
    bool rotated=k==19 && (lmColour(pigment,float3(191.,175.,156.)) ||
                            lmColour(pigment,float3(165.,154.,137.)));
    float2 pitch=k==19?1./float2(4.5045,16.949):1./float2(4.3,10.99);
    return rotated?pitch.yx:pitch;
}
// Teaching courtyard only. Dimensions are from the existing amber meshes.
// P56 shows 20 alternating pairs on each side of the exposed grey field.
static const float2 lmCourtOrigin=float2(.065,19.879);
static const float2 lmCourtPeriod=float2(3.604,4.320);
static const float2 lmCourtBand=float2(.310,.352);
bool lmInlay(float3 p,half3 base){
    // 213 caps are at 4.0 mm, the four raised caps are at 5.4 mm.
    bool flatPad=abs(p.x)<54.31 && p.z>6.73 && p.z<33.03 && p.y>.0036 && p.y<.0058;
    bool apron=p.x>57.54 && p.x<65.116 && p.z>-1.91 && p.z<33.022 && p.y>-.309 && p.y<.005;
    float2 off=(frac((p.xz-lmCourtOrigin)/lmCourtPeriod+.5)-.5)*lmCourtPeriod;
    return (flatPad || (apron && max(abs(off.x),abs(off.y))<.1761)) &&
           lmColour(base,float3(55.,43.,36.));
}
float2 lmInlayUV(float2 metres){
    float2 offset=(frac((metres-lmCourtOrigin)/lmCourtPeriod+.5)-.5)*lmCourtPeriod;
    return offset/.352+.5;
}
half2 lmCourtSlope(half2 encoded){
    half2 xy=encoded*2.-1.;
    return xy*rsqrt(max(.04,1.-dot(xy,xy)));
}
void lmCourtCrossCuts(float3 p,inout half3 paint,inout half rough,inout half2 slope){
    // Surveyed courtyard ribbons and their graded eastern extension. The amber
    // strips between the sports halls belong to a different pattern.
    float2 px=max(fwidth(p.xz),.00005);
    bool apron=p.x>=54.301 && p.x<65.114 && p.z>-5.476 && p.z<=36.401 && p.y>-.309 && p.y<.005;
    if(!apron && (p.y<.00175 || p.y>.00325 || abs(p.x)>60. || p.z<5.6 || p.z>36.4))return;
    float2 q=(p.xz-lmCourtOrigin)/lmCourtPeriod;
    float2 along=frac(q)-.5;
    float2 pitch=lmCourtPeriod*.134;
    // Six internal joints per span. The end pieces finish against the caps.
    float2 offset=(frac(along/.134)-.5)*pitch;
    float2 keep=1.-smoothstep(.39,.438,abs(along));
    float2 halfWidth=float2(.002,.002);
    float2 bevel=lmBand(offset+.0031,halfWidth*.55,px)-lmBand(offset-.0031,halfWidth*.55,px);
    bool horizontal=apron?(abs(along.y)>abs(along.x)):(p.y<.0025);
    float2 axis=horizontal?float2(1.,0.):float2(0.,1.);
    half cut=dot(lmBand(offset,halfWidth,px)*keep,axis);
    paint*=1.-.591*cut;
    slope+=axis*keep*bevel*.176;
    rough=lerp(rough,.754,cut);
}
// Existing surveyed grid, including its inlay orientation and origin.
// Colour and normal samples must cross mesh and material boundaries in phase.
float2 lmPavingUV(float2 q,int k){
    if(k==20)return (q-float2(-.15,-108.917154))/float2(3.9,3.956);
    if(k==21)return (q-lmCourtOrigin)/lmCourtPeriod;
    if(k==22)return (q-float2(73.521821,-167.822179))/3.5562857;
    if(k==23)return q/1.389;
    if(k==24)return (q-float2(66.91,-217.541))/2.208;
    return q/6.713;
}
half3 lmPavingColour(float2 q,int k){
    half3 value=0.;
    UNITY_BRANCH if(k==20)value=LM_WRAP(_Plaza,q).rgb;
    else if(k==22)value=LM_WRAP(_Pin,q).rgb;
    else if(k==23)value=LM_WRAP(_Amber,q).rgb;
    else if(k==24)value=LM_WRAP(_Lakeside,q).rgb;
    else value=LM_WRAP(_Cement,q).rgb;
    return value;
}
void lmPaving(float2 metres,int k,half quality,out half3 paint,out half rough,out half2 slope){
    float2 tile=lmPavingUV(metres,k);
    paint=lmPavingColour(tile,k);
    if(k==26)paint*=half3(.834,.858,.853);
    if(k==27)paint*=half3(1.652,1.784,1.832);
    if(k==28)paint*=half3(1.695,1.841,1.832);
    half chips=LM_WRAP(_Chips,metres*.762).r-.508;
    half paste=LM_WRAP(_Plaster,metres*.5).g-.368;
    half cast=LM_WRAP(_MortarRough,metres*.5).r-.768;
    half grit=LM_WRAP(_PlasterRough,metres*.5).r-.919;
    slope=(LM_WRAP(_PlasterNormal,metres*.5).rg-.5)*(k>=25?.95:.61);
    rough=(k>=25?.776:k==23?.56:k==24?.68:.646)+.36*chips+cast+.63*grit;
    UNITY_BRANCH if(quality>.5 && (k==20||k==22||k==24)){
        // A narrow, relative trough in the matching albedo is a joint.
        // A flat dark crossing stays flat even where its pigment is black.
        float tap=k==24?.00195:.0011;
        float2 dx=float2(tap,0.),dy=float2(0.,tap);
        half2 left=half2(lmPavingColour(tile-dx,k).g,lmPavingColour(tile-dy,k).g);
        half2 right=half2(lmPavingColour(tile+dx,k).g,lmPavingColour(tile+dy,k).g);
        float footprint=max(length(ddx(metres)),length(ddy(metres)));
        half resolved=1.-smoothstep(.0038,.024,footprint);
        half trough=saturate((.25*dot(left+right,half2(1.,1.))-paint.g-.01)*8.);
        slope+=clamp((left-right)*.92,-.168,.168)*resolved;
        rough+=.182*trough*resolved;
    }
    // No decorative stone grid or shuttering grooves underneath the brick.
    paint*=clamp(.969+.44*chips+.31*paste,.738,1.183);
    rough=clamp(rough,.46,.93);
}
// Colour variation and weathering use the original drip-edge mask.
void ceramic(float2 uv,int k,float3 p,half3 ao,half3 baseColor,float dist,
             inout half3 paint,inout half rough,inout half2 slope){
    half plaster=LM_WRAP(_Plaster,uv*.28).r;
    float2 wash=uv*float2(.14,.078);
    float irregular=valueNoise(wash);
    float grain=.54+(LM_WRAP(_PlasterRough,uv*.5).r-.919)*3.;
    float drip=valueNoise(float2(uv.x*7.2+irregular*.44,uv.y*.63));
    float fine=valueNoise(uv*float2(29.7,1.07));
    float beads=saturate(drip*.92+fine*.69-.35);
    half grime=ao.z*(.155+.67*beads)+ao.x*.161;
    float bottom=1.-smoothstep(-.37,.24+irregular*.36,p.y);
    grime+=bottom*(.18+beads*.52);
    paint*=clamp(.859+.15*irregular+.065*grain+.087*plaster,.86,1.089);
    paint*=1.-half3(.165,.182,.191)*min(1.3,grime);
    rough=clamp(rough+.094*grime+(grain-.42)*.128,.39,.92);
    if(lmTileWall(k,baseColor)){
       float2 tile=uv/lmFacingPitch(k,baseColor);
       float2 fw=max(fwidth(tile),.001);
       float att=1.-smoothstep(.24,.96,max(fw.x,fw.y));
       float salt=speckle(floor(tile));
       float warm=speckle(floor(tile)+33.8);
       paint*=1.+att*((salt-.5)*.147+(warm-.5)*half3(.053,.007,-.039));
       // Keep only subtle per-tile lay tilt. lmJoint owns the bevel direction.
       slope+=att*float2(warm-.5,salt-.5)*.021;
       rough=clamp(rough+att*(salt-.5)*.09,.365,.84);
    }
}
void walkingSurface(float2 q,int k,float d,half3 ao,inout half3 paint,inout half rough){
    float2 slow=q*float2(.136,.083);
    float bank=valueNoise(slow+.197);
    float fleck=LM_WRAP(_PlasterRough,q*.327).r;
    float mottled=.54+.18*(valueNoise(q.yx*.683)-.5)+.49*(LM_WRAP(_Chips,q*.57).r-.508);
    float patina=saturate(bank*.92+.34*mottled+.62*fleck-.44);
    float foot=saturate(1.08*ao.x+.84*ao.y);
    float base=k==2?.99:(k==3?.893:.854);
    paint*=base*clamp(.749+.36*patina+.127*mottled,.76,1.15);
    paint*=1.-foot*half3(.253,.285,.323)*(.63+patina);
    rough=clamp(rough+(bank-.50)*(k==2?.09:.159)+foot*.118,k==2?.674:.39,.95);
    if(k>=20&&k<=24){
        float gravel=LM_WRAP(_Chips,q*.765).r-.508;
        paint*=1.+(.138*(valueNoise(q*.72)-.5)+gravel*.416)*(1.-smoothstep(17.,26.,d));
    }
}

// Asphalt 02 has one pronounced linear fissure between columns 105 and 137
// of its 1K colour map. It is not a surveyed crack in the school road.
// Substitute contiguous aggregate from the same scan in all three channels.
void lmTarSample(float2 uv,out half3 colour,out half2 slope,out half rough){
    float2 repair=uv+float2(.438,.315);
    half w=1.-smoothstep(.041,.081,abs(frac(uv.x-.119+.5)-.5));
    colour=lerp(tex2D(_Street,uv).rgb,tex2D(_Street,repair).rgb,w);
    slope=lerp(LM_WRAP(_TarNormal,uv).rg,LM_WRAP(_TarNormal,repair).rg,w)-.5;
    rough=lerp(LM_WRAP(_TarRough,uv).r,LM_WRAP(_TarRough,repair).r,w);
}
void lmAsphalt(float2 uv,inout half3 colour,out half rough,out half2 slope){
    // Both scan orientations cover three metres. Rotate the second normal
    // back into the projection axes before combining it with the first.
    float2x2 spin=float2x2(.8,-.6,.6,.8);
    float2 baseUV=uv/3.;
    half3 first,second;
    half2 a,b;
    half ra,rb;
    lmTarSample(baseUV,first,a,ra);
    lmTarSample(mul(spin,baseUV)+float2(.233,.704),second,b,rb);
    half blend=.17+.66*valueNoise(uv*.241);
    half3 aggregate=lerp(first,second,blend);
    half binder=lerp(ra,rb,blend);
    half chip=LM_WRAP(_Chips,uv*.81).r-.508;
    half dust=LM_WRAP(_SoilBase,uv*.073).r;
    half variation=valueNoise(uv*.067)-.5;
    colour*=clamp(.489+4.33*aggregate,.58,1.67);
    colour*=half3(.815,.872,.927)*clamp(.867+1.12*dust+.089*variation+.63*chip,.724,1.28);
    slope=lerp(a,mul(transpose(spin),b),blend)*1.78;
    rough=clamp(.831+.701*(binder-.77)+.104*chip,.684,.945);
}
// The same mesh channel includes synthetic track, court coatings, indoor
// sports floors and lane paint. The granular relief belongs to the binder.
void lmSports(float2 uv,bool indoors,bool track,inout half3 colour,out half rough,out half2 slope){
    half paint=smoothstep(.46,.64,min(colour.r,colour.g));
    float2 chipUV=uv*2.4;
    float2 grainUV=mul(float2x2(.6,-.8,.8,.6),uv*1.37)+.23;
    half fine=LM_WRAP(_Chips,chipUV).r-.508;
    half grain=LM_WRAP(_Chips,grainUV).r-.508;
    half pigment=valueNoise(uv*.43)-.5;
    half granules=.82*fine+.69*grain;
    half textureStrength=(indoors?.386:track?1.:.73)*(1.-.61*paint);
    colour*=(track?1.005:1.035)*(1.+textureStrength*(1.23*granules+.113*pigment));
    rough=clamp(lerp(indoors?.579:track?.854:.749,.632,paint)+.36*granules*textureStrength,.414,.954);
    float2 stepUV=float2(1./2048.,0.);
    half2 a=half2(LM_WRAP(_Chips,chipUV-stepUV).r,LM_WRAP(_Chips,chipUV-stepUV.yx).r);
    half2 b=half2(LM_WRAP(_Chips,chipUV+stepUV).r,LM_WRAP(_Chips,chipUV+stepUV.yx).r);
    half2 binder=LM_WRAP(_PlasterNormal,uv*.5).rg-.5;
    slope=(.58*binder+.79*(a-b))*textureStrength;
}
bool lmBrickPaver(half3 colour){
    return lmColour(colour,float3(165.,168.,174.)) || lmColour(colour,float3(105.,105.,105.))
        || lmColour(colour,float3(87.,90.,92.)) || lmColour(colour,float3(102.,103.,104.));
}
// The five-by-five scanned granite has its own mortar. On individually
// modelled slabs the cut faces and mesh gaps alone determine the joint.
void lmCutStone(float2 metres,half dry,inout half3 colour,out half rough,out half2 slope){
    float2 uv=metres/2.3;
    float2 edge=abs(frac(uv*5.+.5)-.5);
    half material=LM_WRAP(_MixRough,uv).r;
    half crystal=LM_WRAP(_MixBase,uv).g-.077;
    half2 relief=LM_WRAP(_MixNormal,uv).rg-.5;
    half clear=smoothstep(.027,.057,min(edge.x,edge.y))*(1.-smoothstep(.649,.79,material));
    half grain=LM_WRAP(_Chips,metres*.684).r-.508;
    half paste=LM_WRAP(_Plaster,metres*.5).g-.368;
    half2 mineral=LM_WRAP(_PlasterNormal,metres*.5).rg-.5;
    colour*=clamp(.999+clear*crystal*3.87+.616*grain+.342*paste,.687,1.38);
    slope=lerp(.465*mineral,1.78*relief,clear)+.142*mineral;
    rough=clamp(dry+.68*(material-.535)*clear+.21*grain+.16*paste,.376,.839);
}

// Tag zero is shared by a large number of unrelated elements. Resolve only
// verified plain finishes, from the actual vertex palette before interpolation.
// This second component is independent of the metal/roughness data of tag 8.
half lmSolidFinish(float3 encoded){
    uint3 c=(uint3)floor(encoded*255.+.5);
    switch(65536u*c.r+256u*c.g+c.b){
        case 0xEEE3CAu:return 1.;   // ivory
        case 0xECDCBAu:return 2.;   // tilealong
        case 0xFFFEFEu:return 3.;   // porcelain and matching column finish
        case 0xEBECE7u:return 4.;   // rr.ceramic
        case 0xE2D3BCu:return 5.;   // sp6wall, shared by interior and exterior
        case 0xA9B4AAu:return 6.;   // sp6ceiling
        case 0xF2EEE7u:return 7.;   // chalkwhite
        case 0x6E8287u:return 8.;   // base
        case 0xC1B9A7u:return 9.;   // stone. Wisteria is exported separately as tag 3.
        case 0x999E8Eu:return 10.;  // eastern hard courts
        case 0xEADBC2u:return 11.;  // west stair landing render
        case 0xFFFEFBu:return 12.;  // stair tower ceramic reveal
        case 0x8C8F8Bu:return 13.;  // recessed jamb
        case 0x9F9E94u:return 14.;  // sill
        case 0x454A4Bu:return 15.;  // soffit
        case 0x29333Au:return 16.;  // shaded interior lining
        case 0x303132u:return 17.;
        case 0x373F42u:return 18.;
        case 0x5C686Eu:return 19.;  // cool and warm side drapes
        case 0x6C695Eu:return 20.;
        case 0xB7B1AAu:return 21.;  // three curtain colours behind lakeside glazing
        case 0x999DA2u:return 22.;
        case 0xB3ACA6u:return 23.;
        case 0x4D5256u:             // five blue-grey bricks of the west bank
        case 0x51565Au:
        case 0x565A5Eu:
        case 0x5A5E62u:
        case 0x5E6266u:return 24.;
        case 0x959390u:return 25.;  // recessed bed joints
        case 0xB3B7B9u:return 26.;  // light coping stone
        case 0xC6C5C1u:return 27.;  // west gym pier base and lower sill only
        default:return 0.;
    }
}
float2 lmSolidPitch(int id){
    return id==1?float2(.239,.062):float2(.234,.063);
}
float2 lmBankUV(float2 uv,int id){
    return uv/(id==24?.92:id==25?.71:id==26?1.16:.86);
}
void lmSolid(float2 uv,int id,bool vertical,inout half3 colour,out half rough,out half2 slope,out half f0){
    f0=.039;
    if(id==9){
        lmCutStone(uv,.62,colour,rough,slope);
        colour*=.918;
    }else if(id==10){
        lmSports(uv,false,false,colour,rough,slope);
        rough=min(.954,rough+.121);
        colour*=.887;
        f0=.036;
    }else if(id>=24 && id<=27){
        // The P27 walls have real offsets, joints and caps. Restrict the
        // shared mineral scan to the surface grain to avoid extra seams.
        float2 q=lmBankUV(uv,id);
        float frequency=id==24?1.48:id==25?1.67:id==26?1.12:1.38;
        half paste=LM_WRAP(_Plaster,q).g-.368;
        half grain=LM_WRAP(_Chips,uv*frequency).r-.508;
        half coat=LM_WRAP(_PlasterRough,q).r-.919;
        half dry=id==24?.805:id==25?.84:id==26?.595:.716;
        half relief=id==24?.46:id==25?.37:id==26?.23:.315;
        half powderGain=id==24?.66:id==25?.48:id==26?.38:.54;
        half gritGain=id==24?.435:id==25?.226:id==26?.244:.241;
        half tone=1.+powderGain*paste+gritGain*grain;
        slope=relief*(2.*LM_WRAP(_PlasterNormal,q).rg-1.);
        rough=clamp(dry+.305*coat+.155*paste+.142*grain,.49,.94);
        if(id==24 || id==26){
            // A second pass of the packed 2048² mineral map. The tails of the
            // distribution form crushed inclusions, not a blanket contrast lift.
            float rate=id==24?.86:.59;
            float2 stone=uv*rate;
            half chip=LM_WRAP(_Chips,stone).r-.508;
            half speck=chip-clamp(chip,-.092,.092);
            tone+=speck*(id==24?.844:.732);
            rough=clamp(rough-.136*speck,.49,.94);
            // Centred height difference. No world coordinate discontinuity
            // when neighbouring triangles have different brick colours.
            const float2 du=float2(1./2048.,0.);
            half2 reliefXY=half2(
                LM_WRAP(_Chips,stone-du).r-LM_WRAP(_Chips,stone+du).r,
                LM_WRAP(_Chips,stone-du.yx).r-LM_WRAP(_Chips,stone+du.yx).r);
            slope+=reliefXY*(1024.*rate*(id==24?.000302:.000184));
            colour*=clamp(tone,.723,1.217);
        }else{
            colour*=clamp(tone+(id==25?.038:0.),.82,1.16);
        }
        f0=.037;
    }else{
        // Preserve the diffuse balance of the original finish. Ceramic and
        // enamel use a shallower relief than the mineral-painted surfaces.
        float2 q=uv*.5;
        half paste=LM_WRAP(_Plaster,q).g-.368;
        half grain=LM_WRAP(_Chips,uv*.81).r-.508;
        half coat=LM_WRAP(_PlasterRough,q).r-.919;
        bool glazed=id==3||id==4||id==12;
        bool brick=id<=2 && vertical;
        half relief=brick?.124:(id==3||id==12)?.107:id==4?.061:(id==5||id==11)?.251:id==6?.174:id==8?.162:.295;
        half dry=id==1?.57:id==2?.495:id==3?.62:id==4?.305:id==5?.51:id==6?.63:id==11?.79:id==12?.54:.58;
        if(id>=13){
            // Deep reveals, sill caps and the dim space behind the two panes
            // keep independent roughness. The folded drapes carry no glaze.
            relief=id==13?.251:id==14?.146:id==15?.174:id<=18?.109:.12;
            dry=id==13?.77:id==14?.61:id==15?.85:id<=18?.82:id<=20?.83:.84;
        }
        slope=relief*(2.*LM_WRAP(_PlasterNormal,q).rg-1.);
        colour*=((id<=2||id==8||id>=15)?1.:.918)*(1.+(glazed?.12:.284)*paste+(glazed?.078:.153)*grain);
        rough=clamp(dry+.25*coat+(glazed?.077:.178)*grain+.134*paste,.235,id>=13?.93:.858);
        f0=glazed?.044:.037;
        if(brick){
            // Taken from the two materials' source Brick Texture nodes. Do
            // not imprint this pattern onto the slab soffit, caps or roof.
            float2 bevel;
            float halfWidth=id==1?.0016:.00216;
            float2 grooves=lmJoint(uv,lmSolidPitch(id),halfWidth.xx,bevel);
            half mortar=grooves.x+grooves.y-grooves.x*grooves.y;
            colour*=1.-(id==1?.182:.242)*mortar;
            slope+=bevel*(id==1?.106:.127);
            rough=lerp(rough,.748,mortar);
            f0=lerp(.042,.031,mortar);
        }
    }
}

// Horizontal receivers in the teaching court. Use the projected solid
// angle of two pale facades and three open bridges, combined with the
// baked sky and near-visibility probes. No cast shadow is painted here.
void lmCourtDaylight(float3 p,half up,half3 l,half3 colour,half4 field,
                     inout half3 directShare,inout half3 indirect){
    if(abs(p.x)>=60. || p.z<=5.45 || p.z>=36.55 || p.y<=-.46 || p.y>=.87 || up<=.34)return;
    half footprint=(1.-smoothstep(53.5,60.,abs(p.x)))*
        smoothstep(5.45,6.85,p.z)*(1.-smoothstep(34.85,36.55,p.z));
    footprint*=smoothstep(-.46,-.05,p.y)*(1.-smoothstep(.425,.87,p.y))*smoothstep(.34,.96,up);
    half day=(1.-_LMNight)*(1.-.79*_LMCloud)*(1.-.85*_Dusk)*smoothstep(.08,.59,l.y);
    half available=(.30+.70*sqrt(saturate(field.x)))*(.29+.71*smoothstep(.096,.698,field.y));
    half strength=footprint*day*available;
    float2 wallDistance=abs(p.z-float2(5.6,36.4));
    half2 wall=.5*(1.-wallDistance*rsqrt(wallDistance*wallDistance+18.9*18.9));
    float3 dx=p.x-float3(-55.14,-19.86,16.86);
    float3 d=max(.04,abs(dx)-1.88);
    half3 bridge=.5*(1.-d*rsqrt(d*d+17.1*17.1));
    half facing=dot(wall,saturate(half2(l.z,-l.z)));
    // The open bridges return less light than a solid wall of equal height.
    facing+=.34*abs(l.x)*dot(bridge,saturate(.28+dx*l.x*.22));
    // Keep a common direct/diffuse budget across both sides of shadow
    // boundaries. This preserves contact and grazing shadows on the floor.
    half3 fill=half3(.207,.188,.155)*saturate(l.y);
    fill+=half3(.651,.531,.345)*facing+half3(.067,.056,.038)*(wall.x+wall.y);
    indirect+=colour*_LightColor0.rgb*(strength*fill);
    // Warm side light on the buff walls replaces part of the cool open-sky
    // estimate. Suppress this correction at zenith, in weather and when the
    // sun itself is already warm. Keep specular, albedo and sun direction.
    half sideSun=smoothstep(.32,.68,l.y)*(1.-.85*smoothstep(.77,.955,l.y));
    sideSun*=smoothstep(.036,.216,facing+.19*(wall.x+wall.y));
    sideSun*=(1.-.86*_Dusk)*(1.-.81*_LMCloud);
    directShare-=strength*(.286+sideSun*half3(.034,.134,.243));
}

// Match the thin horizontal road markings to the same scan and projection
// as the asphalt underneath. Only a small fraction of bare grit breaks through.
// The pigment is the colour of the authored white crossing or edge stripe.
void lmRoadPaint(float2 uv,half3 pigment,inout half3 road,inout half rough,inout half2 slope){
    half grit=LM_WRAP(_Chips,uv*.312).r;
    half grain=LM_WRAP(_Chips,uv*.97).r-.508;
    half patch=valueNoise(uv*float2(1.39,2.73));
    half edgePaint=1.-smoothstep(.646,.689,pigment.r);
    half wear=saturate(.08+.42*edgePaint+.44*patch);
    half abrasion=1.-smoothstep(.178,.334,grit+.106*(.5-patch));
    half crest=smoothstep(.136,.38,length(slope));
    half reveal=clamp((.696*abrasion+.092*crest)*wear,0.,.79);
    half surface=clamp(1.+.43*grain+.141*(grit-.508)+.036*(patch-.5),.84,1.08);
    half coating=clamp(.577+.036*edgePaint+.305*(rough-.81)+.142*grain,.449,.735);
    road=lerp(pigment*surface,road,reveal);
    rough=lerp(coating,rough,reveal);
    slope*=lerp(.59,1.,reveal);
}

// Only for inspection. Light directions stay fixed in world space and are
// symmetric at +/-60 degrees about (0,.6,-.8). No texture colour or tonemap.
half4 lmGeometryTest(float mode,float3 n,half sun,half shadow){
    half value=.18*(.52+.22*n.y+sun*shadow);
    if(mode==12. || mode==13.){
        half3 light=half3(mode==12.?-.8660254:.8660254,.30,-.40);
        value=saturate(dot(n,light));
    }
    return half4(value.xxx,1.);
}

// Material 8 combines painted steel, anodised frames, handrails and brass.
// The colour byte identifies the finish in the v17 exporter. Keep a bounded
// fallback for unclassified parts and do not turn every dark frame into iron.
half2 lmFinish(float3 encoded){
    uint3 c=(uint3)floor(encoded*255.+.5);
    uint key=65536u*c.r+256u*c.g+c.b;
    switch(key){
        case 0x122D33u: return half2(0.000,0.337);
        case 0x142A31u: return half2(0.398,0.129);
        case 0x15212Au: return half2(0.000,0.337);
        case 0x154D47u: return half2(0.000,0.318);
        case 0x173552u: return half2(0.510,0.190);
        case 0x182740u: return half2(0.000,0.340);
        case 0x183934u: return half2(0.000,0.334);
        case 0x192E3Bu: return half2(0.000,0.372);
        case 0x1A2C27u: return half2(0.000,0.346);
        case 0x1B5154u: return half2(0.000,0.310);
        case 0x1F3C3Du: return half2(0.000,0.337);
        case 0x22353Cu: return half2(0.000,0.300);
        case 0x243235u: return half2(0.000,0.420);
        case 0x24363Eu: return half2(0.473,0.137);
        case 0x272C30u: return half2(0.000,0.427);
        case 0x274655u: return half2(0.510,0.216);
        case 0x2C4C5Du: return half2(0.473,0.137);
        case 0x335669u: return half2(0.290,0.240);
        case 0x34373Eu: return half2(0.000,0.337);
        case 0x354140u: return half2(0.000,0.337);
        case 0x383737u: return half2(0.000,0.420);
        case 0x383B3Bu: return half2(0.000,0.460);
        case 0x383D38u: return half2(0.280,0.524);
        case 0x39433Fu: return half2(0.000,0.510);
        case 0x3A4A46u: return half2(0.000,0.373);
        case 0x437593u: return half2(0.473,0.137);
        case 0x456485u: return half2(0.000,0.291);
        case 0x46484Cu: return half2(0.440,0.460);
        case 0x46494Bu: return half2(0.590,0.320);
        case 0x476075u: return half2(0.000,0.430);
        case 0x476675u: return half2(0.450,0.210);
        case 0x486175u: return half2(0.280,0.260);
        case 0x566564u: return half2(0.720,0.269);
        case 0x566D6Bu: return half2(0.000,0.410);
        case 0x585D5Du: return half2(0.640,0.299);
        case 0x58615Cu: return half2(0.000,0.441);
        case 0x626774u: return half2(0.398,0.375);
        case 0x627476u: return half2(0.430,0.344);
        case 0x646056u: return half2(0.437,0.344);
        case 0x667689u: return half2(0.520,0.260);
        case 0x676358u: return half2(0.420,0.330);
        case 0x676C6Bu: return half2(0.330,0.536);
        case 0x686861u: return half2(0.500,0.380);
        case 0x687777u: return half2(0.000,0.580);
        case 0x687872u: return half2(0.421,0.193);
        case 0x6E8BA2u: return half2(0.560,0.214);
        case 0x6F5B38u: return half2(0.623,0.371);
        case 0x717671u: return half2(0.587,0.377);
        case 0x754E33u: return half2(0.530,0.541);
        case 0x757874u: return half2(0.640,0.299);
        case 0x757F83u: return half2(0.770,0.258);
        case 0x787C7Bu: return half2(0.514,0.408);
        case 0x797E7Cu: return half2(0.406,0.443);
        case 0x7D786Cu: return half2(0.349,0.568);
        case 0x806D4Eu: return half2(0.479,0.415);
        case 0x86858Au: return half2(0.000,0.601);
        case 0x8A5736u: return half2(0.320,0.537);
        case 0x8B8D80u: return half2(0.380,0.420);
        case 0x8B9397u: return half2(0.806,0.120);
        case 0x8F7D69u: return half2(0.320,0.431);
        case 0x927765u: return half2(0.280,0.524);
        case 0x928365u: return half2(0.270,0.420);
        case 0x93866Cu: return half2(0.461,0.339);
        case 0x93948Cu: return half2(0.516,0.353);
        case 0x939995u: return half2(0.519,0.381);
        case 0x961C25u: return half2(0.000,0.356);
        case 0x967349u: return half2(0.747,0.271);
        case 0x969C9Du: return half2(0.000,0.420);
        case 0x9BA49Fu: return half2(0.380,0.360);
        case 0xA5AAA7u: return half2(0.410,0.440);
        case 0xA8B6BAu: return half2(0.640,0.299);
        case 0xA9A99Cu: return half2(0.470,0.397);
        case 0xA9B0AEu: return half2(0.519,0.364);
        case 0xAAAFB1u: return half2(0.920,0.193);
        case 0xADBBC2u: return half2(0.430,0.344);
        case 0xB1AC97u: return half2(0.478,0.387);
        case 0xB1B8B9u: return half2(0.830,0.250);
        case 0xB2B9B9u: return half2(0.640,0.299);
        case 0xB2BBBDu: return half2(0.320,0.420);
        case 0xB39769u: return half2(0.580,0.290);
        case 0xB4B5AEu: return half2(0.430,0.344);
        case 0xB6B5B1u: return half2(0.642,0.348);
        case 0xB7B6A9u: return half2(0.253,0.483);
        case 0xB8B8B0u: return half2(0.330,0.370);
        case 0xB9B6AEu: return half2(0.770,0.258);
        case 0xBAC1C2u: return half2(0.353,0.497);
        case 0xBBC2C1u: return half2(0.770,0.258);
        case 0xBC935Eu: return half2(0.747,0.271);
        case 0xBD9D61u: return half2(0.370,0.450);
        case 0xBEBFBAu: return half2(0.430,0.344);
        case 0xC2A364u: return half2(0.747,0.271);
        case 0xC6C5BEu: return half2(0.431,0.337);
        case 0xC7D0CAu: return half2(0.000,0.420);
        case 0xC8CCCEu: return half2(0.770,0.258);
        case 0xC9CCC7u: return half2(0.000,0.378);
        case 0xCAAC75u: return half2(0.450,0.380);
        case 0xCEB37Au: return half2(0.610,0.290);
        case 0xD1D2CAu: return half2(0.000,0.330);
        case 0xD6AC68u: return half2(0.747,0.271);
        case 0xD7B974u: return half2(0.620,0.341);
        case 0xE3E6E1u: return half2(0.000,0.356);
        case 0xECEBE2u: return half2(0.000,0.470);
        case 0xFFDEA7u: return half2(0.280,0.360);
        default: return half2(.352,.41);
    }
}
