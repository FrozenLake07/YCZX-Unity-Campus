#ifndef LUMING_GROVE
#define LUMING_GROVE
float _GroveRange, _GroveMirror, _LMGardenReady;

// The card and the solid tree share a root. Compute the same transition in
// both vertex programs. This is constant across a tree, even on a wind gust.
float groveWeight(float2 root){
    float h=max(0.,_WorldSpaceCameraPos.y-6.);
    float d=length(float3(root-_WorldSpaceCameraPos.xz,h));
    // A shorter cross-fade keeps the silhouette solid as the player passes
    // a trunk. Four-metre trunks no longer show a persistent dotted outline.
    float t=saturate((_GroveRange-d)*(_LMQuality<.5?1.22:.56));
    return (t*t*(3.-2.*t))*(1.-_GroveMirror);
}
float stipple(float2 pixel){
    return .0005+.999*frac(52.982*frac(dot(floor(pixel),float2(.06711056,.00583715))));
}
float groveSeed(float2 root){
    float3 p=frac(root.xyx*float3(.1031,.11369,.13787));
    p+=dot(p,p.yzx+19.19);
    return frac((p.x+p.y)*p.z);
}
// Wind stays inside the X-only clearance reserved along cropped facades.
float crownWind(float3 p){
    float a=_Time.y*1.39+dot(p.xz,float2(.38,.81));
    float b=_Time.y*.68+dot(p.xz,float2(.52,-.19))+.41*p.y;
    return .68*sin(a)+.32*sin(b);
}
half3 groveSky(half up){
    half3 sky=lerp(half3(.368,.434,.512),half3(.605,.656,.723),_LMCloud);
    sky*=lerp(half3(1,1,1),half3(.786,.697,.711),_Dusk);
    sky*=lerp(half3(1,1,1),half3(.100,.165,.254),_LMNight);
    return sky*(.87+.23*up);
}
half3 leafSeason(half3 baseCol,half seed,half patch){
    half3 col=foliage(baseCol,seed,1.);
    if(_LMSeason<.5){
        half flowers=smoothstep(.77,.98,seed)*smoothstep(.45,.97,patch);
        col=lerp(col,half3(.651,.381,.355),.47*flowers);
    }
    // A plant-level tint remains consistent across near and distant LODs.
    half warm=seed*seed;
    col*=lerp(half3(.875,.941,1.023),half3(1.085,1.016,.920),warm);
    return lerp(col,dot(col,half3(.23,.68,.09)).xxx,.058);
}
#endif
