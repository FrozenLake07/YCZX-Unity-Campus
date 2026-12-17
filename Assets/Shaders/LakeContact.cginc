#ifndef LM_LAKE_CONTACT_INCLUDED
#define LM_LAKE_CONTACT_INCLUDED
// xy is in world metres. zw is a bearing scaled by body size, or by 1/32
// plus the phase of an individual stroke. Origins survive turns and stops.
float4 _LMLakeBirds[6], _LMStrokes[18], _LMImmersion[6];

float lmWaterfowl(float2 p, float footprint, inout float2 slope, out float glint)
{
    glint=0.;
    float occlusion=0.;
    UNITY_LOOP for(int i=0;i<6;i++){
        float4 bird=_LMLakeBirds[i];
        float sizeSq=dot(bird.zw,bird.zw);
        float2 gap=p-bird.xy;
        UNITY_BRANCH if(sizeSq>.001 && dot(gap,gap)<7.5){
            float inv=rsqrt(max(.001,sizeSq));
            float2 f=bird.zw*inv;
            float2 offset=float2(dot(gap,f),dot(gap,float2(-f.y,f.x)))*inv;
            float4 sub=_LMImmersion[i];
            // The breast is fuller than the tail. The reflected silhouette
            // remains visible outside the soft contact penumbra.
            float2 scaled=(offset+float2(.027,0.))/float2(.438,.209+.015*offset.x);
            float d=length(scaled);
            occlusion=max(occlusion,(1.-smoothstep(.66,1.67,d))*sub.w);
            float visibility=1.-smoothstep(.036,.19,footprint*inv);
            UNITY_BRANCH if(visibility>.001){
                UNITY_LOOP for(int j=0;j<3;j++){
                    float4 source=_LMStrokes[3*i+j];
                    if(sub[j]<=0.)continue;
                    float r=length(source.zw);
                    float phase=saturate(r-.03125);
                    float2 ray=source.zw/max(r,.03125);
                    float2 side=float2(-ray.y,ray.x);
                    float2 h=(p-source.xy)*inv;
                    float2 radii=float2(.44,.239)+.47*phase;
                    float2 uv=float2(dot(h,ray),dot(h,side))/radii;
                    float radial=length(uv);
                    float2 unit=uv/max(.0001,radial);
                    float x=(radial-1.)*length(radii*unit);
                    float width=.043+.036*phase+footprint*inv*.36;
                    float u=x/width;
                    float envelope=saturate(1.-.29*u*u);
                    float fade=visibility*sub[j]*(1.-phase)*smoothstep(0.,.095,phase);
                    fade*=envelope*envelope*(.86-.42*unit.x);
                    float2 grad=unit/radii;
                    grad*=rsqrt(max(.0001,dot(grad,grad)));
                    slope+=.127*fade*u*(ray*grad.x+side*grad.y);
                    glint+=fade*(.54-.36*u);
                }
            }
        }
    }
    return occlusion;
}

float lmWaterline(float2 p, float2 slope)
{
    float2 gap=p-float2(39.823,-193.391);
    float2 hull=float2(dot(gap,float2(-.852629,-.522516)),dot(gap,float2(.522516,-.852629)));
    hull+=slope*.071;
    float t=saturate(abs(hull.y)/1.966);
    float width=.4075-t*t*(hull.y<0.?.107:.15+.219*t*t);
    float edge=max(abs(hull.x)-width,abs(hull.y)-1.966);
    return 1.-smoothstep(-.041,.196,edge);
}
#endif
