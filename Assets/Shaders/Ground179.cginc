// Surfaces shared with the native master. These fields are *data* with
// mipmaps, not sRGB. XY is signed slope + .5, B absolute perceptual
// roughness, A signed relative diffuse / 1.46 + .5. Trace uses a coverage A.
Texture2DArray _LM177Layers;
half4 lmBedSample(float2 st, float layer){
    return _LM177Layers.SampleGrad(sampler_Grass,float3(st,layer),ddx(st),ddy(st));
}
half4 lmGrain179(float2 pos, float layer){
    return lmBedSample(pos,layer)-half4(.5,.5,0.,.5);
}
void lmAsphalt(float2 uv,inout half3 colour,out half rough,out half2 slope){
    // A seamless 3 m course under the aggregate, not another crack every
    // 3 metres. Both orientations are sampled in the same world space.
    float2 st=uv/3.;
    float2x2 spin=float2x2(.8,-.6,.6,.8);
    half4 a=lmGrain179(st,23.);
    half4 b=lmGrain179(mul(spin,st)+float2(.233,.704),23.);
    half4 chip=lmGrain179(uv/.915,22.);
    half dust=LM_WRAP(_SoilBase,uv*.073).r;
    half blend=.16+.68*valueNoise(uv*.241);
    half variation=valueNoise(uv*.067)-.5;
    half4 body=lerp(a,b,blend);
    half2 form=lerp(a.xy,mul(transpose(spin),b.xy),blend);
    half coarse=clamp(.921+1.1*dust+.113*variation+1.328*body.a,.587,1.44);
    colour*=half3(.965,.981,1.)*coarse*clamp(1.+1.358*chip.a,.348,1.62);
    slope=1.14*form+.844*chip.rg;
    rough=clamp(chip.b+.73*(body.b-.811)+.034*variation,.55,.948);
}
void lmFlamed179(float2 uv,half density,inout half3 colour,out half rough,out half2 slope){
    half4 stone=lmGrain179(uv/.787,24.);
    half4 body=lmGrain179(uv/1.661,26.);
    half3 shift=half3(1.+.114*body.a,1.+.051*body.a,1.-.073*body.a);
    half luma=clamp(1.+(density>1.?1.9:1.68)*stone.a*density+.856*body.a,.267,1.752);
    colour*=luma*shift;
    slope=density*stone.rg+body.rg*.529;
    rough=clamp(stone.b+.37*(body.b-.72),.471,.937);
}
// Narrow straight joints are integrated over the screen-space footprint.
// Prevent a vertical seam projecting down onto the landing, or through a
// return where the projection is nearly parallel to a slab edge.
half lmCutLine179(float d, float px, float radius){
    px=max(px,.00008);
    return saturate((min(d+.5*px,radius)-max(d-.5*px,-radius))/px);
}
void lmStage179(float3 p,float2 uv,half3 n,inout half3 colour,out half rough,out half2 slope){
    lmFlamed179(uv,.766,colour,rough,slope);
    // Ends follow the actual curved string. The last tread is slightly
    // shorter. Wrap the joints around the two rounded noses.
    float2 q=float2(p.x+1.4925,p.z-35.313);
    float off=max(0.,abs(q.x)-4.679);
    float arc=atan2(off,max(.003,-q.y));
    float along=min(4.679,abs(q.x))+arc*2.329;
    float d=(frac(along/1.16975+.5)-.5)*1.16975;
    float px=max(fwidth(along),.0001);
    half cut=lmCutLine179(d,px,.0029);
    half lip=lmCutLine179(d,px,.0085)-cut;
    half face=1.-smoothstep(.014,.08,px);
    half s=(floor(along/1.16975)+step(0.,q.x)*7.);
    half rng=frac(s*3.714+.24)-.5;
    half wear=1.-smoothstep(.011,.042,abs(frac(p.y/.145+.5)-.5)*.145);
    half top=smoothstep(.28,.95,n.y);
    half back=1.-smoothstep(35.225,35.355,p.z);
    half damp=1.-smoothstep(.012,.304,p.y);
    colour*=lerp(half3(1.19,1.099, .992),half3(.95,.812,.691),top)*(.882+.054*wear+.12*top+.084*rng*face-.081*damp);
    colour*=1.-back*(.674*cut+.095*lip);
    rough=clamp(rough+.167*cut-.104*wear*top+.093*damp,.319,.933);
    float2 axis=float2(sign(q.x)*cos(arc),-sin(arc));
    float2 turn=abs(n.y)>.5?axis:float2(abs(n.x)>abs(n.z)?-sin(arc):sign(q.x),0.);
    slope-=turn*(.218*sign(d)*lip*face*back);
}
void lmMemorial179(float3 p,float2 uv,half3 n,inout half3 colour,inout half r,inout half2 slope,inout half f0){
    // North-facing stone relief in the teaching court and its two tablets.
    // Keep the real joints between meshes, with a small exposed arris.
    bool school=p.z>34.54&&p.z<35.98&&abs(p.x+1.4925)<8.164&&p.y<3.61;
    bool base=abs(p.x)<4.21&&abs(p.z+174.39)<2.81&&p.y<1.094;
    UNITY_BRANCH if(base||school){
        half4 mineral=lmGrain179(uv/.787,24.);
        half4 stone=lmGrain179(uv/1.033,25.);
        bool tablet=school && abs(p.x+1.4925)<6.025 && p.y>.554 && p.y<3.17;
        half fresh=base?1.:tablet?.236:.444;
        colour*=clamp(1.+fresh*(1.378*mineral.a+.592*stone.a),.331,1.491);
        slope+=fresh*(.696*mineral.rg+.193*stone.rg);
        r=clamp(r+.109+.35*(mineral.b-.685)+.18*(stone.b-.58),.355,.872);
        if(school && n.z<-.92){
            bool mid=abs(p.x+1.4925)<4.107 && p.z>35.517 && p.y>.571 && p.y<2.494;
            bool wing=abs(p.x+1.4925)>6.005 && p.z>34.709 && p.z<34.753 && p.y>.461 && p.y<3.289;
            float2 q=float2(p.x+1.4925,p.y-(mid?1.5355:1.876));
            if(wing)q.x=abs(q.x)-7.052;
            float2 pitch=mid?float2(.5862857,.9565):float2(1.061,1.411);
            float2 off=(frac(q/pitch+.5)-.5)*pitch;
            float2 fw=max(fwidth(p.xy),.00012);
            float h=mid?.00215:.0038;
            half seam=max(lmCutLine179(off.x,fw.x,h),lmCutLine179(off.y,fw.y,h));
            colour*=1.-((mid||wing)?.434:0.)*seam;
        }
        // Corrected orthographic pigment coverage, recovered only on the two
        // central stones from the campus photograph. No invented lettering.
        UNITY_BRANCH if(base && p.z< -176.02 && abs(p.x)<.955 && p.y>.247 && p.y<.759 && n.z<-.8){
            half4 trace=lmBedSample(float2(p.x,p.y-.503)/2.18+.5,30.);
            half pigment=trace.a;
            colour=lerp(colour,half3(.568,.347,.109)*(1.+.61*stone.a),pigment*.893);
            slope+=trace.xy-.5;
            r=clamp(r+.81*(trace.z-.5),.302,.9);
            f0+=.087*pigment;
        }
    }
}
