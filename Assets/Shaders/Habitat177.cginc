// Campus ground. 25 cm/pixel for the environment mask, 0.48 mm and 1.82 mm
// for the two litter projections. The colour, opaque and data paths are separate.
UNITY_DECLARE_TEX2D_NOSAMPLER(_LM177Habitat);
UNITY_DECLARE_TEX2D_NOSAMPLER(_LM177Litter);
void lmHabitat177(float3 p,float3 n,half3 baseColour,int k,float dist,
                  inout half3 col,inout half rough,inout half2 slope) {
    float2 gx=ddx(p.xz),gy=ddy(p.xz);
    UNITY_BRANCH if(p.y<=-.788 || p.y>=1.37 || ((n.y<=.47 || dist>=92.) && k!=208))return;
    bool turf=k==1||k==13;
    bool soil=k==35||(k==0 && (lmColour(baseColour,float3(79,68,54))||lmColour(baseColour,float3(89,72,54))||
               lmColour(baseColour,float3(85,84,47))));
    bool sakura=(k>=20 && k<=23 && _LMSeason<.5 && p.x>24.7 && p.x<50.1 && p.z> -13.3 && p.z< -7.5);
    bool autumn=(k==2 || k==41) && p.x> -143. && p.x< -15. && p.z> -164.8 && p.z< -145. && _LMSeason>1.5 && _LMSeason<2.5;
    bool bronze=(k==208 && abs(p.x)<4.29 && abs(p.z+174.39)<2.934 && p.y<.62 && p.y> -.14);
    if(bronze){
        // Trimmed, chartreuse tips around the bronze vessel, photographed from the junction.
        half crest=smoothstep(.153,.294,p.y);
        half sunSide=saturate(.57+.39*n.y);
        // The raised bed crosses the old .35 m threshold. Carry the pale
        // flush continuously to the actual tips, keeping copper leaves distinct.
        half bronzeTip179=(_LMSeason>2.5?.22:1.)*crest*sunSide*saturate(1.+3.*(col.g-col.r));
        col=lerp(col,col*half3(1.31,1.169,.902)+half3(.031,.034,.001),bronzeTip179*.74);
        rough=lerp(rough,.456,bronzeTip179);
    }
    UNITY_BRANCH if((turf||soil||autumn||sakura) && p.y>-.788 && p.y<1.37 && n.y>.47 && dist<92.){
        float2 uv=(p.xz+float2(192.,320.))*(1./512.);
        half4 bed=_LM177Habitat.SampleGrad(sampler_Grass,saturate(uv),gx/512.,gy/512.);
        half range=1.-smoothstep(46.,91.,dist);
        float2 q=p.xz;
        UNITY_BRANCH if(turf||soil){
            float2 detail=(q+float2(3.73,-.342))*1.263;
            half3 loam=_SoilBase.SampleGrad(sampler_Grass,detail,1.263*gx,1.263*gy).rgb;
            half2 earth=_SoilNormal.SampleGrad(sampler_Grass,detail,1.263*gx,1.263*gy).rg-.5;
            half variation=saturate(.11+3.48*loam.g);
            half mottle=valueNoise(q*.464);
            half thread=valueNoise(q*2.79+.06*mottle);
            half root=saturate(bed.r*(.733+.474*variation+.228*thread));
            half value=dot(col,half3(.24,.65,.11));
            half3 mulch=clamp(loam*half3(.71,.823,.782),.011,.238);
            half3 patch;
            half shade;
            if(turf){
               // A compacted edge, a variegated mid-band and deeper blades below the tree.
               half3 natural=lerp(col,value*half3(.98,1.055,.674),.18+.131*mottle);
               if(_LMSeason>2.5)natural=col;
               half under=saturate(.75*bed.g+.12*thread);
               natural*=lerp(half3(1.085,.993,.968),half3(.949,.94,1.028),under);
               natural*=.904+.163*mottle+.088*thread;
               half dry=saturate(.076+(.19+.54*root)*root+.085*mottle);
               half3 straw=lerp(value*half3(1.257,1.084,.576),mulch,.28+.61*root);
               patch=lerp(natural,straw,dry);
               shade=.185*bed.g+.076*root;
               slope=lerp(slope,earth*1.158,range*root*.61);
               rough=clamp(rough+range*(.11*(variation-.49)+.063*root-.052*bed.g),.394,.964);
            }else{
               half3 humus=mulch*half3(.884,.834,.78);
               half3 base=lerp(col,humus,k==35?.34:.705);
               patch=base*(.88+.139*variation+.15*mottle);
               shade=.289*bed.g+.111*root;
               slope=lerp(slope,earth*1.37,range*(k==35?.354:.818));
               rough=lerp(rough,.883-.15*variation,range*.743);
            }
            col=lerp(col,patch*(1.-shade),range);
        }
        // Ground-only pass. Never lay pigment through a wall or across an indoor slab.
        UNITY_BRANCH if((sakura||autumn) && p.y<-.289 && n.y>.91 && dist<38.){
            half density=autumn?bed.b:bed.a;
            const float2x2 spin=float2x2(.898794,.438371,-.438371,.898794);
            float pitch=autumn?3.72:.988;
            float2 occ=mul(spin,q)/pitch;
            float2 x=mul(spin,gx)/pitch,y=mul(spin,gy)/pitch;
            float2 leaf=float2(occ.x,frac(occ.y*2.)*.5+(autumn?.5:0.));
            half4 mark=_LM177Litter.SampleGrad(sampler_Grass,leaf,x,y);
            half cast=_LM177Litter.SampleGrad(sampler_Grass,leaf-float2(.00123,.000876),x,y).b;
            half variation=saturate(.34+.63*valueNoise(q*1.36));
            half load=saturate((density-.027)*1.29);
            half viable=smoothstep(mark.a-.195,mark.a+.21,load);
            half depth=lerp(viable,load,smoothstep(.0011,.009,max(length(x),length(y))));
            depth*=smoothstep(.027,.172,load)*(1.-smoothstep(15.,37.,dist));
            half fade=depth*mark.b;
            half c=saturate(mark.a*.92+.39*variation-.16);
            half3 plane=lerp(half3(.148,.046,.011),half3(.762,.396,.044),c);
            half3 cherry=lerp(half3(.642,.214,.338),half3(.989,.759,.836),c);
            col*=1.-.334*cast*depth;
            col=lerp(col,autumn?plane:cherry,fade*(autumn?.973:.937));
            half2 folded=mul(mark.rg*2.-1.,spin);
            slope=lerp(slope,folded*1.12,fade);
            rough=lerp(rough,autumn?.716-.153*c:.618+.091*c,fade);
        }
    }
}
