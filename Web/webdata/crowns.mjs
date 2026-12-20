// Optional bird's-eye geometry for the dedicated LMCrowns projection atlas.
// Only vertical impostors are replaced. Full 3D trees and ground meshes stay put.
import {treeKey,visibleCards} from "./schedule.mjs"

const cache = new WeakMap()
const corners = [[.003,.002],[.997,.002],[.997,.998],[.003,.998]]
const pivots = [.0316,.02014,-.00384,.017,.03742,.00219]
function build(draw) {
  if (draw.layer !== 5 || draw.uvDim !== 4) throw new Error("Expected LuMing crown cards")
  const {position:p, rgba:c, uv} = draw
  const byRoot = new Map()
  for(let i=0;i<c.length;i+=4) {
    const species = c[i+3]
    if (species>=6) continue
    const x=uv[i+2], z=uv[i+3], id=treeKey(x,z)
    const j=i/4*3, h=p[j+1]
    const tree=byRoot.get(id)
    if (tree) {
      tree.lo=Math.min(tree.lo,h)
      tree.hi=Math.max(tree.hi,h)
      continue
    }
    const side=uv[i]*4%1-.5+pivots[species]
    let ax=(p[j]-x)*Math.sign(side), az=(p[j+2]-z)*Math.sign(side)
    const length=Math.hypot(ax,az)
    if(length<.0001) {ax=1;az=0}
    else {ax/=length;az/=length}
    byRoot.set(id,{id,x,z,ax,az,lo:h,hi:h,species,start:i})
  }
  const trees=[...byRoot.values()]
  const position=new Float32Array(12*trees.length), normal=new Float32Array(position.length)
  const rgba=new Uint8Array(16*trees.length), rgb=new Uint8Array(12*trees.length)
  const tex=new Float32Array(16*trees.length)
  const Index=trees.length*4<=65536 ? Uint16Array : Uint32Array
  const index=new Index(6*trees.length)
  const bounds=[Infinity,Infinity,Infinity,-Infinity,-Infinity,-Infinity]
  for(let i=0;i<trees.length;i++) {
    const t=trees[i]
    const w=(t.hi-t.lo)/.996
    t.center=t.lo+(.63-.002)*w
    const y=t.center+.081*w
    for(let j=0;j<4;j++) {
      const [s,v]=corners[j]
      // Reflection in Z also changes the local "across" axis. The upper
      // normal of the resulting horizontal card must point along +Y.
      const u=t.ax*(s-.5)+t.az*(v-.5), q=t.az*(s-.5)-t.ax*(v-.5)
      const vertex=i*4+j, nx=1.63*u, nz=1.63*q
      const inv=1/Math.hypot(nx,.43,nz)
      position.set([t.x+u*(1.34*w),y,t.z+q*(1.34*w)],vertex*3)
      normal.set([nx*inv,.43*inv,nz*inv],vertex*3)
      tex.set([(t.species%3+s)/3,(Math.floor(t.species/3)+v)/2,t.x,t.z],vertex*4)
      rgba.set(c.subarray(t.start,t.start+4),vertex*4)
      rgb.set(c.subarray(t.start,t.start+3),vertex*3)
      for(let k=0;k<3;k++) {
        bounds[k]=Math.min(bounds[k],position[vertex*3+k])
        bounds[k+3]=Math.max(bounds[k+3],position[vertex*3+k])
      }
    }
    for(const [j,corner] of [0,1,2,0,2,3].entries()) index[i*6+j]=i*4+corner
  }
  const top={layer:5,kind:"crowns",slot:-1,position,normal,rgba,rgb,uv:tex,uvDim:4,
             aux:null,auxDim:0,index,matrices:null,paint:null,bounds,local:bounds}
  const value={trees,top}
  cache.set(draw,value)
  return value
}

export function crownGeometry(draw) {
  return (cache.get(draw) ?? build(draw)).top
}

// Custom shaders may blend the two representations continuously using
// crownGeometry(). The inexpensive CPU selection uses a hysteresis band.
// Reuse the returned overhead set on the next call for this same parcel.
export function splitCanopy(draw,camera,roots=new Set(),previous=null,threshold=.63) {
  const pos=camera.x==null ? camera : [camera.x,camera.y,camera.z]
  const {trees,top}=cache.get(draw) ?? build(draw)
  const overhead=new Set(), hideSide=new Set(),hideTop=new Set()
  for(const t of trees) {
    if(roots.has(t.id)) {
      hideSide.add(t.id)
      hideTop.add(t.id)
      continue
    }
    const rise=Math.max(0,pos[1]-t.center)
    const angle=rise/Math.max(.001,Math.hypot(pos[0]-t.x,rise,pos[2]-t.z))
    const hit=angle>threshold-(previous?.has(t.id) ? .08 : 0)
    if(hit) {
      overhead.add(t.id)
      hideSide.add(t.id)
    } else hideTop.add(t.id)
  }
  return {top,sideIndex:visibleCards(draw,hideSide),topIndex:visibleCards(top,hideTop),overhead}
}
