#ifndef LM_TURN_HELPERS_178
#define LM_TURN_HELPERS_178
// Isolate the two analytic profiles in both passes. The unit head mesh
// has no shaft stream. Never interpret a default or inherited value as a rim.
#if defined(LM_SPHERE_178)
// Use camera-relative metres for the intersection. The float3 support is
// already on the view ray and near the surface, even far from world zero.
float4 lmBody178(){
    return float4(unity_ObjectToWorld._m03_m13_m23,
                  length(unity_ObjectToWorld._m00_m10_m20));
}
float lmShell178(float3 support,float3 direction,float4 body,float2 unused,out float3 hit,out float3 N){
    float3 q=(support-body.xyz)/body.w;
    float3 foot=q-direction*dot(direction,q);
    float h=1.-dot(foot,foot);
    N=normalize(foot-direction*sqrt(max(0.,h)));
    hit=body.xyz+N*body.w;
    return h;
}
float4 lmSupport178(float4 v,float4 chart,float2 taper,out float4 body,out float2 rise){
    body=lmBody178();
    rise=0.;
    return float4(v.xyz*1.028,1.);
}
#elif defined(LM_ROUND_178)
float4 lmSupport178(float4 pos,float4 chart,float2 taper,out float4 body,out float2 rise){
    body=float4(mul(unity_ObjectToWorld,float4(chart.xyz,1.)).xyz,-chart.w);
    rise=float2(abs(pos.y-chart.y),taper.x);
    // The coarsest permitted rim has 16 sides. sec(pi/16) < 1.020.
    pos.xz=chart.xz+taper.y*(pos.xz-chart.xz);
    return pos;
}
float lmShell178(float3 support,float3 direction,float4 body,float2 section,out float3 hit,out float3 N){
    float3 q=(support-body.xyz)/body.w;
    // The support is already on the incoming ray near the first hit.
    // Use this origin even for shadow maps and grazing cove reflections.
    float halfH=section.x;
    float h=halfH/body.w;
    // A flared shaft is a *finite* cone: reject the opposite nappe.
    // Solve for the near root with the form that avoids cancellation
    // on the support, and check the entry cap independently.
    // A single exit also keeps the derivative of signed coverage well
    // defined on D3D11 when a pixel quad straddles a side/cap transition.
    float3 conePoint,coneNormal;
    float coneEdge;
    {
        float k=section.y;
        float dh=k*direction.y,r=1.+k*q.y;
        float A=dot(direction.xz,direction.xz)-dh*dh;
        float B=dot(q.xz,direction.xz)-r*dh;
        float C=dot(q.xz,q.xz)-r*r;
        float disc=B*B-A*C,root=sqrt(max(0.,disc));
        float stable=-B+root;
        float t=B<0.?C/max(stable,1.e-10):(-B-root)*(A<0.?-1.:1.)/max(abs(A),1.e-10);
        float3 m=q+t*direction;
        float edge=min(disc,h-abs(m.y));
        float sy=direction.y<0.?-1.:1.;
        float cap=(-sy*h-q.y)*sy/max(abs(direction.y),1.e-8);
        float2 flat=q.xz+cap*direction.xz;
        float cr=1.-sy*h*k;
        float end=abs(direction.y)<1.e-8?-1.:cr*cr-dot(flat,flat);
        bool onCap=end>0.;
        float3 normalSide=float3(m.x,-k*(1.+k*m.y),m.z);
        coneNormal=onCap?float3(0.,-sy,0.):normalSide*rsqrt(max(1.e-12,dot(normalSide,normalSide)));
        conePoint=onCap?float3(flat.x,-sy*h,flat.y):m;
        coneEdge=max(edge,end);
    }
    float A=dot(direction.xz,direction.xz);
    float b=dot(q.xz,direction.xz);
    float denom=max(A,1.e-12);
    float mid=-b/denom;
    float2 closest=q.xz+mid*direction.xz;
    float disc=1.-dot(closest,closest);
    float span=sqrt(max(0.,disc)/denom);
    float enter=A<1.e-12?-1.e6:mid-span;
    float leave=A<1.e-12?1.e6:mid+span;
    float sy=direction.y<0.?-1.:1.;
    float v=sy/max(abs(direction.y),1.e-9);
    float cap=(-sy*h-q.y)*v;
    float farCap=(sy*h-q.y)*v;
    float start=max(enter,cap),stop=min(leave,farCap);
    float3 at=q+direction*start;
    bool flat=cap>enter;
    float3 cylNormal=flat?float3(0.,-sy,0.):float3(at.x,0.,at.z)*rsqrt(max(dot(at.xz,at.xz),1.e-9));
    float cylEdge=min(disc,(stop-start)*max(.02,min(abs(direction.y),sqrt(A))));
    bool taper=abs(section.y)>.00001;
    hit=body.xyz+body.w*(taper?conePoint:at);
    N=taper?coneNormal:cylNormal;
    return taper?coneEdge:cylEdge;
}
#endif
float lmDevice178(float4 coord){
    float d=coord.z/coord.w;
    #if defined(SHADER_API_GLCORE)||defined(SHADER_API_GLES3)||defined(SHADER_API_GLES)
        d=d*.5+.5;
    #endif
    return d;
}
#endif
