#ifndef LM_LAKE_NELUMBO_INCLUDED
#define LM_LAKE_NELUMBO_INCLUDED
// The disc is parameterised in a flat unit circle. Across the petals the
// coordinates are from edge to edge and from the receptacle to the tip.
half3 lmLotusGreen(int i) {
    if(i<4)return i==0?half3(116,163,50):i==1?half3(102,157,57):i==2?half3(74,131,63):half3(121,170,54);
    if(i<8)return i==4?half3(154,189,70):i==5?half3(77,149,73):i==6?half3(68,121,53):half3(94,145,52);
    if(i<12)return i==8?half3(85,138,59):i==9?half3(67,125,71):i==10?half3(96,147,69):half3(65,118,73);
    return i==12?half3(46,101,62):i==13?half3(75,125,59):i==14?half3(89,144,71):half3(60,109,65);
}
float lmLotusLine(float phase,float size,float width) {
    float z=abs(frac(phase+.5)-.5);
    return (1.-smoothstep(width,width+max(.001,size),z))*saturate(width/max(size*.57,.001));
}
#if defined(LM_PAD_178)
sampler2D _LM178Tissue;
#endif
half4 lmLotus(float3 p, float3 geom, float3 botanical, half3 eye, half3 l,
               half sh, half3 data, float dist) {
    const float inv2Pi=.1591549431;
    int id=(int)(data.b*255.+.5),test=(int)(_LMTest17+.5);
    float2 uv=data.rg;
    float3 n=botanical*rsqrt(max(dot(botanical,botanical),1.e-9));
    half back=dot(n,eye)<0.?1.:0.;
    n=dot(n,n)<.5?geom:back?-n:n;
    // Keep very thin laminae two-sided. Creases at the rim remain directional.
    float2 sx=ddx(uv),sy=ddy(uv);
    float3 rx=ddx(p),ry=ddy(p);
    float fw=max(.0001,length(sx)+length(sy));
    float t=uv.y,side=abs(2.*uv.x-1.);
    half rough=.49,trans=.22,brilliance=.04;
    half3 tint=half3(125.,157.,63.);
    float2 slope=0.;
    bool leaf=id<16;
    bool dew=id==31;
    #if defined(LM_PAD_178)
    // Four padded charts. Clamp the footprint before it crosses into the adjacent quadrant.
    float2 slot=float2(id<8||(id>=16&&id<24)?0.:.5,id<16?0.:.5);
    float2 st=(.015625+saturate(uv)*.96875)*.5+slot;
    half3 tissue=tex2Dgrad(_LM178Tissue,st,sx*.484375,sy*.484375).rgb;
    half detail=1.-smoothstep(.014,.092,fw);
    half tissueL=(tissue.b-.49)*detail;
    #endif
    if(id<16){
        float2 q=uv*2.-1.;
        float r=length(q),a=atan2(q.y,q.x+1.e-7);
        float arms=id<8?20.:16.;
        float phase=a*inv2Pi*arms;
        float spread=fw*arms*.32/max(r,.026);
        float off=frac(phase+.5)-.5;
        float rib=lmLotusLine(phase,spread,.022);
        float pair=(r-.21*abs(off)-.014*sin(4.*a+r*5.))*14.;
        float fork=lmLotusLine(pair,fw*21.+spread*2.,.029);
        float ridge=saturate(.72*rib+.24*fork);
        tint=lmLotusGreen(id);
        tint*=1.+.06*sin(a*3.+id+r*2.)+.012*cos(a*8.+r*7.)+.035*cos(phase*6.283185)*saturate(1.-spread);
        tint=lerp(tint,half3(173,190,89),.51*ridge+.21*exp(-r*7.)+.12*smoothstep(.91,1.,r));
        tint=lerp(tint,tint*half3(1.08,1.036,1.32)+half3(4,7,12),back*.63);
        float2 tangent=float2(-q.y,q.x)/max(.05,r);
        slope=.054*tangent*sin(6.283185*phase)*saturate(1.-spread)+.10*tangent*ridge*sign(off);
        trans=lerp(.455,.205,ridge);
        rough=.512+.124*back-.078*ridge;
        brilliance=.059;
        #if defined(LM_PAD_178)
        // Irregular wax bloom and the fine vein network both respect the
        // radial chart at the rolled edge, including the pale underside.
        float fatigue=smoothstep(.89,1.,r+.068*tissueL);
        // A radial run of pigment and wrinkles. Concentrate the
        // incident light at the newest rim, keeping a bluish abaxial side.
        half vigor=.5+.5*cos(id*2.27+a*2.0+r*3.1);
        half moss=smoothstep(.665,.896,tint.r/max(1.,tint.g));
        float2 polar=tangent;
        float bias=(id<8?.10:-.20);
        half buckle=.5+.5*cos(a*5.+bias+sin(6.*r+a*2.)+.84*r);
        half fold=saturate(.053+.117*buckle+.344*tissueL);
        half centre=1.-smoothstep(.03,.39,r);
        tint*=lerp(half3(.94,1.,1.073),half3(.725,.934,1.258),moss);
        tint*=1.-centre*.154-fold*.28;
        tint+=half3(2.1,2.8,4.7)*(.43+back);
        slope+=polar*(.131*sin(a*5.+bias+sin(6.*r+a*2.))+.151*tissueL)*(1.-centre);
        slope+=q*(.051*cos(a*7.+r*13.)-.106*centre);
        
        half3 chlorophyll=lerp(half3(.79,.898,.955),half3(1.014,1.028,1.17),vigor);
        tint*=lerp(chlorophyll,half3(.862,.94,1.27),.6*back);
        // Vein-adjacent depressions and the soft waxy underside show
        // through at grazing incidence, including the youngest green pads.
        half stripe=smoothstep(.025,.26,abs(off))*(1.-smoothstep(.72,1.,spread));
        half relief=(stripe-.32)*smoothstep(.033,.37,r)*(.56+.44*buckle);
        half twig=saturate(fork*.45+tissueL*.98);
        tint*=1.+.68*tissueL-.079*relief-.047*twig;
        tint*=lerp(half3(.887,.966,1.14),half3(.837,.94,1.208),back);
        slope+=tangent*relief*.105;
        tint=lerp(tint,half3(167,167,76),fatigue*(.06+.12*vigor));
        slope+=detail*(tissue.rg-.5)*.927;
        rough+=.022+.196*tissueL-.059*vigor;
        trans*=.59+.13*vigor;
        brilliance=.106;
        #endif
    }else if(id<25){
        float bladeU=uv.x*2.-1.;
        float stripe=bladeU*(15.+t*6.)+.37*sin(9.*bladeU+t*4.);
        float strand=lmLotusLine(stripe,fw*34.,.039);
        float layer=(id-16.)/7.;
        float rose=.045+.68*pow(saturate(t),1.57)+.149*side+.045*sin(bladeU*22.+layer*5.)+.044*strand;
        if(id==24)rose=.308+.71*t+.074*side;
        tint=lerp(half3(255,239,204),id==24?half3(217,37,142):half3(236,67,152),saturate(rose));
        tint=lerp(tint,half3(255,249,239),.283*(1.-side)*sin(t*3.14159));
        half rim=smoothstep(.971,1.,side)*saturate(.03/fw);
        tint+=half3(0,9,6)*rim;
        slope=float2(.012*cos(6.283185*stripe)*saturate(1.-fw*56.),-.028*(t-.4));
        trans=.614-.102*side;
        rough=.506+.048*side-.069*strand;
        brilliance=.047;
        #if defined(LM_PAD_178)
        half blush=smoothstep(.31,1.04,t-.214*tissueL+.077*sin(7.*bladeU+4.*layer));
        half pocket=1.-smoothstep(.106,.609,t);
        if(id<24){
            tint=lerp(tint,half3(255,244,233),.418*(1.-blush));
            tint=lerp(tint,half3(244,85,139),blush*.201);
            tint=lerp(tint,half3(255,214,125),pocket*(.21+.19*layer));
        }
        tint.g+=-26.*tissueL; tint.b+=-12.*tissueL;
        slope+=detail*(tissue.rg-.5)*.295;
        rough+=.129-.041*blush+.138*tissueL;
        trans*=1.03+.11*blush-.18*pocket;
        #endif
    }else if(id==25||id==35)tint=lerp(half3(126,157,58),half3(206,147,143),t);
    else if(id==26)tint=lerp(half3(213,146,35),half3(255,222,54),t);
    else if(id==27)tint=half3(131,94,29);
    else if(id==28)tint=half3(255,218,102);
    else if(id==29)tint=half3(252,182,21);
    else if(id==34)tint=half3(214,169,36);
    else if(id==32||id==33)tint=lerp(half3(152,177,67),half3(102,147,50),t*.75);
    else if(dew){tint=half3(124,176,124);rough=.079;brilliance=.39;trans=.46;}
    else{
        float flute=(.5+.5*sin(uv.x*37.699112))*saturate(1.-fw*9.);
        tint=lerp(half3(68,101,42),id==30?half3(114,152,62):half3(140,163,64),t)*(.953+.089*flute);
        rough=.576;trans=.213;
    }
    if(_LMSeason>1.5&&!dew){
        half dry=leaf?.69:.77;
        tint=lerp(tint,tint*half3(1.16,.815,.627)+half3(26.,-3.,2.),dry);
        trans*=.80;rough+=.087;
    }
    half3 base=GammaToLinearSpace(saturate(tint/255.));
    rough=clamp(rough-.18*_LMWet,.054,.93);
    if(test==10)rough=.5;
    if(test!=9){
        float handed=sign(sx.x*sy.y-sx.y*sy.x);
        float3 U=(rx*sy.y-ry*sx.y)*handed;
        float3 V=(ry*sx.x-rx*sy.x)*handed;
        U*=rsqrt(max(dot(U,U),1.e-15));
        V*=rsqrt(max(dot(V,V),1.e-15));
        n=normalize(n+(U*slope.x+V*slope.y)*(1.-2.*back));
    }
    if(test==3)return half4(base,1.);
    if(test==4)return half4(rough.xxx,1.);
    if(test==5)return half4(.5+.5*n,1.);
    if(test==6||test==7)return half4(0.,0.,0.,1.);
    if(test==8){
        half value=lerp(.16,.74,frac(dot(floor(uv*14.),float2(.5,.5)))*2.);
        return half4(value.xxx,1.);
    }
    if(test==11){
        half value=.18*(.28+.72*saturate(dot(geom,l))*sh);
        return half4(value.xxx,1.);
    }
    if(test==12||test==13){
        half lamp=saturate(dot(n,half3(test==12?-.8660254:.8660254,.30,-.40)));
        return half4(lamp.xxx,1.);
    }
    if(test==1)base=.38;
    half nl=dot(n,l);
    half nz=saturate(.5+.5*n.y);
    half3 sun=_LightColor0.rgb;
    half3 sky=lerp(half3(.175,.198,.162),half3(.312,.334,.362),nz)*(1.-.91*_LMNight);
    #if defined(LM_PAD_178)
    if(leaf){
        half skyBounce=.027+.112*nz;
        sky=lerp(sky,half3(.113,.162,.199)*(1.-.90*_LMNight),.55);
        sky+=half3(.43,.595,.58)*skyBounce*(1.-_LMNight);
    }else if(id>=16&&id<=24){
        sky*=1.36-.51*pow(saturate(1.-t),3.);
    }
    #endif
    half3 att=base*sky;
    half3 ray=sun*sh;
    #if defined(LM_PAD_178)
    if(leaf){
        // Pale diffuse sky reflection across the broad waxy face.
        half view=saturate(dot(n,eye));
        half glint=(1.-view)*(1.-view);
        att+=half3(.023,.045,.068)*(.08+.92*glint)*(.63+.37*nz)*(1.-.973*_LMNight);
    }
    #endif
    att+=ray*base*(.128+.789*saturate(nl));
    att+=ray*base*half3(1.12,1.043,.926)*trans*saturate(-nl);
    #if defined(LM_PAD_178)
    if(leaf) {
        // Broad dielectric halo of the pale cuticle. Avoid a second
        // specular disk, especially on the underside of the shield.
        half growth=.5+.5*saturate(nl);
        half rim=1.-saturate(dot(eye,n));
        half gloss=rim*rim*(.32+.68*rim)*(.055-.027*back);
        att+=half3(.393,.575,.755)*gloss*growth*(1.-.94*_LMNight)*(.37+.63*sh);
    }else if(id>=16&&id<24){
        // Unpigmented tissue near the centre passes light through thin petals.
        half cream=(1.-smoothstep(.25,.88,t))*(.27+.73*sh);
        att+=ray*base*(.122+.39*cream)*(.23+.77*abs(nl));
    }
    #endif
    half3 h=l+eye;
    h*=rsqrt(max(.00001,dot(h,h)));
    half spec=pow(saturate(dot(n,h)),lerp(124.,8.,rough));
    att+=ray*spec*brilliance*(1.-.68*rough)*saturate(nl);
    if(dew){
        // Leaf and sky share a water-air interface. Keep some of the
        // transmitted leaf underneath the bead even in steep overhead views.
        half f=pow(saturate(1.-dot(n,eye)),5.);
        half3 d=reflect(-eye,n);
        half3 skyImage=lerp(half3(.058,.119,.018),half3(.52,.702,.861),smoothstep(-.26,.32,d.y));
        half3 dropRim=skyImage*(1.-.926*_LMNight)*(1.-.23*_LMCloud);
        att=lerp(att,dropRim,.117+.782*f);
        half highlightWidth=lerp(91.,211.,saturate(n.y));
        att+=ray*pow(saturate(dot(n,h)),highlightWidth)*(.79+.35*f);
    }
    return half4(aerial(att,p),1.);
}
#endif
