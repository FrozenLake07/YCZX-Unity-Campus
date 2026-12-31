// Campus clipped beds and the south boundary. The micro-normal field
// is baked once, so fragment cost does not depend on the number of blades.
UNITY_BRANCH if(outer177||pit177||clipped179){
    half tip=outer177?smoothstep(-.449,.115,p.y):smoothstep(-.257,.241,p.y);
    half winter=smoothstep(1.5,3.,_LMSeason);
    if(k!=208){
        float2 chart=(p.xz+p.y*float2(.823,-.972))/1.387;
        chart+=.0061*sin(chart.yx*float2(6.06,9.13));
        half4 sample177=_LM177Layers.SampleGrad(sampler_Grass,float3(chart,9.),ddx(chart),ddy(chart))-.5;
        half shade=clamp(1.+2.071*sample177.b+.298*sample177.a,.192,1.82);
        half3 grad=half3(sample177.r,dot(sample177.rg,half2(.823,-.972)),sample177.g);
        // Round the light across the shoulder of the two surveyed trim heights.
        // A single oblique metre chart continues around corners and down the sides.
        half roll180=0.;
        if(clipped179){
            float below=(p.x>100.?.33691:.307355)-p.y;
            tip=smoothstep(.038,.58,.585-below+.052*sample177.a);
            half shoulder=1.-smoothstep(.004,.107,below+.028*sample177.b);
            roll180=shoulder*(1.-abs(n.y));
            grad.y+=.31*roll180;
            shade=clamp(1.+2.314*sample177.b+.397*sample177.a,.204,1.904);
        }
        half3 patina179=half3(1.,1.,1.);
        half grow179=0.;
        {
            // One more oblique chart on the existing foliage slice. It
            // crosses the trimming line without depending on face normals.
            const float3 shootU179=float3(-.603,-.718,1.087);
            const float3 shootV179=float3(.966,-.829,.421);
            float2 cell179=float2(dot(p,shootU179),dot(p,shootV179));
            half4 second179=_LM177Layers.SampleGrad(sampler_Grass,float3(cell179,9.),ddx(cell179),ddy(cell179))-.5;
            grow179=saturate(.412+3.1*second179.b+1.17*second179.a+.34*sample177.b)*(.337+.663*tip);
            patina179=pit177?lerp(half3(.683,.687,.906),half3(1.578,1.279,.755),grow179):
                            lerp(half3(.863,.891,.93),half3(1.221,1.136,.923),grow179);
            // A coarse-scale occlusion field in the recesses between shoots.
            // Sample the same atlas in metres, independent of projected size.
            half pocket=saturate(.48-2.71*second179.b-.61*second179.a-1.38*sample177.b);
            shade*=pit177?clamp(1.+1.918*second179.b+.431*second179.a,.48,1.56):
                          lerp(1.098,.651,pocket*pocket);
            grad+=.64*(second179.r*shootU179+second179.g*shootV179);
        }
        slope=(clipped179?1.452:pit177?1.60:1.18)*(topPlane?grad.xz:sidePlane?grad.zy:grad.xy);
        half3 tint=outer177?half3(.932,1.014,.879):half3(.972,.963,1.171);
        b=i.tint.rgb*tint*patina179*shade*(.507+.397*tip+.165*saturate(n.y));
        if(clipped179){
            half glow=tip*saturate(.44+.82*sample177.a+.58*sample177.b);
            b*=lerp(half3(.544,.666,.616),half3(.956,.947,.739),glow);
        }
        b*=lerp(half3(1.,1.,1.),half3(1.053,.868,.848),winter);
        rough=clamp(.721-.15*sample177.b-.088*sample177.a,.456,.895)-.132*grow179;
        spec=.012;
        n=normalize(n+half3(0.,.76*roll180,0.));
        half sideSun180=saturate(dot(n,l));
        diffuse=.177+.708*sideSun180;
        geom=sideSun180;
        indirect+=b*(.048*roll180+.032*grow179)*(.36+.64*sh)*(1.-_LMNight);
    }else{
        half through=pow(saturate(-dot(v,l)),2.65);
        half frontSide=abs(dot(n,l));
        b=i.tint.rgb*lerp(half3(.92,1.02,.966),half3(.98,.914,.874),winter);
        b*=.558+.487*tip;
        indirect=b*(.057+.098*frontSide+.161*through)*(1.-_LMNight)*(.68+.32*sh);
        rough=.626;
        spec=.011;
        diffuse=.229+.662*frontSide;
    }
}
