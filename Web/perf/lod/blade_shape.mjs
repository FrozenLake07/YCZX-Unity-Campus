import {paintShoot} from './shoot.mjs'
// Web-only treatment for the existing four-point reduction of an authored nine-point leaf.
// Leave the full-resolution foliage, stems, alpha textures, indices and collision untouched.
const margin=.045
const span=1-2*margin
const broad=[[0,0],[.117,.36],[.303,.49],[.552,.50],[.756,.31],[1,0],
             [.765,-.345],[.472,-.50],[.205,-.435]]
const plane=[[0,0],[.254,.475],[.426,.275],[.662,.50],[.607,.155],[1,0],
             [.627,-.165],[.682,-.50],[.274,-.47]]
const clamp=(v,lo,hi)=>Math.min(hi,Math.max(lo,v))
const masks=new Map()
const contours=new Map()
const painted=new WeakSet()

function contour(slot){
  if(contours.has(slot))return contours.get(slot)
  const original=slot===3?plane:broad,curve=[]
  // The controls are empirical medians in local blade coordinates. Keep the plane
  // tree's five distinct lobes and taper the other leaf families at the tip.
  const tension=slot===3?.09:.42
  for(let i=0;i<9;++i){
    const a=original[(i+8)%9],b=original[i],c=original[(i+1)%9],d=original[(i+2)%9]
    for(let j=0;j<10;++j){
      const t=j*.1,t2=t*t,t3=t2*t
      const component=k=>{
        const m0=i===0||i===5?c[k]-b[k]:tension*(c[k]-a[k])
        const m1=i===4||i===8?c[k]-b[k]:tension*(d[k]-b[k])
        return (2*t3-3*t2+1)*b[k]+(t3-2*t2+t)*m0+(-2*t3+3*t2)*c[k]+(t3-t2)*m1
      }
      const x=component(0),y=component(1)
      const tooth=i*10+j
      const rate=slot===1?.023:slot===3?.018:.008
      curve.push([x,y*(1-(tooth%3===1?rate:0))])
    }
  }
  const area=Math.abs(curve.reduce((v,[x,y],i)=>{
    const b=curve[(i+1)%curve.length]
    return v+x*b[1]-y*b[0]
  },0))*.5
  const shape={edge:curve,area}
  contours.set(slot,shape)
  return shape
}

export function leafMask(slot){
  if(masks.has(slot))return masks.get(slot)
  const {edge,area}=contour(slot),size=128
  const data=new Uint8Array(size*size*4)
  // Supersample the outline horizontally with an even-odd scan conversion.
  const hits=new Uint8Array(size*size)
  for(let row=0;row<size*4;row++){
    const y=((row+.5)/(size*4)-.5)/span,cut=[]
    for(let i=0;i<edge.length;i++){
      const [x0,y0]=edge[i],[x1,y1]=edge[(i+1)%edge.length]
      if((y0<=y)===(y1<=y))continue
      cut.push(((x0+(x1-x0)*(y-y0)/(y1-y0))*span+margin)*size*4)
    }
    cut.sort((a,b)=>a-b)
    for(let j=0;j+1<cut.length;j+=2)for(let x=Math.ceil(cut[j]-.5);x+.5<cut[j+1];x++){
      if(x>=0&&x<size*4)hits[(row>>2)*size+(x>>2)]++
    }
  }
  const falloff=x=>Math.exp(-x*x)
  for(let j=0;j<size;j++)for(let i=0;i<size;i++){
    const x=((i+.5)/size-margin)/span,v=((j+.5)/size-.5)/span
    const z=Math.abs(v+.011*Math.sin(x*5))
    const phase=(x-.53*z-.11*z*z+(v<0?.037:0))*(slot===3?5.3:7.4)
    const veins=falloff((phase-Math.round(phase))/.061)
    const spine=falloff(z/(.016-.010*clamp(x,0,1)))
    const tint=(.97+.072*x-.16*z+.043*Math.cos(phase*6.28)+.022*Math.sin(x*78+v*27))
    const green=tint+.086*veins+.245*spine
    const k=j*size+i
    data[4*k]=Math.round(170*clamp(green+.073*spine,0,1.5))
    data[4*k+1]=Math.round(170*clamp(green,0,1.5))
    data[4*k+2]=Math.round(170*clamp(tint+.034*veins+.071*spine,0,1.5))
    data[4*k+3]=Math.round(hits[k]*255/16)
  }
  const result=paintShoot(slot,{data,size,area})
  masks.set(slot,result)
  return result
}

export function shapeLeaves(d) {
  if(d.layer!==26||d.kind!=='tree'||painted.has(d))return 0
  const p=d.position,t=d.index,s=d.surface
  if(!s)throw Error('Run prepare(draw,studyUV) before shapeLeaves(draw)')
  // Only the L1/L2 reduced charts use independent, consistently indexed four-point
  // groups. The unmodified L0 fan begins [0,1,2], [0,2,8] and is never touched.
  const quads=(i,a)=>t[i+1]===a+1&&t[i+2]===a+2&&t[i+3]===a&&t[i+4]===a+2&&t[i+5]===a+3
  let first=0
  while(first<t.length&&s[t[first]*4+3]!==3)first+=3
  if(first===t.length||!quads(first,t[first]))return 0
  for(let j=first;j<t.length;j+=6){
    const a=t[j]
    if(!quads(j,a)||s[a*4+3]!==3)return 0
  }
  const area=leafMask(d.slot).area
  const width=.50/area
  const low=[Infinity,Infinity,Infinity],high=low.map(v=>-v)
  let total=0
  for(let j=first;j<t.length;j+=6){
    const index=t[j]
    const a=index*3
    // Re-centre each blade's two existing triangles as a tight chart. Restore
    // exactly the original projected area after applying the authored leaf mask.
    for(let k=0;k<3;k++){
      const f=a+k
      const ctr=(p[f]+p[f+3]+p[f+6]+p[f+9])*.25
      const u=(p[f+6]-p[f])*.5/span
      const v=(p[f+3]-p[f+9])*.5*width/span
      p[f]=ctr-u-v
      p[f+3]=ctr-u+v
      p[f+6]=ctr+u+v
      p[f+9]=ctr+u-v
      low[k]=Math.min(low[k],p[f],p[f+3],p[f+6],p[f+9])
      high[k]=Math.max(high[k],p[f],p[f+3],p[f+6],p[f+9])
    }
    for(let i=0;i<4;i++){
      const k=(index+i)*4
      s[k]=i>=2?1:0
      s[k+1]=i===1||i===2?1:0
      s[k+2]=1
    }
    total++
  }
  for(let i=0;i<3;++i){
    d.local[i]=Math.min(d.local[i],low[i])
    d.local[3+i]=Math.max(d.local[3+i],high[i])
  }
  painted.add(d)
  return total
}
