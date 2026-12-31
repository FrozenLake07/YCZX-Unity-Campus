// South forecourt. Original mesh, one 0.842 m material field shared by the
// crowns and their terminal shoots. Use mipmaps, not a regular procedural grid.
UNITY_BRANCH if(gate179){
    float2 wrap=float2(abs(p.x),p.z+292.443)+(p.y-.35)*float2(.866,1.027);
    float2 bend=sin(wrap.yx*float2(9.6,6.1));
    wrap+=.007*bend;
    float2 st=wrap/.842;
    half4 buds=_LM177Layers.SampleGrad(sampler_Grass,float3(st,9.),ddx(st),ddy(st))-.5;
    // L44: overlapping tips on the upper plane and a darker clipped face.
    // Reuse the mipmapped field. Its new coordinates are independent of
    // the steepest triangle normal at the crown's outer edge.
    float3 bed179=float3(abs(p.x),p.y-.35,p.z+292.443);
    float2 twigs179=float2(dot(bed179,float3(1.526,.148,-.282)),
                          dot(bed179,float3(.144,.636,.779)));
    half4 sideShoots179=_LM177Layers.SampleGrad(sampler_Grass,float3(twigs179,9.),
                                    ddx(twigs179),ddy(twigs179))-.5;
    half stemLit179=saturate(.36+3.08*sideShoots179.b+.71*sideShoots179.a);
    half cold=smoothstep(1.35,3.,_LMSeason);
    half spring=1.-cold*.74;
    // A low green bed, a taller photinia hedge and pale flush along
    // its crown. Use the same clipping envelope for the solid and shoots.
    half hedge=smoothstep(-284.590,-284.021,p.z+.211*buds.b+.042*bend.y);
    half young=smoothstep(-283.932,-283.352,p.z+.263*buds.b);
    half raised=smoothstep(.606,.804,p.y+.292*buds.a+.176*buds.b+.038*bend.y);
    // Clusters are anchored to the same four islands as the planted shoots.
    float2 da=p.x<0.?(p.xz-float2(-13.239,-285.31))/float2(.765,.558):
                          (p.xz-float2(17.26,-285.73))/float2(.905,.445);
    float2 db=p.x<0.?(p.xz-float2(-16.754,-286.932))/float2(1.012,.644):
                          (p.xz-float2(25.13,-286.446))/float2(.716,.534);
    half clusters=1.-smoothstep(.54,1.27,sqrt(min(dot(da,da),dot(db,db)))+.283*buds.a+.23*buds.b);
    half newLeaf=saturate(young*raised+(.178+.646*stemLit179)*clusters)*saturate(buds.a*.43+buds.b*.6+.937)*spring;
    half3 cool=i.tint.rgb*half3(1.026,1.154,.478)*
        lerp(half3(.784,.89,.957),half3(1.64,1.65,1.14),stemLit179);
    half3 old=i.tint.rgb*lerp(half3(.522,.315,.446),half3(1.063,.301,.505),
        smoothstep(.254,.446,buds.a+.32*buds.b));
    half3 gold=i.tint.rgb*half3(2.123,1.418,.68)+half3(.164,.132,.019);
    half shadow=clamp((1.+buds.b*(k==12?3.264:1.435)+.518*buds.a)
        *clamp(1.+1.74*sideShoots179.b+.336*sideShoots179.a,.58,1.49),.205,1.972);
    half banks=smoothstep(.155,.307,p.y+buds.b*.139);
    b=lerp(lerp(cool,old,hedge),gold,newLeaf)*shadow*(.49+.52*banks)*(1.-.111*clusters);
    half pocket180=saturate(.44-1.981*sideShoots179.b-1.46*buds.b-.446*buds.a);
    // Overlapping layers absorb sky light, leaving the exposed flush lighter.
    b*=lerp(1.04,k==12?.694:.844,pocket180*pocket180);
    b*=lerp(half3(1.,1.,1.),half3(1.061,.838,.793),cold);
    spec=.009+.005*newLeaf;
    rough=clamp((k==12?.698:.621)-.113*newLeaf-.139*buds.a-.196*buds.b,.303,.887);
    if(k==12){
        half3 newGrad179=half3(dot(sideShoots179.rg,half2(1.526,.144))*sign(p.x),
                dot(sideShoots179.rg,half2(.148,.636)),dot(sideShoots179.rg,half2(-.282,.779)));
        half3 grad=(half3(buds.r*sign(p.x),dot(buds.rg,half2(.866,1.027)),buds.g)
                +.73*newGrad179)*1.68;
        slope=topPlane?grad.xz:sidePlane?grad.zy:grad.xy;
        #if defined(SHADER_API_D3D11)
        if(topPlane)lmTips1710(p,n,v,dist,b,slope,rough);
        #endif
        half open180=saturate(.61*stemLit179+.39*raised)*(1.-pocket180);
        n=normalize(n+half3(0.,.53*open180*(1.-abs(n.y)),0.));
        geom=saturate(dot(n,l));
        diffuse=.171+.728*geom;
        indirect+=b*(.073*open180)*(1.-_LMNight)*(.41+.59*sh);
    }else{
        half through=pow(saturate(-dot(v,l)),2.65);
        half sun=abs(dot(n,l));
        indirect=b*(.057+.098*sun+.161*through)*(1.-_LMNight)*(.68+.32*sh);
        diffuse=.229+.662*sun;
    }
}

// Ding bed. Retain the authored sprouts. Copper tips are concentrated
// near the front edge, with cooler compact undergrowth beneath them.
UNITY_BRANCH if(ding179){
    float2 q=p.xz+float2(.818,1.265)*p.y;
    half4 brush=lmGrain179(q/1.387,9.);
    half grown=smoothstep(.171,.419,p.y+brush.w*.136);
    half red=smoothstep(.5,.817,valueNoise(p.xz*3.153)+.441*(brush.b-.5)+.163*brush.w);
    half autumn=smoothstep(.87,2.,_LMSeason);
    half rim=smoothstep(.78,2.36,abs(p.z+174.39));
    half flush=red*grown*(.788+.195*autumn)*(.72+.28*rim);
    half3 baseLeaf=i.tint.rgb;
    half3 mature=baseLeaf*lerp(half3(.553,.692,.654),half3(1.06,1.092,.912),grown);
    half3 fresh=half3(.333,.116,.063)*(.78+baseLeaf.g*1.85);
    b=lerp(mature,fresh,flush)*clamp(1.+.792*(brush.b-.5)+.403*brush.a,.68,1.35);
    b*=lerp(half3(1.,1.,1.),half3(.98,.841,.77),autumn);
    half shelter180=saturate(.672-.59*grown-1.71*(brush.b-.5));
    b*=lerp(1.025,.762,shelter180*shelter180);
    rough=clamp(.659-.136*grown-.174*brush.a,.346,.78);
    // Use the same filtered field for pigment and relief. No plaster normal.
    half3 grad=half3(brush.r,dot(brush.rg,half2(.818,1.265)),brush.g);
    slope=.372*(topPlane?grad.xz:sidePlane?grad.zy:grad.xy);
    reflectivity=.031;
    half sun=abs(dot(n,l));
    indirect=b*(.041+.087*sun+.137*pow(saturate(-dot(v,l)),2.9))*(1.-_LMNight)*(.74+.26*sh);
    diffuse=.176+.693*sun;
}
