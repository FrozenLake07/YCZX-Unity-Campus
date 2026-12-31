// All projections use metres, matching the Blender material library.
// RG = signed slope + .5, B = .5 + 2*dR, A = .5 + dDiffuse/.82.
// Neither sRGB decoding nor alpha transparency is appropriate for these fields.
// BC7 slices in LinkMinerals order: lime, glaze, inlay, macadam, wash, honed, contour, quartz, flowers, hedge.
UNITY_DECLARE_TEX2D_NOSAMPLER(_LM177Apron);
// Array declaration shared with the native pavement fields.
#define LM177_SAMPLE(index,U,X,Y,scale) (_LM177Layers.SampleGrad(sampler_Grass,float3((U)/(scale),(index)),(X)/(scale),(Y)/(scale))-.5)
struct LMMineral {
    half sky;
    half retention;
    half pore;
};
// Recover the existing ceramic module including the perimeter's coursing offset.
// Only the rim and the face are modified. No second grid and no line on returns.
void lmFiring177(float2 q,float2 pitch,float2 px,float2 halfWidth,half4 glaze,
                 inout half3 pigment,inout half r,inout half2 slope,out half bed) {
    float2 cell=q/pitch;
    float2 s=frac(cell);
    float2 d=(.5-abs(s-.5))*pitch;
    half fade=1.-smoothstep(.21,.87,max(px.x/pitch.x,px.y/pitch.y));
    float2 seam=lmBand(d,halfWidth,px);
    bed=saturate(seam.x+seam.y-seam.x*seam.y);
    float2 edge=1.-smoothstep(halfWidth+.0008,halfWidth+.008+px*.28,d);
    half lip=saturate(max(edge.x,edge.y)-bed)*fade;
    half2 clay=half2(speckle(floor(cell)+float2(7,29)),speckle(floor(cell)+float2(57,91)))-.5;
    half body=fade*(1.-bed);
    r+=body*(clay.x*.119-clay.y*.054)-lip*.052+bed*(.12+.26*glaze.b);
    pigment*=1.+body*(clay.x*half3(.082,.070,.058)+clay.y*half3(.038,.023,-.017))-.114*bed*glaze.a;
    slope+=body*((s-.5)*(.033+.038*clay.y)+clay*.022);
    slope+=((s-.5)*edge)*(.048*body);
}
// Evaluate once per visible pixel. Use explicit derivatives taken before
// material-dependent branches. Distant surfaces gradually lose the fine field.
LMMineral lmMineral177(float3 p,float2 uv,half3 n,half3 base,int k,int id,
       bool stone,bool terrazzo,bool room,half3 contact,float dist,
       inout half3 b,inout half r,inout half2 slope) {
    LMMineral state=(LMMineral)0;
    float2 dx=ddx(uv),dy=ddy(uv);
    float2 floorDx=ddx(p.xz)/512.,floorDy=ddy(p.xz)/512.;
    // The field is exactly zero beyond its blend radius.
    float mineralReach=_LMQuality>1.5?38.:(_LMQuality>.5?27.:12.);
    UNITY_BRANCH if(dist<mineralReach){
        bool vertical=abs(n.y)<.40,top=n.y>.87;
        bool street=k==226||k==227;
        bool clay=vertical && (street||lmTileWall(k,base)||(k==0 && (id==1||id==2)));
        bool panel=k==221 && p.x> -35. && p.x< -28. && p.z< -246. && p.z> -265. && vertical;
        bool porcelain=vertical && ((k==0 && (id==3||id==4||id==12))||k==37||
                        (k==201 && lmColour(base,float3(231.,233.,229.))));
        bool paint=vertical && (k==209||k==32||k==9||k==19||
                   (k==0 && (id==28||id==5||id==7||id==11||id==13||id==14||
                    lmColour(base,float3(196.,189.,180.)))));
        bool polish=terrazzo||k==16||k==210;
        bool tar=top && (k==2||k==211);
        bool road=(k==0 && id==29)||stone||k==3||k==235||k==229||k==230||(k==0 && id>=24 && id<=27)||
                 (top && ((k>=20&&k<=26)||k==28||(k==9 && p.y<.16)||(k==0 && id==9)));
        bool glazed=clay||porcelain||panel;
        float2 px=max(abs(dx)+abs(dy),.00012);
        half nearDetail=1.-smoothstep(_LMQuality>.5?14.:4.,mineralReach,dist);
        UNITY_BRANCH if(k==0 && id>=30){
            bool ink=id==31;
            bool ashlarStone=id==30||id==34;
            float2 dir=id==32?float2(.132,4.87):id==33?float2(.182,.392):ink?float2(.796,.796):float2(.578,.578);
            half4 grain=LM177_SAMPLE(ashlarStone?7.:ink?1.:0.,uv,dx,dy,dir);
            half4 wash=LM177_SAMPLE(4.,uv,dx,dy,7.371);
            half fine=id==30?1.03:ink?.22:ashlarStone?.675:.58;
            half width=id==30?.56:ink?.18:ashlarStone?.467:.36;
            half warmth=wash.b*.18+grain.a*.095;
            half3 pigment=1.+.82*(fine*grain.a+width*wash.a)+warmth*half3(.46,.04,-.48);
            if(!ashlarStone&&!ink){
                half streak=grain.r+.35*grain.g+grain.a;
                pigment*=id==32?half3(1.03,1.073,.962):half3(.91,1.,.898);
                pigment+=streak*half3(.632,.46,.134);
            }
            b*=lerp(half3(1.,1.,1.),clamp(pigment,.51,1.47),nearDetail);
            r=clamp(r+nearDetail*(.5*fine*grain.b+(ashlarStone?.405:.22)*wash.b),.156,.966);
            slope+=nearDetail*((id==30?.832:ink?.324:ashlarStone?.637:.512)*grain.rg+wash.rg*width*.28);
            state.sky=nearDetail*.86;
            state.retention=nearDetail*saturate(.48-1.92*wash.a+1.36*wash.b+.77*grain.b);
            state.pore=nearDetail*(ashlarStone?.76:.23);
        }else if(glazed||paint||road||tar||polish) {
            // No phase jumps at mesh boundaries. Strata use a different period from the pores.
            float2 q=uv;
            // A texture-array index costs one fetch regardless of finish.
            float2 selector=glazed?float2(1.,.796):paint?float2(0.,.704):polish?
                          float2(5.,.698):tar?float2(3.,1.284):float2(2.,.862);
            half4 layer=LM177_SAMPLE(selector.x,q,dx,dy,selector.y);
            UNITY_BRANCH if(selector.x==2. && dist<9.5){
                half4 chips=LM177_SAMPLE(7,q,dx,dy,.578);
                layer+=chips*half4(.34,.34,.39,.38)*(1.-smoothstep(5.7,9.5,dist));
            }
            // A second spatial scale controls wash marks, polishing, water retention.
            float2 domain=vertical?float2(.78,1.13):float2(1.19,.91);
            half4 wide=LM177_SAMPLE(4,uv*domain,dx*domain,dy*domain,7.371);
            half edge=saturate(.64*contact.x+.53*contact.y+.88*contact.z);
            half2 delta=0;
            half localR=0.;
            half3 localTint=1.;
            half bed=0.;
            UNITY_BRANCH if(clay) {
                float2 pitch=street?(k==227?float2(.0733,.257):float2(.231,.106)):
                          (k==0?lmSolidPitch(id):lmFacingPitch(k,base));
                float2 hw=street?float2(.0013,.0014):
                           (k==0?(id==1?.0016:.00216).xx:float2(.00185,.0016));
                lmFiring177(uv+(street?float2(.048,.065):0.),pitch,px,hw,layer,localTint,localR,delta,bed);
            }
            bool foyer=p.x> -19. && p.x<44. && p.z> -68. && p.z< -34. && p.y>3.5 && p.y<8.4;
            half exposed=paint && (foyer||room||k==209)?.145:(room||porcelain||polish)?.35:1.;
            half fineScale=panel?.39:porcelain?.41:clay?.52:paint?.63:polish?.58:tar?.83:.73;
            half broadScale=(panel?.31:clay?.39:paint?.49:polish?.48:tar?.95:.67)*exposed;
            half tilt=glazed?(panel?.51:.62):paint?.61:polish?.59:tar?.63:.72;
            delta+=layer.rg*tilt+wide.rg*domain*(paint?.25:glazed?.16:polish?.072:.36);
            localR+=.5*(layer.b*fineScale+wide.b*(glazed?.58:polish?.39:paint?.43:.81))+.053*edge;
            half luma=layer.a*(.82*fineScale)+wide.a*(.82*broadScale);
            // Mineral binder near runoff grows darker and slightly warmer than kiln glaze.
            half grime=exposed*saturate(.145+edge+.54*bed)*saturate(.26-2.9*wide.a+1.6*layer.b);
            half warm=(wide.b*.18+layer.a*.095)*(glazed?.45:paint?.55:1.);
            localTint*=(1.+luma+warm*half3(.46,.04,-.48))*(1.-grime*half3(.071,.095,.131));
            b*=lerp(half3(1.,1.,1.),clamp(localTint,.51,1.47),nearDetail);
            r=clamp(r+nearDetail*localR,.156,.966);
            slope+=delta*nearDetail;
            UNITY_BRANCH if(k==210 && abs(p.z+282.313)<.009 && p.x>-19.959 && p.x< -8.078 && p.y>.049 && p.y<2.06936){
                float row=floor((p.y-.5505)*(1./.25264));
                float col=floor((p.x+14.92291)*(1./1.67576)+frac(row*.5));
                half slab=sin(col*(18.97+row)+row*52.767);
                half body=.984+slab*.069+wide.a*.436+layer.a*.486;
                half rust=saturate(.172+.327*sin(col*4.123+row*2.398)+wide.a*.329);
                b*=lerp(half3(1.,1.,1.),body*(half3(.977,1.,1.026)+rust*half3(.146,.05,-.131)),nearDetail);
                r=clamp(r+nearDetail*(slab*.035+.109*layer.a+.071),.156,.966);
            }
            state.sky=nearDetail*(glazed?.65:polish?.41:.89);
            state.retention=nearDetail*saturate(.48-1.92*wide.a+1.36*wide.b+.77*layer.b+.34*edge);
            state.pore=nearDetail*(tar?.86:road?.91:polish?.44:0.);
        }
        // Terrain dated to the Blender origin. Only the sampled contact at the
        // base of an exterior finish can carry the staining, never a whole storey.
        UNITY_BRANCH if(state.sky>0. && p.y<1.27 && p.y> -1.16 && !polish && !room &&
                        (clay||panel||paint||tar||road||(k==0&&(id==30||id==34)))){
            half4 site=_LM177Apron.SampleGrad(sampler_Grass,saturate((p.xz+float2(192.,320.))/512.),floorDx,floorDy);
            half dz=p.y-(site.x*2.4-1.2);
            half enabled=saturate(site.x*16.-1.28)*nearDetail;
            half damp=state.retention;
            half foot=saturate(2.72-4.*abs(n.y))*saturate(5.*dz+1.)*saturate(.797+damp*.63-1.72*dz);
            half walk=saturate(n.y*4.-2.5)*saturate(1.18-5.18*abs(dz));
            half mass=saturate(dot(site.yzw,half3(.564,.852,.476)));
            half ground=foot*(mass*.734+.314)+walk*mass;
            half stain=ground*enabled*(damp*.797+.357);
            half salt=enabled*site.y*walk*(1.-damp);
            b*=1.+half3(-.156,-.169,-.221)*stain+half3(.045,.051,.013)*salt;
            r=clamp(r+.067*stain+.058*salt,.156,.966);
            half humid=enabled*walk*site.w;
            state.retention=saturate(state.retention+.294*humid+.094*stain);
            state.pore=saturate(state.pore+.23*humid);
        }
    }
    return state;
}
#undef LM177_SAMPLE
