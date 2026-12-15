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
// Pigment under a sill follows its actual drip edge. The fine fractures stop
// at mortar lines and leave both the old joints and the calibration scale in place.
void ceramic(float2 uv,int k,float3 p,half3 ao,half3 baseColor,float dist,
             inout half3 paint,inout half rough,inout half2 slope){
    half plaster=LM_WRAP(_Plaster,uv*.28).r;
    float2 wash=uv*float2(.14,.078);
    float irregular=valueNoise(wash);
    float grain=LM_WRAP(_MixRough,uv*float2(.24,.39)).r;
    float drip=valueNoise(float2(uv.x*7.2+irregular*.44,uv.y*.63));
    float fine=valueNoise(uv*float2(29.7,1.07));
    float beads=saturate(drip*.92+fine*.69-.35);
    half grime=ao.z*(.155+.67*beads)+ao.x*.161;
    float bottom=1.-smoothstep(-.37,.24+irregular*.36,p.y);
    grime+=bottom*(.18+beads*.52);
    paint*=clamp(.859+.15*irregular+.065*grain+.087*plaster,.86,1.089);
    paint*=1.-half3(.165,.182,.191)*min(1.3,grime);
    rough=clamp(rough+.094*grime+(grain-.42)*.128,.39,.92);
    if(k==19||baseColor.r>baseColor.b*1.26){
       float2 tile=uv*(k==19?float2(4.5045,16.949):float2(4.3,10.99));
       float2 fw=max(fwidth(tile),.001);
       float att=1.-smoothstep(.24,.96,max(fw.x,fw.y));
       float salt=speckle(floor(tile));
       float warm=speckle(floor(tile)+33.8);
       paint*=1.+att*((salt-.5)*.147+(warm-.5)*half3(.053,.007,-.039));
       float2 boundary=frac(tile+.5)-.5;
       float2 glaze=(1.-smoothstep(.015,.083+fw*.43,abs(boundary)))*sign(boundary);
       slope+=att*(glaze*.087+float2(warm-.5,salt-.5)*.039);
       rough=clamp(rough+att*((salt-.5)*.14+.024),.31,.83);
    }
}
void walkingSurface(float2 q,int k,float d,half3 ao,inout half3 paint,inout half rough,inout half2 slope){
    float2 slow=q*float2(.136,.083);
    float bank=valueNoise(slow+.197);
    float fleck=LM_WRAP(_PlasterRough,q*.327).r;
    float mottled=LM_WRAP(_MixRough,q.yx*.149).r;
    float patina=saturate(bank*.92+.34*mottled+.62*fleck-.44);
    float foot=saturate(1.08*ao.x+.84*ao.y);
    float base=k==2?.99:(k==3?.893:.854);
    paint*=base*clamp(.749+.36*patina+.127*mottled,.76,1.15);
    paint*=1.-foot*half3(.253,.285,.323)*(.63+patina);
    rough=clamp(rough+(bank-.58)*.213+foot*.193,.264,.95);
    if(d<26. && (k==20||k==21||k==22)){
        float2 tile=k==20?(q-float2(-.15,-108.917154))/float2(3.9,3.956)
             :(k==21?(q-float2(-.0851667,19.724714))/float2(3.604,3.702857):(q-float2(73.521821,-167.822179))/3.5562857);
        // Sample the existing grout darkening, including the surveyed inlay.
        float2 stepUV=ddx(tile),vstep=ddy(tile);
        half3 tx,ty;
        if(k==20){
            tx=LM_WRAP(_Plaza,tile+float2(.0012,0)).rgb-LM_WRAP(_Plaza,tile-float2(.0012,0)).rgb;
            ty=LM_WRAP(_Plaza,tile+float2(0,.0012)).rgb-LM_WRAP(_Plaza,tile-float2(0,.0012)).rgb;
        }else{
            tx=LM_WRAP(_Pin,tile+float2(.0012,0)).rgb-LM_WRAP(_Pin,tile-float2(.0012,0)).rgb;
            ty=LM_WRAP(_Pin,tile+float2(0,.0012)).rgb-LM_WRAP(_Pin,tile-float2(0,.0012)).rgb;
        }
        float filter=(1.-smoothstep(.0014,.008,max(length(stepUV),length(vstep))))*(1.-smoothstep(17.,26.,d));
        slope-=clamp(float2(tx.g,ty.g)*.97,-.19,.19)*filter;
        float gravel=LM_WRAP(_Chips,q*.765).r-.52;
        paint*=1.+(.18*(valueNoise(q*.72)-.5)+gravel*.5)*(1.-smoothstep(17.,26.,d));
        rough=clamp(rough+.29*gravel,.34,.9);
    }
}
