// Inline in Surfaces.shader / frag, immediately before the bonded-masonry block.
// D23: two linked forecourt beds inside the gate returns. No extra samplers.
UNITY_BRANCH if((k==12 || k==208) && p.z< -282.245 && p.z> -292.519 &&
                p.y>-.37 && p.y<.633 && abs(p.x)>8.58 && abs(p.x)<37.19){
    half lmTip=smoothstep(-.184,.402,p.y);
    half lmCold=smoothstep(1.5,3.,_LMSeason);
    if(k==12){
        // Unroll the visible face around the clipped shoulder. Do not switch
        // planar projections at a triangle edge. All units are metres.
        // Mirror the diagonal projection for the other half of the gate.
        // On an inward face, a falling point unfolds towards the driveway.
        float2 wrap=float2(abs(p.x),p.z+292.443)+(p.y-.35)*float2(.866,1.027);
        wrap+=.007*sin(wrap.yx*float2(9.6,6.1));
        float2 bed=wrap*float2(.651,.731)+.342;
        half2 veins=LM_WRAP(_LeafBedNormal,bed).rg-.5;
        half fold=clamp(LM_WRAP(_LeafBedBase,bed).g-.222,-.17,.38);
        half tone=1.+1.14*fold;
        float2 q=wrap*float2(19.62,22.07);
        float px=max(fwidth(q.x),fwidth(q.y));
        float visible=(1.-smoothstep(.244,.91,px))*(1.-smoothstep(14.,31.,dist));
        UNITY_BRANCH if(visible>.001){
            // Two staggered layers of elliptical leaflets, softened before
            // reaching subpixel scale. The cell borders have no influence.
            float aa=clamp(px*2.82,.081,.524);
            float value=.427;
            [unroll] for(int layer=0;layer<2;layer++){
                float2 cell=layer==0?q:mul(float2x2(.795,.544,-.636,.889),q)+.329;
                float2 id=floor(cell);
                float3 mixed=frac(id.xyx*float3(.1031,.1371,.1417));
                mixed+=dot(mixed,mixed.yzx+33.33);
                float3 seed=frac((mixed.xxy+mixed.yxx)*mixed.zyx);
                float2 x=frac(cell)-.5+(seed.xy-.5)*.075;
                float2 basis=float2(1.32*seed.y-.66,1.16*seed.x-.58);
                basis.x+=basis.x<0.?-.085:.085;
                basis*=rsqrt(dot(basis,basis));
                float2 ov=float2(dot(x,basis),dot(x,float2(-basis.y,basis.x)));
                ov*=float2(2.25,3.12+1.49*seed.y);
                float mask=1.-smoothstep(.671-aa,.913+aa,dot(ov,ov));
                mask*=1.-smoothstep(.416,.497,max(abs(x.x),abs(x.y)));
                float vein=1.-smoothstep(.024,.066+px*1.74,abs(ov.y));
                float lobe=1.151+.532*seed.z-.336*abs(ov.y)+.154*ov.x+.119*vein;
                value=lerp(value,lobe,mask);
            }
            tone*=lerp(1.,value,visible);
        }
        half litEdge=smoothstep(.01,.87,n.y);
        half weight=(.543+.359*lmTip+.192*litEdge);
        b=i.tint.rgb*half3(.798,1.072,.98)*min(1.98,tone)*weight;
        b*=lerp(half3(1.,1.,1.),half3(1.032,.89,.876),lmCold);
        slope=veins*.691;
        rough=.733+.139*fold;
        spec=.009;
        diffuse=.177+.708*saturate(dot(n,l));
    }else{
        // The small outer leaves and their backs receive a modest transmitted
        // contribution without adding a constant self-lit green at night.
        half through=pow(saturate(-dot(v,l)),2.65);
        half sun=abs(dot(n,l));
        b=i.tint.rgb*lerp(half3(.94,1.038,.992),half3(.98,.914,.874),lmCold);
        b*=.627+.453*lmTip;
        indirect=b*(.057+.098*sun+.161*through)*(1.-_LMNight)*(.68+.32*sh);
        rough=.626;
        spec=.011;
        diffuse=.229+.662*sun;
    }
}
