// LC 17.7. The exported sRGB bytes identify the surface before colour conversion.
// A read-only, collision-checked palette also works on indexed instanced props.
// Row 0 contains layer, metric pitch / 1.5, slope and pigment response / 2.
Texture2D _LM177Finish;
Texture2D _LM177Engraving;
#define LM177_SAMPLE(index,U,X,Y,scale) (_LM177Layers.SampleGrad(sampler_Grass,float3((U)/(scale),(index)),(X)/(scale),(Y)/(scale))-.5)
float4 lmResponse177(float4 raw) {
    uint4 c=(uint4)floor(saturate(raw)*255.+.5);
    uint h=(c.r|(c.g<<8)|(c.b<<16)|(c.a<<24))^3131u;
    h=(h^(h>>16))*0x7feb352du;
    h=(h^(h>>15))*0x846ca68bu;
    h=h^(h>>16);
    // RG and B carry image coordinates and atlas pages on these triangles.
    bool alt=(c.a>=204u && c.a<=207u)||(c.a>=216u && c.a<=218u)||
             (c.a>=187u&&c.a<=192u)||c.a==183u||c.a==185u||c.a==34u||
             c.a==197u||c.a==198u||c.a==200u;
    int2 key=alt?int2(256u+c.a,0):int2(h&511u,(h>>9)&511u);
    float4 entry=_LM177Finish.Load(int3(key,0));
    entry.x=floor(entry.x*255.+.5);
    return entry;
}
// Dust on the surface of a sealed pane. A weak, filtered slope should not
// break the outline of the window bars in either reflection or transmission.
half3 lmWindowFilm177(float3 p,float3 n,float distanceM,inout half3 colour) {
    float2 q=abs(n.x)>abs(n.z)?p.zy:p.xy;
    float2 dx=ddx(q),dy=ddy(q);
    half3 normal=n;
    float filmEnd=_LMQuality>.5?25.:9.;
    UNITY_BRANCH if(distanceM<filmEnd) {
        half4 film=LM177_SAMPLE(21.,q,dx,dy,1.278);
        half fade=1.-smoothstep(_LMQuality>.5?9.:3.,filmEnd,distanceM);
        colour*=1.+fade*(film.a*.47+film.b*.054);
        float3 grad=abs(n.x)>abs(n.z)?float3(0,film.g,film.r):float3(film.rg,0);
        normal=normalize(n+.65*fade*grad);
    }
    return normal;
}
void lmFinish177(float3 p,float2 uv,float2 veneerUV,half3 n,int k,float4 response,float dist,
               inout half3 pigment,inout half r,inout half2 slope,inout half f0,
               inout LMMineral stone) {
    int id=(int)response.x;
    // Class 0 retains the dedicated mineral, habitat, water, and luminaire shaders.
    float2 dx=ddx(uv),dy=ddy(uv);
    float2 chartX=ddx(veneerUV),chartY=ddy(veneerUV);
    UNITY_BRANCH if(id>0) {
        bool slab=id<=6 || id==10 || id==12;
        bool carved=id<=5;
        bool ink=id==4 || id==5;
        bool upright=id==27 || id==40 || (id==9 && abs(n.y)<.6);
        bool refined=k==0||k==8||carved;
        half keep=refined?(carved?.06:.25):.71;
        if(id==21)keep=.14;
        r=lerp(response.y,r,keep);
        if(id==14||id==15||id==30)f0=.047;
        else if(slab||id==11||id==22||id==34||id==39)f0=ink?.036:.031;
        else if(id==17||id==18||id==23||id==24||id==35)f0=.022;
        else if(id==21)f0=.042;
        if(carved)slope*=.24;
        // Retain stone baseline, ink and cuts at normal viewing range even in F1.
        // Other objects lose the finer texture continuously, without a distance seam.
        half fade=1.-smoothstep(carved?21.:(_LMQuality>.5?8.:3.5),carved?52.:(_LMQuality>1.5?30.:(_LMQuality>.5?19.:10.)),dist);
        UNITY_BRANCH if(fade>.0001){
            float4 param=_LM177Finish.Load(int3(id,0,0));
            float layer=floor(param.r*255.+.5);
            float pitch=max(.06,param.g*1.5);
            bool veneered=(id==13||id==27)&&k>=245&&k<=252&&k!=248;
            float2 coord=veneered?veneerUV:(upright?uv.yx:uv);
            float2 tx=veneered?chartX:(upright?dx.yx:dx),ty=veneered?chartY:(upright?dy.yx:dy);
            // The pressure laminate is oriented along the broad face of each plank.
            half4 pores=LM177_SAMPLE(layer,coord,tx,ty,pitch);
            half strength=fade*response.a;
            half2 delta=(upright&&!veneered?pores.gr:pores.rg)*(param.b*2.);
            half shade=pores.a*(param.a*2.);
            half varR=pores.b*(id==21?.24:id==14||id==15||id==19||id==29?.55:.46);
            half3 tint=1.;
            UNITY_BRANCH if(veneered){
                // The pore field runs along U, whereas the original veneer is cut along V.
                // Transform the complete height gradient back to the planar frame,
                // including opposite curved desk halves and mirrored end panels.
                float2 grainSlope=delta*(.31*strength) + ((k==245||k==250)?slope:slope.yx);
                float det=dx.x*dy.y-dx.y*dy.x;
                float2 grad=float2(dot(grainSlope,chartX),dot(grainSlope,chartY));
                float2 rotated=float2(grad.x*dy.y-grad.y*dx.y,grad.y*dx.x-grad.x*dy.x);
                float2 aligned=rotated*((det>=0.?1.:-1.)/max(abs(det),1.e-11));
                // On quad boundaries a neighbouring material can have another chart.
                // Fade to the source normal at an invalid derivative or long range.
                half valid=saturate(3.-max(length(chartX)/max(length(dx),1.e-6),length(chartY)/max(length(dy),1.e-6)));
                slope=lerp(slope,clamp(aligned,-.56,.56),valid*smoothstep(.03,.5,fade));
                delta=0.;
                shade*=.174;
                varR*=.556;
            }
            UNITY_BRANCH if(slab){
                // The adjacent two lithologies have separate tangents, planes and engraving sheets.
                // Keep the long-weathered rind even beside the letters. Don't print ghosts on the back.
                bool maxim=id==1||id==4;
                float2 org=p.xz-float2(19.394337,-171.13150);
                float impact=maxim?abs(p.z+250.582):abs(dot(org,float2(-.9869395,-.16109115)));
                bool frontal=carved&&id!=3&&impact<.020&&(maxim?n.z<-.913:n.x<-.913);
                float2 axis=maxim?float2(1.,0.):float2(.16109115,-.9869395);
                float2 letters=float2(maxim?p.x+5.12:dot(org,axis)+.24,p.y+.213);
                float2 signAxis=float2(maxim?1.:-1.,1.);
                float2 planar=frontal?letters:uv;
                float2 d1=frontal?dx*signAxis:dx,d2=frontal?dy*signAxis:dy;
                half4 bands=LM177_SAMPLE(11.,planar,d1,d2,carved?2.826:1.929);
                half4 facets=LM177_SAMPLE(12.,planar,d1,d2,.572);
                if(carved && !ink){
                    // The quartz grain is cut through the weathered body; hammer marks are much wider.
                    shade+=facets.a*(frontal?.331:.989);
                    delta+=facets.rg*(frontal?.287:.715);
                    varR+=facets.b*.18;
                }
                shade+=bands.a*(ink?.39:frontal?(maxim?.398:.535):carved?1.18:.72);
                delta+=bands.rg*(ink?.194:frontal?(maxim?.348:.448):carved?1.23:.76);
                varR+=bands.b*(carved?.32:.22);
                half warmth=bands.b+.37*pores.a;
                tint=1.+warmth*half3(.207,.028,-.169);
                if(frontal){
                    if(!ink)tint*=maxim?half3(1.111,1.158,1.208):half3(1.274,1.188,1.003);
                    float2 unit=float2(1./10.24,1./5.12);
                    float2 atlas=letters*unit+float2(0,maxim?0.:.5);
                    half4 groove=_LM177Engraving.SampleGrad(sampler_Grass,atlas,d1*unit,d2*unit);
                    delta+=(groove.rg-.5)*signAxis*1.29;
                    shade+=(groove.a-.5)*1.47;
                    varR+=(groove.b-.47)*.18;
                }
                if(ink){
                    tint*=maxim?half3(.94,1.35,1.08):half3(.917,1.76,1.277);
                    shade+=facets.a*.562;
                    delta+=facets.rg*.375;
                }
                stone.pore=max(stone.pore,strength*(ink?.296:.92));
                stone.retention=lerp(stone.retention,saturate(.5+bands.b-1.31*bands.a),strength);
                // Occlusion of small pits at grazing incidence is encoded in pigment, never in the lettering.
            }
            pigment*=lerp(half3(1.,1.,1.),clamp((1.+shade)*tint,.27,1.98),strength);
            slope+=delta*strength;
            r+=strength*varR;
        }
        r=clamp(r,id==21?.069:slab?.392:.126,.974);
    }
}
#undef LM177_SAMPLE

