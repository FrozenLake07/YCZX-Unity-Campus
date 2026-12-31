// Poly Haven Oak Veneer 01. A finished reading surface has no breaks between
// outdoor planks. Use the same diffuse, height-derived normal and pore mask.
UNITY_DECLARE_TEX2D_NOSAMPLER(_VeneerBase);
UNITY_DECLARE_TEX2D_NOSAMPLER(_VeneerNormal);
// A metric tangent space for the sloped wing, shared by the two bent
// leaves, the tall partition and the reflected slots of the ceiling.
float2 lmStudyAxes(float2 p) {
    return float2(p.x-p.y,p.x+p.y)*.707106781;
}
float2 lmStudyPlan(float3 p) {
    return lmStudyAxes(p.xz-float2(40.0837814,-49.13999282));
}
float2 lmOakCoordinates(int k,float3 p,half3 n){
    float2 xy=lmStudyPlan(p);
    float h=p.y-12.164;
    // Both components are assigned on every path, including surface charts
    // clipped at grazing angles by the shadow passes.
    float2 wood=xy;
    if(k==247){
        bool first=1.7320508*xy.x+xy.y<=0.;
        float s=first?1.:-1.;
        float2 radial=xy-s*float2(.75,-1.2990381);
        float phase=atan2(radial.y,radial.x)-(first?2.0943951:-1.04719755);
        if(phase<-.1)phase+=6.2831853;
        wood=float2(abs(n.y)>.65?s*(length(radial)-1.50):h-.75,-s*phase*1.50);
    }else if(k<247){
        bool horizontal=k==245;
        wood=horizontal?xy.yx:xy;
        if(abs(n.y)<.65){
            float2 face=abs(lmStudyAxes(n.xz));
            if(horizontal==(face.x>face.y))wood.y=wood.x;
            wood.x=h;
        }
    }else{
        float2 axis=(k==249 || k==251)?float2(0,1):float2(1,0);
        if(k==252)axis=float2(-.70710678,.70710678);
        float across=dot(p.xz,float2(axis.y,-axis.x));
        wood=float2(across,dot(p.xz,axis));
        if(abs(n.y)<.66){
            if(abs(dot(n.xz,axis))>.65)wood.y=across;
            wood.x=p.y+.051;
        }
    }
    return float2(.23,.1)+wood*float2(1./.954,1./1.832);
}
void lmVeneer(int k,float3 p,half3 n,half3 v,inout float2 grainUV,inout half3 b,
        inout half rough,inout half2 slope,inout half f0,inout half3 indirect){
    if(k==248){
        float2 q=p.xz+float2(.27,.76)*p.y;
        half pores=LM_ROUGH(8,q*13.1).r-.51;
        b*=.978+.21*pores;
        rough=clamp(.466+pores*.24,.303,.688);f0=.035;
        slope=(LM_WRAP(_PlasterNormal,q*5.2).rg-.5)*.173;
        return;
    }
    float2 q=lmOakCoordinates(k,p,n);
    grainUV=q.yx*float2(1.832,.954);
    half3 base=LM_WRAP(_VeneerBase,q).rgb;
    half2 raw=LM_WRAP(_VeneerNormal,q).rg-.5;
    half mask=LM_ROUGH(9,q).r;
    half3 oak=clamp(base*half3(2.797,4.78,10.274),.181,2.317);
    // A tinted, clear seal on the lectern and a paler, open-grain reading table.
    bool trim=k==250 || k==251;
    bool desk=k==249;
    half intensity=desk?.548:trim?.62:.724;
    if(k==247){
       // Pale laminated oak has pronounced rays and a satin topcoat.
       half flat=saturate(abs(n.y));
       intensity=lerp(.691,1.016,flat);
       half longGrain=LM_WRAP(_VeneerBase,float2(q.x*1.28,q.y*.341+.367)).r;
       oak*=clamp(1.+(longGrain-.353)*(.44+.87*flat),.735,1.228);
    }
    b*=max(.116,lerp(half3(1.,1.,1.),oak,intensity));
    if(desk)b*=half3(.782,.638,.574);
    if(k==252)b*=half3(.855,.827,.861);
    if(k<=247)b*=half3(.966,1.032,1.188);
    half up=saturate(n.y);
    slope=(k==245||k==250?raw.yx:raw)*(desk?.92:trim?.81:1.14);
    rough=clamp((desk?.324:trim?.36:.39)+.336*(mask-.53),.238,.532);
    f0=desk?.041:.037;
    half3 r=reflect(-v,n);
    half ray=smoothstep(.06,.47,r.y);
    half fres=pow(1.-saturate(dot(n,v)),4.);
    half bright=1.-_LMNight;
    half window=.12+.88*abs(r.z);
    indirect+=half3(.88,.942,1.)*bright*(.006+.08*fres)*window*up;
    indirect+=b*(up*.087+.028)*(.33+.67*bright);
    if(desk && up>.6){
        float depthSign=p.z>20. || (p.x> -18.116 && p.x<15.116)?1.:-1.;
        half glaze=pow(saturate(depthSign*r.z),3.);
        indirect+=half3(.048,.055,.065)*glaze*bright*ray;
    }
}
