#ifndef LM_WALL180
#define LM_WALL180

// A single tapered trace, in metres. Preserve integrated width as the trace
// projects below one pixel. The source edge is clipped by the actual mesh.
float lmTrail180(float x,float down,float radius,float reach,float2 px){
    float t=saturate(down/reach);
    float w=radius*(1.-.57*t);
    float filterW=max(.0005,.5*px.x);
    float span=max(.42*w,filterW);
    float coverage=saturate((w+filterW-abs(x))/(2.*span));
    coverage=min(coverage,w/filterW);
    return coverage*(1.-smoothstep(.48*reach-.5*px.y,reach+.5*px.y,down));
}

void lmWall180(float3 p,float3 n,int k,half3 tint,
               inout half3 b,inout half rough,inout half2 slope){
    // Camera-independent coordinates. Differentiate the continuous position
    // before material branches. Z is north, Y is height.
    float3 gx=ddx(p),gy=ddy(p);
    UNITY_BRANCH if((abs(p.x+54.3)<3.19 && abs(p.z+3.45)<3.0 && abs(p.y-11.1)<4.59)
                    || (abs(p.x-51.68)<.5 && abs(p.z-33.92)<.004 && abs(p.y-1.19)<.09)){
        bool south=n.z<-.99;
        bool west=n.x<-.99 && abs(p.x+57.38)<.003 && k==32 &&
            p.y>15.00 && p.y<15.54 && abs(p.z+1.566)<1.22;
        // The legacy band has no explicit material tag. Select by the
        // isolated outer plane and neutral pigment, including 8-bit rounding.
        bool band=south && all(abs(tint-half3(.298,.272,.239))<.028);
        bool pale=band && abs(p.z+5.685)<.003 && abs(p.y-6.86)<.285 && abs(p.x+54.55)<1.49;
        bool bay=band && abs(p.z+6.379)<.003 && abs(p.y-10.672)<.294 && abs(p.x+51.8645)<.935;
        bool stair=south && k==9 && abs(p.z-33.92)<.003 && p.x>51.20 && p.x<52.158 &&
            p.y>1.105 && p.y<1.272;
        UNITY_BRANCH if(west||pale||bay||stair){
            float2 uv=west?p.zy:p.xy;
            float2 dx=west?gx.zy:gx.xy,dy=west?gy.zy:gy.xy;
            float2 px=abs(dx)+abs(dy);
            float2 scale=stair?float2(2.38,.83):float2(.79,.28);
            half4 grain=_LM177Layers.SampleGrad(sampler_Grass,float3(uv*scale,4.),
                                                 dx*scale,dy*scale)-.5;
            half4 pore=_LM177Layers.SampleGrad(sampler_Grass,float3(uv*.91,0.),
                                                dx*.91,dy*.91)-.5;
            float drift=clamp(grain.a*.16+pore.a*.051,-.022,.022);
            float x=uv.x+drift;
            float mark=0.;
            if(pale){
                // L2, crop c2: the brightest fleck grows from below. The
                // final two faint strokes start at the opposite edge.
                float up=p.y-6.577,down=7.143-p.y;
                mark=.53*lmTrail180(x+54.55,up,.073,.407,px)
                    +.21*lmTrail180(x+55.12,up,.025,.35,px)
                    +.24*lmTrail180(x+54.80,up-.15,.036,.26,px)*smoothstep(.095,.175,up)
                    +.18*lmTrail180(x+55.79,up,.019,.18,px)
                    +.16*lmTrail180(x+54.035,down,.024,.25,px)
                    +.18*lmTrail180(x+53.31,down,.027,.34,px);
            }else if(west){
                // L2, b2: two diffuse grey tails beneath the high narrow pair.
                float d=15.53-p.y;
                mark=-smoothstep(-.008,.048,d)*(
                    .18*lmTrail180(x+2.15,d,.47,.49,px)
                   +.12*lmTrail180(x+.98,d,.42,.38,px));
            }else if(bay){
                // L2, c2: grey gradient and two fine runs on the projecting head.
                float u=x+52.798,d=10.964-p.y;
                mark=-.20*(1.-smoothstep(.02,1.72,u))*(1.-.36*smoothstep(.23,.58,d))
                     -.089*lmTrail180(u-.57,d,.049,.29,px)
                     -.113*lmTrail180(u-.91,d,.028,.355,px);
            }else{
                // L85, c85: short, broken dark fringe below the handrail.
                float d=1.270588-p.y,u=uv.x+drift*.37-51.23;
                float railSpan=smoothstep(0.,.08,u)*(1.-smoothstep(.74,.91,u));
                float h=clamp(.084+.40*grain.a+.21*pore.a,.024,.14);
                float fringe=1.-smoothstep(.40*h-.5*px.y,h+.5*px.y,d);
                mark=-railSpan*(fringe*.39
                    +.21*lmTrail180(u-.115,d,.022,.138,px)
                    +.29*lmTrail180(u-.338,d,.036,.15,px)
                    +.23*lmTrail180(u-.553,d,.018,.119,px)
                    +.19*lmTrail180(u-.662,d,.027,.133,px));
            }
            mark*=clamp(1.+1.45*grain.a+.9*pore.a,.52,1.32);
            half wear=abs(mark);
            b*=1.+mark*(pale?half3(.93,1.,1.09):half3(1.,.97,.92));
            rough=lerp(rough,clamp(.816+.31*grain.b+.17*pore.b,.65,.94),wear);
            slope+=wear*(.65*grain.rg+.47*pore.rg);
        }
    }
}
#endif
