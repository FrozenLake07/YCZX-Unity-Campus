// Small-scale mineral finish and sealed expansion joints on poured hardscape.
// Horizontal concrete has the same source colour as some walls. Select only its
// exposed grade surfaces. Existing stone inlays and threshold strips keep their UVs.
float speckle(float2 cell){
    float3 p=frac(cell.xyx*float3(.1031,.11369,.13787));
    p+=dot(p,p.yzx+19.19);
    return frac((p.x+p.y)*p.z);
}
// The shared footprint integral is defined in Facings.cginc.
float2 lmJoint(float2 uv,float2 pitch,float2 halfWidth,out float2 bevel);
void concreteDetail(float2 uv,inout half3 albedo,inout half2 slope,inout half rough){
    float2 pitch=float2(2.81,3.34);
    float2 tile=uv/pitch;
    float tone=speckle(floor(tile))-.5;
    float2 bevel;
    float2 lineCoverage=lmJoint(uv,pitch,float2(.0025,.0025),bevel);
    half joint=lineCoverage.x+lineCoverage.y-lineCoverage.x*lineCoverage.y;
    half3 sand=LM_WRAP(_Cement,uv/6.713).rgb;
    half grit=LM_WRAP(_Chips,uv*.793).r-.508;
    half binder=LM_WRAP(_MortarRough,uv*.5).r-.768;
    half masonry=LM_WRAP(_Plaster,uv*.5).g-.368;
    albedo=lerp(albedo,sand*1.45,.55);
    albedo*=.961+tone*.064+.27*masonry+.623*grit;
    albedo*=1.-.411*joint;
    // Omit the scan's formwork joints (texture rows 221/750/1253/1735,
    // image origin at the top) but retain its measured fine surface.
    float2 grainUV=uv*.5;
    float2 maskUV=frac(grainUV);
    float stripY=abs(frac((maskUV.y-.139)*4.+.5)-.5)*.25;
    float stripX=min(abs(maskUV.x-.264),abs(maskUV.x-.725));
    half core=smoothstep(.019,.036,min(stripX,stripY));
    half2 cast=LM_WRAP(_MortarNormal,grainUV).rg-.5;
    half2 pores=LM_WRAP(_PlasterNormal,grainUV).rg-.5;
    slope=lerp(pores,cast,.79*core)*.94+bevel*.149;
    rough=clamp(.776+.86*binder+.33*grit+.095*joint,.62,.92);
}
float2 dropWave(float2 u,float time){
    float2 tile=floor(u);
    float seed=speckle(tile);
    float t=frac(time+seed);
    float2 q=frac(u)-.5+(float2(seed,frac(seed*38.42))-.5)*.383;
    float ran=length(q);
    float edge=ran-.306*t;
    float ridge=cos(edge*85.)*exp2(-edge*edge*570.)*smoothstep(.005,.075,t)*(1.-t);
    return q*(ridge/max(.016,ran));
}
half2 pavementWater(float2 p,float d){
    float time=_Time.y;
    float2 wind=float2(sin(dot(p,float2(6.2,15.3))+time*.7),sin(dot(p,float2(-15.,3.))*2.2-time));
    float2 wash=dropWave(p*5.51,time*2.61)+dropWave(p.yx*7.91+.121,time*2.973).yx*.67;
    return (wash*.168+wind*.016)*(1.-smoothstep(4.,14.,d));
}
