// A 3-D leaf field for the four clipped evergreen shrubs. The top four
// vertices are a conservative query rectangle, not surfaces. Both upright
// planes are culled in the near field. No extra mesh, draw or shadow proxy.
// One lookup serves every clump of a given source. Original Blender axes:
// x=first local baseline, y=other baseline, z=height, values in rest bounds.
#ifndef LM_LEAF_ENGINE_1710
#define LM_LEAF_ENGINE_1710
#if defined(LM_LEAF_CELLS_1710) && defined(SHADER_API_D3D11)
Texture2D<float4> _LM1710Leaf;
float4 row1710(int address) {
    return _LM1710Leaf.Load(int3(address&1023,address>>10,0));
}
float2 side1710(float2 axis) {return float2(-axis.y,axis.x);}
float3 direction1710(float3 d,float2 axis) {
    return float3(dot(d.xz,axis),dot(d.xz,side1710(axis)),d.y);
}
float3 world1710(float3 d,float2 axis) {
    float2 q=axis*d.x+side1710(axis)*d.y;
    return float3(q.x,d.z,q.y);
}
float extent1710(float3 v,float3 diam,float2 axis,float2 drift,float blend){
    float3 q=direction1710(v,axis);
    // Maximum support of a sheared box along the given view vector.
    float3 support=q*diam;
    support.z+=dot(v.xz,drift);
    float width=.553*dot(abs(support),float3(1.,1.,1.));
    // The last, sloped projection still has to fit during the fade.
    return blend>=1.?min(width,.574*length(support)):width;
}
void patch1710(Vin v,inout float3 p,inout VOut o,float seed){
    o.lmBase=0.;o.lmSpan=0.;o.lmLoad=0.;o.lmRock=0.;
    if(abs(v.lmBase.w)<.002 || _GroveMirror>.5)return;
    float3 centre=v.lmBase.xyz;
    float3 range=float3(abs(v.lmBase.w),v.lmSpan.z,abs(v.lmSpan.w));
    float size=max(range.x,max(range.y,range.z));
    // Keep one eye-space interval in both passes, including orthographic
    // directional shadows. A single per-pixel threshold resolves the overlap.
    float dist=distance(centre,_WorldSpaceCameraPos);
    float end=(_LMQuality<.5?5.9:(_LMQuality<1.5?8.2:10.1))*(.68+.40*size);
    float blend=1.-smoothstep(.65*end,end,dist);
    if(blend<=0.)return;
    o.lmLoad.z=blend;
    if(v.lmBase.w>0.){
        if(blend>.99999)o.coverage179=-1.;
        return;
    }
    float2 axis=v.lmSpan.xy;
    float wet=(1.+.58*_LMWet)*(1.-.61*_LMSnow);
    // The rest volume shears along the wind. A point at ground level
    // stays still and a point at maximum height moves by the whole drift.
    float2 draft=lmWind180(centre.xz,seed,_LMTest17)*(.036*wet)*min(range.z*1.9,1.);
    float phase=_Time.y*5.84-dot(centre.xz,float2(1.25,.88))+seed*5.17;
    float2 rock=float2(sin(phase),cos(phase))*min(1.,.72*wet)*(_LMTest17<1.5?1.:0.);
    o.lmBase=float4(centre,range.x);
    o.lmSpan=float4(axis,range.yz);
    int slot=(int)(v.tint.b*255.+.5);
    int kind=slot==43?0:slot==45?3:(v.lmSpan.w<0.?2:1);
    o.lmLoad=float4(draft,blend,1.+kind);
    o.lmRock=rock;
    // Project support in camera space. If the eye lies inside the bounding
    // box the rectangle simply spans the view. The hit depth, never the
    // rectangle depth, is committed by both colour and depth passes.
    float3 mid=centre+.5*float3(draft.x,0.,draft.y);
    float3 vc=mul(UNITY_MATRIX_V,float4(mid,1.)).xyz;
    float3 ext=float3(extent1710(UNITY_MATRIX_V[0].xyz,range,axis,draft,blend),
                      extent1710(UNITY_MATRIX_V[1].xyz,range,axis,draft,blend),
                      extent1710(UNITY_MATRIX_V[2].xyz,range,axis,draft,blend));
    float2 corner=step(.5,frac(v.uv.xy*4.));
    float2 low=vc.xy-ext.xy,high=vc.xy+ext.xy;
    float2 plane=lerp(low,high,corner);
    float z=vc.z;
    if(abs(UNITY_MATRIX_P._m33)<.5) {
        float d=-vc.z;
        float dn=max(.002,d-ext.z),df=max(.003,d+ext.z);
        if(df<=.004)o.coverage179=-1.;
        z=-max(d,_ProjectionParams.y+.023);
        float2 mn=min(low/dn,low/df),mx=max(high/dn,high/df);
        plane=clamp(lerp(mn,mx,corner),-9.,9.)*(-z);
    }
    p=mul(UNITY_MATRIX_I_V,float4(plane,z,1.)).xyz;
}
struct Ray1710 {
    float3 start,dir;
    float3 eye,v;
};
Ray1710 ray1710(VOut i){
    Ray1710 ray;
    bool parallel=abs(UNITY_MATRIX_P._m33)>.5;
    float3 d=parallel?-UNITY_MATRIX_V[2].xyz:normalize(i.ws-_WorldSpaceCameraPos);
    float3 eye=parallel?i.ws-3.*d:_WorldSpaceCameraPos;
    float2 axis=i.lmSpan.xy;
    float3 inv=rcp(float3(i.lmBase.w,i.lmSpan.zw));
    float3 org=eye-i.lmBase.xyz;
    // Invert the ground-anchored bend. A unit shift of the ray parameter
    // still measures one world metre, even for a nonuniformly scaled bed.
    org.xz-=i.lmLoad.xy*(org.y*inv.z+.5);
    ray.start=.5+direction1710(org,axis)*inv;
    ray.eye=eye;ray.v=d;
    d.xz-=i.lmLoad.xy*(d.y*inv.z);
    ray.dir=direction1710(d,axis)*inv;
    return ray;
}
struct Hit1710 {float t;int key;float2 uv;float boundary;};
Hit1710 scan1710(Ray1710 ray,int kind,float2 rock){
    Hit1710 h;
    h.t=1.e6;h.key=-1;h.uv=0.;h.boundary=0.;
    float3 ro=ray.start,rd=ray.dir;
    float3 sn=2.*step(0.,rd)-1.;
    float3 inv=sn/max(1.e-8,abs(rd));
    float3 a=(-.052-ro)*inv,b=(1.052-ro)*inv;
    float3 t0=min(a,b),t1=max(a,b);
    // Bound every hit of the four attached prototypes before visiting
    // the padded grid. With full flutter the measured encasing radius is
    // at most 0.56550. Keep a .008 margin in normalized unit-cube coordinates.
    float3 offset=ro-.5;
    float inv2=rcp(max(1.e-13,dot(rd,rd)));
    float centreT=-dot(offset,rd)*inv2;
    float3 nearest=offset+centreT*rd;
    float r2=.574*.574-dot(nearest,nearest);
    if(r2<=0.)return h;
    float halfLen=sqrt(r2*inv2);
    float t=max(max(0.,centreT-halfLen),max(t0.x,max(t0.y,t0.z)));
    float farT=min(centreT+halfLen,min(t1.x,min(t1.y,t1.z)));
    if(t>=farT)return h;
    const float stepSize=1.104/14.;
    int3 cell=(int3)clamp((ro+t*rd+.052)/stepSize,0.,13.);
    float3 boundary=((cell+step(0.,rd))*stepSize-.052-ro)*inv;
    float3 delta=stepSize*abs(inv);
    int previous=0;
    int3 arrived=int3(rd.x>=0.?32768:65536,rd.y>=0.?131072:262144,rd.z>=0.?524288:1048576);
    // Static maximum is GRID*3. No history buffer or temporal accumulation.
    [loop] for(int k=0;k<42;k++){
        float4 head=row1710(kind*2744+cell.z*196+cell.y*14+cell.x);
        int address=(int)head.x;
        int count=(int)head.y;
        float4 candidates=0.;
        [loop]for(int j=0;j<count;j++){
            if((j&3)==0)candidates=row1710(address++);
            int id=(int)candidates.x;
            candidates=candidates.yzwx;
            // Only skip when the cell just visited contained this leaf.
            // Adjacent cells share complete, unbounded ray tests, so its
            // earliest intersection has already been recorded.
            if((id&previous)!=0)continue;
            id&=32767;
            float4 centre=row1710(id);
            float4 u=row1710(id+1);
            float4 v=row1710(id+2);
            float4 face=row1710(id+3);
            // A hinged leaf, folded along its midrib. Solve the two half
            // planes as a pair, including views under the leaf and grazing
            // rays. Bend is zero at the midrib and both ends. The full
            // displacement stays below the padding in the immutable grid.
            float2 motion=float2(u.w,v.w);
            float age=frac(centre.w);
            float flutter=.68*dot(rock,motion);
            float ridge=(.67+.34*age)*length(motion);
            float3 n=face.xyz-u.xyz*flutter;
            float3 r=ro-centre.xyz;
            float first=flutter-dot(n,r),velocity=dot(n,rd);
            float y0=dot(v.xyz,r),dy=dot(v.xyz,rd);
            float x0=dot(u.xyz,r),dx=dot(u.xyz,rd);
            float2 fold=float2(ridge,-ridge);
            float2 den=velocity+fold*dy;
            float2 tPair=(first-fold*y0)/(abs(den)>1.e-8?den:1.e-8);
            float2 xp=x0+tPair*dx;
            float2 yp=y0+tPair*dy;
            float2 xx=xp*xp;
            float2 edge=xx+yp*yp*(1.+.27*max(0.,xp+.17)+xx*max(.095,.89+.79*xp+.38*age));
            float2 dist=(yp*float2(1.,-1.)>=0. && tPair>=0. && edge<1. && abs(den)>1.e-8)?tPair:1.e6;
            float at=min(dist.x,dist.y);
            if(at<h.t){
                bool left=dist.x<=dist.y;
                h.t=at;h.key=id;
                h.uv=left?float2(xp.x,yp.x):float2(xp.y,yp.y);
                h.boundary=left?edge.x:edge.y;
            }
        }
        float next=min(boundary.x,min(boundary.y,boundary.z));
        if(h.t<=next || next>=farT)break;
        // In a tie step one axis at a time. Cells are conservatively padded.
        int3 go=boundary.x<=next?int3(1,0,0):boundary.y<=next?int3(0,1,0):int3(0,0,1);
        previous=go.x*arrived.x+go.y*arrived.y+go.z*arrived.z;
        cell+=go*(int3)sn;
        boundary+=delta*go;
        if(any(cell<0)||any(cell>=14))break;
    }
    return h;
}
float surface1710(float3 p,bool shadowPass) {
    float4 loc=UnityWorldToClipPos(p);
    if(shadowPass && abs(UNITY_MATRIX_P._m33)>.5)loc=UnityApplyLinearShadowBias(loc);
    float depth=loc.z/loc.w;
    clip(min(depth,1.-depth));
    return depth;
}
// The far projection can keep using the same upper quad during the fade.
// It is evaluated analytically on this ray and writes the sloped surface depth.
float3 cap1710(Ray1710 ray,out float2 uv){
    float3 d=ray.dir,r=ray.start-.5;
    float2 g=float2(.064,.103)/.963;
    float t=(.117+dot(g,r.xy)-r.z)/(d.z-dot(g,d.xy));
    float2 q=(r.xy+d.xy*t)*(.913/.963);
    clip(min(t,.479-max(abs(q.x),abs(q.y))));
    uv=q+.5;
    return ray.eye+t*ray.v;
}
#endif
#endif
