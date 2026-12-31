#ifndef LM_COURT_LIGHTS_INCLUDED
#define LM_COURT_LIGHTS_INCLUDED
// LMCourt stores metres/32 for six wall sconces. The maps belong to the
// fixed campus geometry, independent of the viewer, sun, season or quality.
#ifndef LM_READING_COURT_1710
#define LM_READING_COURT_1710
Texture2D _LMReadingCourt;
#endif
float _LMAfterHours;

float2 lmCourtMap(float3 q)
{
    q/=dot(abs(q),float3(1.,1.,1.));
    float2 st=q.xz;
    if(q.y>0.)st=(1.-abs(st.yx))*(step(0.,st)*2.-1.);
    return st*512.+512.;
}

// The four corners of the sky fold together. Clamp within the tile so one
// light can never sample the next. Reproject the receiver onto its tangent
// plane for every tap, including long, grazing rays across the paving.
float lmCourtTap(int2 tile, int2 cell, float3 n, float plane, float d)
{
    int2 i=clamp(cell,int2(0,0),int2(1023,1023));
    int2 texel1710=tile+i;
    float4 bytes1710=_LMReadingCourt.Load(int3(1024+(texel1710.x>>1),texel1710.y,0));
    float2 lohi1710=(texel1710.x&1)==0?bytes1710.rg:bytes1710.ba;
    float hit=dot(round(lohi1710*255.),float2(1.,256.))*(32./65535.);
    float2 corner=(float2(i)+.5)/512.-1.;
    float y=abs(corner.x)+abs(corner.y)-1.;
    corner-=max(y,0.)*(step(0.,corner)*2.-1.);
    float3 ray=normalize(float3(corner.x,y,corner.y));
    float test=plane/min(-.048,dot(ray,n));
    float beyond=clamp(test,.96*d,1.04*d)-hit;
    return 1.-smoothstep(.009+.0019*d,.034+.0035*d,beyond);
}

half lmCourtShadow(int2 tile, float3 ray, float3 n, float d)
{
    float2 st=lmCourtMap(ray);
    int2 ij=int2(floor(st));
    float plane=dot(n,ray);
    float2 f=frac(st)-.5;
    // Bi-quadratic B-spline weights give a continuous 3x3 visibility filter.
    float2 l=.5*(.5-f)*(.5-f),r=.5*(.5+f)*(.5+f),c=1.-l-r;
    float3 wx=float3(l.x,c.x,r.x),wz=float3(l.y,c.y,r.y);
    float accum=0.;
    [unroll] for(int z=0;z<3;z++) {
        [unroll] for(int x=0;x<3;x++) {
            accum+=wx[x]*wz[z]*lmCourtTap(tile,ij+int2(x-1,z-1),n,plane,d);
        }
    }
    return accum;
}

// Lights in the teaching wings are reduced gradually after evening study.
// The inner corridors retain a small safety light. Rooms away from the
// courts are unaffected. No dependence on the player camera or test pose.
half lmLateCourt(float3 p)
{
    half plan=(1.-smoothstep(55.,59.,abs(p.x+1.5)))*(1.-smoothstep(21.9,27.5,abs(p.z-21.)));
    half floorBand=1.-smoothstep(20.,23.,p.y);
    return _LMAfterHours*plan*floorBand;
}

half3 lmCourtLight(float3 p,half3 n)
{
    half sum=0.;
    UNITY_BRANCH if(p.z> -2.&&p.z<43.&&p.x> -78.&&p.x<40.&&p.y<20.&&p.y> -1.48){
        [loop] for(int j=0;j<3;j++){
            float x=j==0?-55.14:j==1?-19.86:16.86;
            if(abs(p.x-x)>22.5)continue;
            [loop] for(int i=0;i<2;i++){
                float3 q=p-float3(x+(i==0?-2.496:2.496),6.183,20.29);
                float d2=dot(q,q);
                if(d2>=400.)continue;
                float d=sqrt(max(.0001,d2));
                float front=saturate(-dot(n,q)/d);
                half window=1.-smoothstep(13.5,20.,d);
                half down=saturate(-q.y/d);
                half lens=lerp(.084,1.,smoothstep(-.29,.62,-q.y/d));
                half bounce=(.046+.065*down)*saturate(1.-.075*max(0.,q.y));
                half direct=0.;
                UNITY_BRANCH if(front>.001){
                    direct=front*lens*lmCourtShadow(int2(j,i)*1024,q,n,d);
                }
                half groundSpread=1.+.46*saturate((d-5.)*.2)*saturate(n.y);
                sum+=window*(460.*groundSpread*direct/(79.+d2)+41.*bounce/(34.+d2));
            }
        }
    }
    return sum*half3(1.,.472,.024)*smoothstep(.17,.92,_LMLit);
}
#endif
