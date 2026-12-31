Shader "Luming/Film" {
Properties {_MainTex ("Scene",2D)="white"{}}
SubShader {
 Cull Off ZWrite Off ZTest Always
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex, _Halation;
 float4 _MainTex_TexelSize;
 float _Dusk, _LMQuality;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 float depthAt(float2 uv){return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0.,0.)));}
 sampler2D _Occlusion;
 float4 _Occlusion_TexelSize, _ViewScale;
 #include "Reflect.cginc"
 sampler2D _LMShaft180;
 float4 _ShaftSize180, _ShaftTint180;
 float resolveSun180(float2 uv){
    float result=0.;
    UNITY_BRANCH if(dot(float3(uv,1.),_AirMask179.xyz)>=0.){
        float d=min(64.,depthAt(uv));
        float2 p=uv*_ShaftSize180.zw-.5;
        float2 grid=floor(p+.5);
        float sum=.016,light=0.;
        // Point-filter before weighting. Bilinear filtering depth together
        // with radiance can invent a bright sample right on a dark window bar.
        [unroll]for(int y=-1;y<=1;y++)[unroll]for(int x=-1;x<=1;x++){
            float2 q=grid+float2(x,y);
            float2 tap=tex2Dlod(_LMShaft180,float4((q+.5)*_ShaftSize180.xy,0,0)).rg;
            float2 a=max(0.,1.5-abs(q-p));
            float2 b=max(0.,a-1.);
            float2 tent=.5*(a*a-3.*b*b);
            float dz=(tap.y-d)/max(.23,.105*d);
            float w=tent.x*tent.y*exp2(-dz*dz);
            light+=w*tap.x;sum+=w;
        }
        result=light/sum;
    }
    return result;
 }
 #include "Meter178.cginc"
 float3 pointAt(float2 uv,float d){return float3((uv*2.-1.)*_ViewScale.xy,1.)*d;}
 float3 nearest(float3 p,float2 u,float2 d){
    float3 a=p-pointAt(u-d,depthAt(u-d));
    float3 b=pointAt(u+d,depthAt(u+d))-p;
    return abs(a.z)<abs(b.z)?a:b;
 }
 float2 obscurance(v2f_img i):SV_Target{
    float2 px=_ViewScale.zw;
    float2 uv=(floor(i.uv/px)+.5)*px;
    float eye=depthAt(uv);
    if(eye>55.||eye<.048)return float2(1.,eye);
    float3 p=pointAt(uv,eye);
    float3 dx=nearest(p,uv,float2(px.x,0));
    float3 dy=nearest(p,uv,float2(0,px.y));
    float3 n=normalize(cross(dy,dx));
    float bias=max(.0022,eye*.00041);
    float radius=clamp(.36+.047*eye,.31,.92);
    float pixels=clamp(radius/(eye*2.*_ViewScale.y*px.y),3.,83.);
    float seed=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
    float theta=seed*6.28318;
    float2 dir=float2(cos(theta),sin(theta));
    float acc=0.;
    int steps=_LMQuality>1.5?25:11;
    [loop]for(int j=0;j<steps;j++){
        float t=(j+.52)/steps;
        float2 q=uv+round(dir*(2.+pixels*t*t))*px;
        float3 h=pointAt(q,depthAt(q))-p;
        float len2=max(dot(h,h),.000001);
        float viewTerm=saturate((dot(h,n)-bias)*rsqrt(len2)-.044);
        acc+=viewTerm*saturate(1.-len2/(radius*radius));
        dir=float2(-.73737*dir.x-.67549*dir.y,.67549*dir.x-.73737*dir.y);
    }
    return float2(1.-min(.69,acc*(3.81/steps))*(1.-smoothstep(24.,55.,eye)),eye);
 }
 float contact(float2 u){
    float d=depthAt(u);
    if(d>55.)return 1.;
    float2 texel=_Occlusion_TexelSize.xy;
    float2 p=u*_Occlusion_TexelSize.zw-.5;
    float2 center=floor(p+.5);
    float total=0.,ao=0.;
    [unroll]for(int y=-1;y<=1;y++)[unroll]for(int x=-1;x<=1;x++){
        float2 q=center+float2(x,y);
        float2 a=tex2Dlod(_Occlusion,float4((q+.5)*texel,0,0)).rg;
        float2 offset=q-p;
        float w=exp2(-dot(offset,offset)*.89-abs(a.y-d)*53./max(.83,d));
        total+=w;ao+=a.x*w;
    }
    return (ao+.009)/(total+.009);
 }
 half3 curve(half3 x){
    x=max(0,x-.004);
    return saturate((x*(2.15*x+.134))/(x*(2.09*x+.714)+.179));
 }
 half4 finish(v2f_img i):SV_Target{
   float2 uv=i.uv;
   half3 col=tex2D(_MainTex,uv).rgb;
   float2 d=abs(_MainTex_TexelSize.xy);
   half3 l=tex2D(_MainTex,uv-float2(d.x,0)).rgb, r=tex2D(_MainTex,uv+float2(d.x,0)).rgb;
   half3 a=tex2D(_MainTex,uv-float2(0,d.y)).rgb, b=tex2D(_MainTex,uv+float2(0,d.y)).rgb;
   half3 mean=(l+r+a+b)*.25;
   half ed=length(abs(a-b)+abs(l-r));
   half3 crisp=clamp(col-mean,-.041,.041);
   // Suppress isolated one-pixel peaks on balusters, slats and glazing.
   // Only smooth across a line when its two neighbours agree. A step
   // edge with one dark and one light neighbour retains its contrast.
   if(_LMQuality>1.5){
     const float3 lumWeights=float3(.2126,.7152,.0722);
     float y=sqrt(max(.0001,dot(col,lumWeights)));
     float4 nearL=sqrt(max(.0001,float4(dot(l,lumWeights),dot(r,lumWeights),dot(a,lumWeights),dot(b,lumWeights))));
     float4 dl=nearL-y;
     float2 strength=min(abs(dl.xz),abs(dl.yw));
     float2 ridge=smoothstep(.037,.137,strength)*step(.00005,dl.xz*dl.yw);
     float2 contrast=saturate(1.-abs(dl.xz-dl.yw)/(strength+.115));
     float2 weight=ridge*(.17+.092*contrast);
     weight*=min(1.,.33/max(.001,weight.x+weight.y));
     // Work on the exposure scale, keeping thin dark lines in bright stairwells.
     half3 root=sqrt(max(.0,col));
     half3 dx=.5*(sqrt(max(.0,l))+sqrt(max(.0,r)));
     half3 dy=.5*(sqrt(max(.0,a))+sqrt(max(.0,b)));
     half3 smoothEdge=root+weight.x*(dx-root)+weight.y*(dy-root);
     half amount=saturate((weight.x+weight.y)*5.8);
     col=lerp(lerp(col+crisp*.074,mean,smoothstep(.13,.74,ed)*.235),smoothEdge*smoothEdge,amount);
   }else
   col=lerp(col+crisp*.074,mean,smoothstep(.13,.74,ed)*.235);
   if(_LMQuality>.5){
     float2 duv=uv;
     #if UNITY_UV_STARTS_AT_TOP
     if(_MainTex_TexelSize.y<0)duv.y=1-duv.y;
     #endif
     half coverage=contact(duv);
     half sunAir180=0.;
     if(_LMQuality>1.5){
        half4 glint=resolveLight(duv);
        col=col*(1.-glint.a*.83)+glint.rgb;
        col+=tex2D(_GlowWide,uv).rgb*.087;
        UNITY_BRANCH if(_AirMask179.w>1.5)sunAir180=resolveSun180(duv);
        else{
           half volume=beamAt(duv);
           col=col*(1.-.32*volume)+volume*lerp(half3(.874,.828,.731),half3(1.04,.681,.321),_Dusk);
        }
     }
     col*=lerp(half3(.975,.989,1.014),half3(1.,1.,1.),coverage)*coverage;
     col+=tex2D(_Halation,uv).rgb*.079;
     // Contact AO belongs to the receiver, not to light in front of it.
     col+=sunAir180*_ShaftTint180.rgb;
   }
   float2 q=uv-.5;
   col=lmExpose178(col);
   col*=1-.288*dot(q,q);
   half lightness=dot(col,half3(.2126,.7152,.0722));
   half shadows=1.-smoothstep(.073,.45,lightness);
   half highlight=smoothstep(.34,1.43,lightness);
   half wash=1.-_LMNight;
   half3 balanced=col*(1.+wash*(shadows*half3(.021,.001,.012)+highlight*half3(.031,.009,-.02)));
   // Preserve sunlit plaster detail while retaining a neutral black point.
   half day=(1.-_LMNight)*(1.-_LMCloud*.67);
   half3 c=curve(balanced*lerp(1.026,1.09,_LMNight)*(1.-.087*day));
   c=lerp(c,c*(.939+.061*c),day);
   c*=1.-.105*shadows*wash;
   half lum=dot(c,half3(.21,.72,.07));
   half green=smoothstep(.018,.214,c.g-max(c.r,c.b));
   half saturation=.950-.012*green+.006*_LMNight;
   c=lerp(lum.xxx,c,saturation);
   c*=1.-.009*green;
   c=lerp(c,smoothstep(-.061,1.058,c),.195);
   c+=half3(.0031,.0034,.0038)*pow(saturate(1-c.g),4);
   float grain=frac(52.982*frac(dot(i.pos.xy,float2(.06711056,.00583715))))-.5;
   c+=grain*(.0014+.004*c.g);
   return half4(c,1);
 }
 half4 gather(v2f_img i):SV_Target{
   half3 c=tex2D(_MainTex,i.uv).rgb;
   half luminance=dot(c,half3(.2126,.7152,.0722));
   return half4(min(3.,c)*smoothstep(.65,1.96,luminance)*.72,1);
 }
 float2 _Radius;
 half4 blur(v2f_img i):SV_Target{
   float2 stepUV=_Radius*abs(_MainTex_TexelSize.xy);
   return tex2D(_MainTex,i.uv)*.22703+
    (tex2D(_MainTex,i.uv+stepUV*1.3846)+tex2D(_MainTex,i.uv-stepUV*1.3846))*.316216+
    (tex2D(_MainTex,i.uv+stepUV*3.23077)+tex2D(_MainTex,i.uv-stepUV*3.23077))*.07027;
 }
 ENDCG
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment finish
 #pragma target 3.5
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment gather
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment blur
 ENDCG
 }

 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment obscurance
 #pragma target 3.5
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment traceSurface
 #pragma target 3.5
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment scatter
 #pragma target 3.5
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert_img
 #pragma fragment Meter178
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert_img
 #pragma fragment Mean178
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert_img
 #pragma fragment Shutter178
 ENDCG
 }
 Pass {
 Name "IRIS179"
 Blend One One
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert_img
 #pragma fragment IrisSum179
 float _Iris179;
 half4 IrisSum179(v2f_img i) : SV_Target {
    return half4(tex2D(_MainTex,i.uv).rgb * _Iris179, _Iris179);
 }
 ENDCG
 }
 Pass {
 Name "SUN_AIR180"
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert_img
 #pragma fragment SunAir180
 #include "LightVolume180.cginc"
 ENDCG
 }
}
}
