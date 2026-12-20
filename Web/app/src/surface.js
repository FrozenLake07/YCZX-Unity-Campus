// Material coordinates in metres, former Unity +Z north. Do the planar
// projection once, before the vertex upload. Each triangle keeps one source
// paint id, including trim pieces batched into the same building.
import {shapeLeaves} from '../../perf/lod/blade_shape.mjs'
export const layers=['rough','plaza','weave','pin','amber','lakeside','cement','road','meadow','stone','wood','grass','bark','plinth','plaster','pores','fibre','blades','loam','rock','rosewood','gravel']
export function prepare(draw,studyUV){
 const {position:p,normal:n,layer,rgba:c,uv,uvDim,aux}=draw
 const print=studyUV?.(draw)
 const tiles=draw.surface=new Float32Array(4*p.length/3)
 let badge=false,gallery=false
 if(layer===7)return
 const cards=layer===5||layer===6
 for(let i=0,j=0;i<tiles.length;i+=4,j+=3){
   const tag=c?.[i+3]||0
   const x=p[j],y=p[j+1],z=-p[j+2],ax=Math.abs(n[j]),ay=Math.abs(n[j+1]),az=Math.abs(n[j+2])
   let u=ax>ay&&ax>az?z:x, v=ay>=ax&&ay>=az?z:y
   let type=0
   if(draw.kind==='botany'||draw.kind==='lotus'){
     u=c[i]/255;v=c[i+1]/255;type=c[i+2]
   }else if(cards){
     u=uv[uvDim*i/4];v=uv[uvDim*i/4+1]
   }else if(layer===27){
     u=aux[i];v=aux[i+1]
   }else if(layer===26){
     u=(x+z)*.93;v=y*.39
   }else if(layer===28||layer===29||layer===4||layer===3||layer>=10&&layer<=12){
     u=x;v=z
   }else if(tag>=204 && tag<=207||tag>=216 && tag<=218){
     if(print){ u=print[i/2];v=print[i/2+1] }
   }else if(tag===191){
     u=c[i]/255;v=c[i+1]/255;gallery=true
   }else if(tag===190){
     u=c[i]/255;v=c[i+1]/255;badge=true
   }else if(tag===20){type=1;u=(u+.15)/3.9;v=(v+108.917154)/3.956
   }else if(tag===21){type=2;u=(u-.065)/3.604;v=(v-19.879)/4.320
   }else if(tag===22){type=3;u=(u-73.521821)/3.5562857;v=(v+167.822179)/3.5562857
   }else if(tag===23){type=4;u/=1.389;v/=1.389
   }else if(tag===24){type=5;u=(u-66.91)/2.208;v=(v+217.541)/2.208
   }else if(tag>=25&&tag<=28){type=6;u/=6.713;v/=6.713
   }else if(tag===2||tag===211){type=7;u/=5.7;v/=5.7
   }else if(tag===1||tag===13||tag===14){type=8;u/=2.47;v/=2.47
   }else if(tag===11){type=19;u*=.314;v*=.314
   }else if(tag===35){type=18;u*=.46;v*=.46
   }else if(tag===176||tag===210){type=21;u*=.764;v*=.764
   }else if(tag===3){type=9;u*=.69;v*=.69
   }else if(tag===4||tag===5||tag===179){type=20
     if(tag!==4){const s=u;u=v;v=s}
     u*=.53;v*=1.77
   }else if(tag===245||tag===246||tag===247||tag===248||tag===249||tag===250||tag===251||tag===252){type=10
     if(tag>=245&&tag<=247){
       const s=(x-40.0837814-z-49.13999282)*Math.SQRT1_2,t=(x-40.0837814+z+49.13999282)*Math.SQRT1_2
       if(tag===247){
         const sign=s*1.7320508+t<=0?1:-1, X=s-sign*.75,Y=t+sign*1.2990381
         let theta=Math.atan2(Y,X)-(sign===1?2.0943951:-1.04719755)
         if(theta<-.1)theta+=Math.PI*2
         u=ay>.65?sign*(Math.hypot(X,Y)-1.5):y-12.914
         v=-sign*theta*1.5
       }else{
         u=tag===245?t:s;v=tag===245?s:t
         if(ay<.65){if((tag===245)===(Math.abs(n[j]+n[j+2])>Math.abs(n[j]-n[j+2])))v=u;u=y-12.164}
       }
     }
     u=.23+u/.954;v=.1+v/1.832
   }else if(tag===12){type=11;u*=.8;v*=.8
   }else if(tag===178||tag===193||tag===199){type=12;u*=1.5;v*=.51
   }else{u*=.62;v*=.62}
   tiles[i]=u;tiles[i+1]=v;tiles[i+2]=type;tiles[i+3]=tag
 }
 if(layer===26){
   // The fourth authored UV is height in this crown. Keep it for both
   // the underside's soft occlusion and the season colour at every LOD.
   const h=draw.crownHeight=new Uint8ClampedArray(p.length/3)
   for(let i=0;i<h.length;i++)h[i]=uv[i*4+3]*255
   shapeLeaves(draw)
 }
 draw.print=!!print
 draw.badge=badge
 draw.gallery=gallery
 if(!cards){draw.uv=null;draw.aux=null;draw.rgba=null}
}
