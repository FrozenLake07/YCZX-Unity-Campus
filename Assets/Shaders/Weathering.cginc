// Small-scale mineral finish and sealed expansion joints on poured hardscape.
// Horizontal concrete has the same source colour as some walls. Select only its
// exposed grade surfaces. Existing stone inlays and threshold strips keep their UVs.
float speckle(float2 cell){
    float3 p=frac(cell.xyx*float3(.1031,.11369,.13787));
    p+=dot(p,p.yzx+19.19);
    return frac((p.x+p.y)*p.z);
}
void concreteDetail(float2 uv,inout half3 albedo,inout half2 slope,inout half rough){
    float2 divided=uv/float2(2.81,3.34);
    float tonality=speckle(floor(divided));
    float2 t=frac(divided+.5)-.5;
    float2 edge=t*float2(2.81,3.34);
    float2 derivative=fwidth(uv);
    float feather=max(.002,dot(derivative,float2(.4,.4)));
    float seam=min(abs(edge.x),abs(edge.y));
    float cut=1.-smoothstep(.0013,.004+feather,seam);
    float weather=1.-smoothstep(.001,.054+feather,seam);
    half3 sand=LM_WRAP(_Cement,uv*.14897).rgb;
    half grit=LM_WRAP(_Chips,uv*.793).r-.508;
    half roughness=LM_WRAP(_MortarRough,uv*.338).r;
    half masonry=LM_WRAP(_Plaster,uv*.35).g;
    float fade=1.-smoothstep(.02,.144,feather);
    albedo=lerp(albedo,sand*1.45,.55);
    albedo*=.876+tonality*.064+.149*masonry+.513*grit;
    albedo*=1.-(.349*cut+.069*weather)*fade;
    slope=(LM_WRAP(_PlasterNormal,uv*.349).rg-.5)*.724
           -sign(edge)*(1.-smoothstep(.002,.008+feather,abs(edge)))*fade*.129;
    rough=clamp(.3+.622*roughness,.46,.87);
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
