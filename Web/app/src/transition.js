// Blend a pair of levels without ever drawing two opaque copies of the same
// leaf. The complementary screen-space tests also apply to the depth pass.
// The owner is the physical tree/plant, not the file a level arrived in.
import * as T from 'three/webgpu'
import {attribute,interleavedGradientNoise,screenCoordinate,abs,select} from 'three/tsl'
import {treeKey,shrubOffset} from '../../webdata/schedule.mjs'

const mode=__QA__?new URLSearchParams(location.search).get('switch')||'on':'on'
const foliage=d=>d.kind==='tree'||d.kind==='shrub'
const cards=d=>d.layer===5||d.layer===6
export const flowers=d=>d.kind==='botany'||d.kind==='lotus'
export const blends=d=>mode!=='off'&&(foliage(d)||cards(d)||(mode!=='trees'&&flowers(d)))
export function transitionMask(m,env,d){
 if(!blends(d))return
 const shift=attribute('handover','vec2')
 // abs(x)-1 is the start time. A negative x winds the same threshold
 // back down, retaining the exact set of visible samples on a U-turn.
 const clock=env.lodTime.add(1).sub(abs(shift.x)).mul(abs(shift.y)).saturate()
 const t=select(shift.x.lessThan(0),clock.oneMinus(),clock)
 const noise=interleavedGradientNoise(screenCoordinate.xy)
 m.maskNode=select(shift.y.greaterThan(0),noise.lessThan(t),noise.greaterThanEqual(t))
}
function cardsByKey(d){
 const ids=new Map()
 for(let i=0;i<d.position.length/3;i++){
   let root
   if(d.layer===6){
     const tag=d.rgba[4*i+3]
     if(!d.aux||(tag!==8&&tag!==9))continue
     root=treeKey(d.aux[2*i],d.aux[2*i+1])+shrubOffset
   }else root=treeKey(d.uv[4*i+2],d.uv[4*i+3])
   let list=ids.get(root)
   if(!list)ids.set(root,list=[])
   list.push(2*i)
 }
 return ids
}
export function attachGate(g,d){
 if(!blends(d))return
 const attr=cards(d)?new T.BufferAttribute(new Float32Array((d.position.length/3)*2),2):
   new T.InstancedBufferAttribute(new Float32Array(d.matrices?d.matrices.length/8:2),2)
 g.setAttribute('handover',attr.setUsage(T.DynamicDrawUsage))
}
const cardIndex=new WeakMap()
export function writeGate(mesh,d,ids,gate,far){
 const a=mesh.geometry.attributes.handover
 if(!a)return
 const pixels=a.array
 let dirty=false,used=false
 if(cards(d)){
   if(!far.size&&!mesh.userData.mixed)return
   let index=cardIndex.get(d)
   if(!index)cardIndex.set(d,index=cardsByKey(d))
   const last=mesh.userData.lastGate||new Map()
   const current=new Map()
   for(const [root,g] of far){
     const list=index.get(root)
     if(!list)continue
     current.set(root,g)
     used=true
     if(last.get(root)===g)continue
     for(const j of list){pixels[j]=g[0];pixels[j+1]=g[1]}
     dirty=true
   }
   for(const root of last.keys())if(!current.has(root)){
     for(const j of index.get(root)){pixels[j]=0;pixels[j+1]=0}
     dirty=true
   }
   mesh.userData.lastGate=current
 }else{
   if(!gate&&!mesh.userData.mixed)return
   const count=ids?.length??1
   for(let i=0;i<count;i++){
     const pair=gate?.get(ids?ids[i]:-1)
     const x=pair?Math.fround(pair[0]):0,y=pair?Math.fround(pair[1]):0
     const j=i*2
     if(y)used=true
     if(pixels[j]!==x||pixels[j+1]!==y){
       pixels[j]=x;pixels[j+1]=y;dirty=true
     }
   }
   // When the next visible set grows, newly addressed slots must not carry
   // a previous occupant's coverage. Clear recycled instance slots now.
   if(count*2<pixels.length&&mesh.userData.mixed){pixels.fill(0,count*2);dirty=true}
 }
 mesh.userData.mixed=used
 if(dirty)a.needsUpdate=true
}
const rootFor=(e,i)=>treeKey(e.roots[2*i],e.roots[2*i+1])+(e.kind==='shrub'?shrubOffset:0)
const url=item=>item?.e.url

export class Exchange{
 constructor(time){
   this.time=time
   this.current=new Map()
   this.active=new Map()
   this.lastShadow=0
   this.next=Infinity
 }
 tick(dt){
   this.time.value+=dt
   const now=this.time.value
   if(!this.active.size)return 0
   if(now>=this.next)return 2
   if(now-this.lastShadow>.082){this.lastShadow=now;return 1}
   return 0
 }
 plan(plan,roots,reset){
   const now=this.time.value
   if(reset)this.active.clear()
   const next=new Map()
   for(const e of plan.visible){
     if(!blends(e))continue
     if(foliage(e)){
       for(const i of plan.instances.get(e.url))next.set(rootFor(e,i),{e,i})
     }else if(flowers(e))next.set(e.key,{e,i:-1})
   }
   const change=(root,prev,item)=>{
     if(url(prev)===url(item))return
     const period=typeof root==='number'?.45:.35
     const old=this.active.get(root)
     const retreat=old&&old.stop>now&&url(old.prev)===url(item)&&url(old.item)===url(prev)
     const start=retreat?now-(old.stop-now):now
     const sign=retreat?-old.sign:1
     const stamp=sign*(start+1)
     this.active.set(root,{prev,item,start,stop:start+period,sign,
       entering:[stamp,sign/period],leaving:[stamp,-sign/period]})
   }
   if(!reset){
     for(const [key,item] of next)change(key,this.current.get(key),item)
     for(const [key,item] of this.current)if(!next.has(key))change(key,item,undefined)
   }
   this.current=next
   const visible=plan.visible.slice(),instances=new Map(plan.instances)
   const present=new Set(visible.map(e=>e.url)),gates=new Map(),far=new Map()
   this.next=Infinity
   const show=(key,item,params,retain)=>{
     if(!item){
       if(typeof key==='number'){
         roots.delete(key)
         far.set(key,params)
       }
       return
     }
     const {e,i}=item,id=e.url
     if(retain){
       plan.keep.add(id)
       if(!present.has(id)){present.add(id);visible.push(e)}
       if(i!==-1){
         if(!instances.has(id))instances.set(id,[])
         else if(instances.get(id)===plan.instances.get(id))instances.set(id,instances.get(id).slice())
         instances.get(id).push(i)
       }
     }
     if(!gates.has(id))gates.set(id,new Map())
     gates.get(id).set(i,params)
   }
   for(const [key,x] of this.active){
     if(x.stop<=now){this.active.delete(key);continue}
     this.next=Math.min(this.next,x.stop)
     show(key,x.prev,x.leaving,true)
     show(key,x.item,x.entering,false)
   }
   return {visible,instances,gates,far}
 }
}

