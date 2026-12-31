#ifndef LUMING_GROVE
#define LUMING_GROVE
float _GroveRange, _GroveMirror, _LMGardenReady, _LMPinesReady;
float _LMShrubReady, _LMBarkReady, _LMTreeShade;
float4 _LMTreeEye;
float _LMTest17;

// Diagnostic lighting uses the same two world directions as Surfaces.
// It runs after object / leaf masking and before atmospheric compositing.
half4 foliageCheck(int qa,half3 n,half shadow) {
    if(qa==11) {
        half ray=saturate(dot(n,_WorldSpaceLightPos0.xyz));
        half3 col=.38*(half3(.40,.43,.48)+_LightColor0.rgb*ray*shadow);
        return half4(col,1.);
    }
    half3 sun=half3(qa==12?-.8660254:.8660254,.30,-.40);
    half ray=saturate(dot(n,sun));
    return half4(ray,ray,ray,1.);
}

// P27. This one instanced tree has a first fork just above its whitewash.
// Mirror the editable GN modifier. The rest of the 196 instances share the
// original UVs and shape. The lowered branch blends into the upper crown.
bool bankWhiteTree(float2 root){
    return all(abs(root-float2(27.559,-217.034))<.002);
}
float bankHeight(float h){
    return -.51*smoothstep(0.,1.4,h)*(1.-smoothstep(1.4,3.05,h));
}
float bankSlope(float h){
    float2 u=saturate((h-float2(0.,1.4))/float2(1.4,1.65));
    return 1.-3.06*dot(u*(1.-u),float2(1./1.4,-1./1.65));
}
// P22, P23. Only the original two planted rows along the west avenue have
// these colours. The gap at the southern stairs remains open.
bool westRow(float2 root){
    return root.x>=-139. && root.x<=-18. &&
           ((root.y>=-147.8 && root.y<=-147.)||(root.y>=-163.23 && root.y<=-162.2));
}
half westBank(float2 p){
    return smoothstep(0.,1.5,min(p.x+141.,-16.-p.x))*
           (1.-smoothstep(1.38,2.11,abs(abs(p.y+155.)-8.59)));
}
// Mirrors LM · 西门向道心展枝. 6.2 m is clear of the highest lamp.
// The six trees bordering the southern stair have overhanging limbs visible
// from both P22 and P23. The same limits are used for Blender and for all
// camera and depth passes. No additional stem occupies the stair opening.
bool stairCrown(float2 root){
    return westRow(root)&&root.x< -79.&&root.x>=(root.y> -155.?-108.:-116.);
}
// x: lateral shift. y,z: derivatives with respect to height and northing.
float3 westBend(float2 root,float3 p){
    if(p.y<=6.2 || root.x< -116. || root.x> -24. || !westRow(root))return 0.;
    float x=root.x;
    float d=root.y> -155.?-1.:1.;
    float a=d<0.?(x< -108.?0.:x< -102.?1.65:x< -94.?2.75:x< -86.?2.68:
                   x< -79.?2.12:x< -55.?2.29:x< -47.?2.06:x< -42.?1.42:x< -31.?.79:.21):
                 (x< -100.?1.87:x< -79.?2.25:x< -57.?2.37:x< -49.?1.82:
                   x< -42.?2.69:1.93);
    float2 span=x< -79.?float2(1.94,3.70):float2(2.95,4.90);
    // LM179 L29 lamp crown. Share the same bounded offset and derivatives for the
    // crown, wood, camera depth, shadows and the far canopy card.
    if(all(abs(root-float2(-38.080,-162.349))<.002)){
        a=0.74;span.x=1.84;
    }
    float2 t=saturate((float2(p.y,d*(p.z-root.y))-float2(6.2,1.4))/span);
    float2 mask=t*t*(3.-2.*t);
    float2 slope=6.*t*(1.-t)/span;
    return a*float3(d*mask.x*mask.y,d*slope.x*mask.y,mask.x*slope.y);
}
float westReach(float2 root,float3 p){ return westBend(root,p).x; }
half3 westLeaf(half3 base,float2 root,float3 ws,half seed,half varied,half top){
    if(_LMSeason<=1.5 || _LMSeason>=2.5 || !westRow(root))return base;
    // Green, amber, copper. Gradual change across a bough, sharper changes
    // between neighbours. Shoot-scale variation remains stable with motion.
    float treeWave=sin(root.x*.54+root.y*.28);
    float patches=sin(ws.x*1.23+ws.y*1.97+seed*3.1)*sin(ws.z*2.1-ws.y*1.11);
    half south=step(root.y,-155.);
    half inner=smoothstep(56.,76.,-root.x);
    // LM179 west pigment
    half phase=lerp(lerp(.309,.781,south),lerp(.601,.503,south),inner);
    float limb=sin(ws.x*.67-ws.y*.87+seed*3.75)*cos(ws.z*.98+ws.y*.65);
    phase+=lerp(.124,.152,inner)*treeWave+.31*patches+.138*limb+
           .407*(varied-.5)+.137*(top-.5);
    half3 albedo=lerp(half3(.078,.111,.059),half3(.155,.169,.093),smoothstep(.01,.32,phase));
    albedo=lerp(albedo,half3(.339,.234,.116),smoothstep(.29,.52,phase));
    albedo=lerp(albedo,half3(.268,.145,.107),smoothstep(.53,.79,phase));
    albedo=lerp(albedo,half3(.211,.097,.083),smoothstep(.69,1.,phase));
    return lerp(base,albedo*(.819+.302*varied+.083*seed),.879);
}
// The card and the solid tree share a root. Compute the same transition in
// both vertex programs. This is constant across a tree, even on a wind gust.
float groveWeight(float2 root){
    float h=max(0.,_WorldSpaceCameraPos.y-(_LMQuality>1.5?40.:6.));
    float d=length(float3(root-_WorldSpaceCameraPos.xz,h));
    // A shorter cross-fade keeps the silhouette solid as the player passes
    // a trunk. Four-metre trunks no longer show a persistent dotted outline.
    float reach=_GroveRange>41. && westRow(root)?(stairCrown(root)?22.:3.):0.;
    float t=saturate((_GroveRange+reach-d)*(_LMQuality<.5?1.22:.39));
    return (t*t*(3.-2.*t))*(1.-_GroveMirror);
}
float groveShadowWeight(float2 root){
    return smoothstep(0.,2.7,_LMTreeShade-distance(root,_LMTreeEye.xz));
}
float stipple(float2 pixel){
    return .0005+.999*frac(52.982*frac(dot(floor(pixel),float2(.06711056,.00583715))));
}
float groveSeed(float2 root){
    float3 p=frac(root.xyx*float3(.1031,.11369,.13787));
    p+=dot(p,p.yzx+19.19);
    return frac((p.x+p.y)*p.z);
}
#include "Wind180.cginc"
float crownWind(float3 p){return lmCrown180(p,_LMTest17);}
half3 groveSky(half up){
    half3 sky=lerp(half3(.368,.434,.512),half3(.605,.656,.723),_LMCloud);
    sky*=lerp(half3(1,1,1),half3(.786,.697,.711),_Dusk);
    sky*=lerp(half3(1,1,1),half3(.100,.165,.254),_LMNight);
    return sky*(.87+.23*up);
}
half3 leafSeason(half3 baseCol,half seed,half patch){
    half3 col=foliage(baseCol,seed,1.);
    if(_LMSeason>1.5 && _LMSeason<2.5){
        // The photographed avenue has a mix of buff, yellow and persistent
        // olive patches. Do not turn every individual uniformly scarlet.
        half y=dot(baseCol,half3(.23,.68,.09));
        half t=saturate(.68*seed+.44*patch);
        half3 dry=lerp(half3(1.22,1.04,.47),half3(1.83,.858,.276),t);
        col=lerp(baseCol,y*dry,.52+.39*t);
    }
    // A plant-level tint remains consistent across near and distant LODs.
    half warm=seed*seed;
    col*=lerp(half3(.875,.941,1.023),half3(1.085,1.016,.920),warm);
    return lerp(col,dot(col,half3(.23,.68,.09)).xxx,.058);
}
#endif
