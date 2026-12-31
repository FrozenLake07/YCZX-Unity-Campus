// Built-in Forward, during the directional screenspace shadow event.
// Unity supplies the current sphere splits and atlas transforms at this point.
UNITY_DECLARE_SHADOWMAP(_LMSunAtlas180);
float4 _ShaftLens180;

float sunVisibility180(float3 p){
    float3 a=p-unity_ShadowSplitSpheres[0].xyz;
    float3 b=p-unity_ShadowSplitSpheres[1].xyz;
    float3 c=p-unity_ShadowSplitSpheres[2].xyz;
    float3 d=p-unity_ShadowSplitSpheres[3].xyz;
    float4 dist2=float4(dot(a,a),dot(b,b),dot(c,c),dot(d,d));
    float4 inside=step(dist2,unity_ShadowSplitSqRadii);
    // StableFit. Choose the first containing sphere, including at a
    // non-nested split. Outside all cascades there is no evidence of sun.
    int index=inside.x>0.?0:inside.y>0.?1:inside.z>0.?2:3;
    float3 shadow=mul(unity_WorldToShadow[index],float4(p,1.)).xyz;
    float valid=max(max(inside.x,inside.y),max(inside.z,inside.w));
    valid*=step(abs(shadow.z-.5),.5);
    return valid*UNITY_SAMPLE_SHADOW(_LMSunAtlas180,shadow);
}

float2 SunAir180(v2f_img i):SV_Target {
    float depth=min(64.,depthAt(i.uv));
    float3 ray=float3((i.uv*2.-1.)*_ShaftLens180.xy+_ShaftLens180.zw,1.);
    float invLen=rsqrt(dot(ray,ray));
    ray*=invLen;
    float mu=saturate(dot(ray,_SunView.xyz));
    UNITY_BRANCH if(mu<=.18 || depth<.24)return float2(0.,depth);

    float3 dir=mul((float3x3)_Basis,ray);
    // Stop short of the opaque receiver and work in metres along the ray.
    // A fixed, interleaved stratification keeps stills and camera cuts
    // deterministic. No history texture or jitter tied to the frame counter.
    float span=min((depth-.11)/invLen,64.);
    float seed=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
    const int n=24;
    float ds=span/n;
    float3 delta=dir*ds;
    float3 start=_CameraOrigin+seed*delta;
    float beta=.00172+.00148*_Dusk+.006*_LMMist;
    float transmission=exp(-beta*ds);
    float weight=exp(-beta*ds*seed);
    float lit=0.;
    [loop]for(int j=0;j<n;j++){
        float3 at=start+j*delta;
        // Gradually taper this low-altitude aerosol layer above the roofs.
        float density=1.-smoothstep(7.,37.,at.y);
        lit+=weight*density*sunVisibility180(at);
        weight*=transmission;
    }
    // Single scattering from the direct solar component. The campus
    // materials already account for aerial extinction and diffuse skylight.
    const float g=.55;
    float denom=1.+g*g-2.*g*mu;
    float phase=.07957747*(1.-g*g)*rsqrt(denom)/denom;
    float direct=_SunView.w*(1.-.74*_LMCloud)*(1.-smoothstep(.58,.985,_LMNight));
    float radiance=lit*beta*ds*phase*direct*smoothstep(.18,.64,mu);
    return float2(radiance,depth);
}
