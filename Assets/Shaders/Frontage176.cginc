// Street, entrances and the wall-facing pavement use the same calibrated scale as the campus.
// Projection units are metres. Filter all recesses and joints against the screen-space footprint.
half lmCut176(float2 q, float2 pitch, float2 halfWidth, out half2 edge) {
    float2 pixel=max(fwidth(q),.00008);
    float2 d=(frac(q/pitch+.5)-.5)*pitch;
    float2 seam=lmBand(abs(d),halfWidth,pixel);
    float2 shoulder=lmBand(abs(d),halfWidth+.0027,pixel);
    edge=sign(d)*(shoulder-seam)*saturate(.013/pixel);
    return max(seam.x,seam.y);
}
void lmFrontageMaterial(int k,float3 p,float2 uv,half3 n,half3 v,half3 l,
                      inout half3 b,inout half rough,inout half2 slope,
                      inout half f0,inout half3 indirect){
    half grains=LM_WRAP(_Chips,uv*1.143).r-.507;
    half grit=LM_WRAP(_Chips,mul(float2x2(.93,-.367,.367,.93),uv)*1.873+.232).r-.507;
    half tint=LM_WRAP(_Plaster,uv*.47).g-.368;
    half2 finish=LM_WRAP(_MortarNormal,uv*.75).rg-.5;
    f0=.039;
    if(k==210){
        // Quartz, feldspar and mica, avoiding high-frequency view noise.
        half albite=LM_WRAP(_Chips,uv.yx*float2(.681,-.681)+.151).r-.507;
        half clump=clamp(grains*1.62+grit*1.23+albite*.72,-.76,.67);
        half polish=LM_ROUGH(5,uv*.81).r;
        bool hallStone=(p.x>14.8 && p.x<36.03 && p.z< -42.82 && p.z> -59.36
            && p.x-p.z<84.02 && (p.z< -50.782||p.x>29.711) && n.y>.98 && abs(p.y-3.818)<.002);
        if(hallStone){
            // Fine mineral binder of the museum floor in the side view.
            b*=clamp(1.+.092*clump+.037*tint,.898,1.096);
            rough=.426+.046*polish+.026*grains;
            slope=finish*.026;
            f0=.031;
            return;
        }
        b*=clamp(1.+clump+.141*tint,.23,1.65)*half3(1.+.126*grit,1.+.061*grit,1.-.068*grit);
        rough=clamp(.325+.197*polish+.097*grains,.338,.596);
        // Cool, honed stone on the garden wall. Individual cuts have fine
        // mica grain. Do not tint the lettering, piers or drive approach.
        if(p.z>-282.366 && p.z< -281.615 && abs(p.x)>8.21 && abs(p.x)<32.55 && p.y<3.36){
            b*=half3(.696,.799,.908);
            rough=clamp(rough-.052,.248,.511);
        }
        slope=finish*.144;
    }else if(k==211){
        float2 qa=uv/2.827+float2(.318,.614);
        half3 aggregate=tex2D(_Street,qa).rgb;
        half shade=dot(aggregate,half3(.2126,.7152,.0722));
        half chip=max(0.,grains)*1.413+.583*grit;
        b*=clamp(.951+.373*(shade-.215)+chip+.132*tint,.64,1.46);
        slope=(LM_WRAP(_TarNormal,qa).rg-.5)*.78;
        rough=clamp(.52+.33*LM_ROUGH(4,qa).r-.087*chip,.63,.931);
        f0=.032;
    }else if(k==226 || k==227){
        bool pillar=k==227;
        float2 dim=pillar?float2(.0733,.257):float2(.231,.106);
        half2 edge;
        half joint=lmCut176(uv+float2(.048,.065),dim,float2(.0013,.0014),edge);
        float2 slab=floor((uv+float2(.048,.065))/dim);
        half delta=(speckle(slab)-.5)*.052;
        half dirt=1.-smoothstep(-.331,.26,p.y+.21*tint);
        b*=(1.+delta+.062*grains+.132*tint)*(1.-joint*.434);
        b*=1.-half3(.156,.142,.168)*dirt;
        rough=.379+.181*joint+.087*dirt+.046*grit;
        slope=finish*.054-edge*.274;
    }else if(k==228){
        b*=.98+.07*grains+.132*tint;
        rough=.328+.114*tint+.097*grit;
        f0=.057;
        half rim=pow(1.-saturate(dot(n,v)),3.);
        indirect+=half3(.018,.023,.025)*rim*(1.-_LMNight);
    }else if(k==229 || k==230){
        // The stagger is discontinuous only at the bed joint. Derivatives are
        // taken on the unshifted domain so mortar doesn't flicker on alternate courses.
        bool guide=k==230;
        float2 q=p.x< -164.04?p.zx:p.xz;
        float2 pixel=max(fwidth(q),.0001);
        float2 dim=guide?float2(.32,.32):float2(.108,.216);
        q+=guide?(p.x< -164.04?float2(.041,166.16):float2(.091,295.16)):float2(.024,.053);
        if(!guide)q.y+=frac(.5*floor(q.x/dim.x))*.216;
        float2 d=(frac(q/dim+.5)-.5)*dim;
        float width=guide?.0016:.0017;
        float2 seams=lmBand(abs(d),float2(width,width),pixel);
        float2 roll=lmBand(abs(d),float2(width+.0026,width+.0026),pixel);
        half bed=max(seams.x,seams.y);
        half lip=max(roll.x,roll.y)-bed;
        half wear=(speckle(floor(q/dim))-.5)*(1.-smoothstep(.041,.17,max(pixel.x,pixel.y)));
        half2 edge=sign(d)*(roll-seams)*saturate(.012/pixel);
        half fade=(LM_ROUGH(6,uv*.421).r-.63);
        b*=clamp(.982+wear*(guide?.054:.159)+.236*tint+.237*grit+.138*fade,.69,1.26);
        b*=1.-.41*bed+.061*lip;
        slope=(LM_WRAP(_PaveNormal,uv*.433).rg-.5)*.249-(p.x< -164.04?edge.yx:edge)*.24;
        if(p.x< -164.5 && p.x> -169.1 && p.y<-.32){
            half wallDust=1.-smoothstep(.012,.47,-164.61-p.x);
            b*=half3(1.053,1.031,.968)*(1.-.193*wallDust);
        }
        rough=.68+.116*bed+.178*fade+.081*grains;
    }else if(k==232 || k==233){
        half verdigris=smoothstep(.1,.415,tint+.47*grit+.25*grains+(k==232?.066:0.));
        b=lerp(b*(.98+.33*grains+.53*grit),half3(.041,.089,.079),verdigris*.684);
        f0=(k==233?.083:.058)-verdigris*.027;
        rough=clamp((k==233?.337:.529)+.226*verdigris+.16*grains,.242,.823);
        slope=finish*.136+(LM_WRAP(_PlasterNormal,uv*2.07).rg-.5)*.177;
        half rim=pow(1.-saturate(dot(n,v)),2.5);
        indirect+=(.019+.49*rim)*half3(.132,.123,.096)*(1.-.94*_LMNight);
    }else if(k==231){
        half distress=smoothstep(.24,.44,-grit-.55*tint);
        if(p.x< -164.45 && p.y<-.302){
            // Abrasion on the painted line exposes the exact running bond
            // beneath it. The islands disappear before reaching subpixel size.
            half abrasion=LM_WRAP(_Plaster,uv*4.27).g;
            half breakUp=LM_ROUGH(8,uv*.783).r;
            half spray=LM_WRAP(_Chips,uv*1.477).r;
            half peel=clamp(.51*abrasion+.36*breakUp+.35*spray,0.,1.);
            half row=floor(p.z/.103);
            float2 joint=abs(frac((p.xz+float2(.104*row,0.))/float2(.208,.103)+.5)-.5);
            half grout=1.-smoothstep(.009,.023,min(joint.x,joint.y));
            half hole=smoothstep(.591,.687,peel+.052*grout);
            half mixPaint=lerp(.126,hole,1.-smoothstep(.003,.013,max(fwidth(p.x),fwidth(p.z))));
            b=lerp(b,half3(.242,.226,.211),mixPaint);
            b*=1.-.161*grout*(1.-smoothstep(.002,.018,fwidth(p.z)));
        }
        b*=.927+.23*grains+.18*tint-.616*distress;
        rough=.625+.115*distress;
        slope=finish*.49;
    }
}

