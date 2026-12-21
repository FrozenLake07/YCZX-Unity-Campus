import * as T from 'three/webgpu'
import { schedule, activeRoots, visibleCards, instanceSelection } from '../../webdata/schedule.mjs'
import { CampusCollision } from '../../webdata/collision.mjs'
import { splitCanopy } from '../../perf/lod/steady-crowns.mjs'
import { familyRig } from './swans.js'
import {attachGate,writeGate,Exchange} from './transition.js'
import { site } from './boulevard.js'
import { stretchCards } from '../../webdata/avenue.mjs'
import { prepare } from './surface.js'
import { Decoders } from './decoders.js'

function same(a,b){
 if(a===b)return true
 if(!a||!b||a.length!==b.length)return false
 for(let i=0;i<a.length;i++)if(a[i]!==b[i])return false
 return true
}
function make(draw,mat){
 const g=new T.BufferGeometry()
 const {position,normal,surface,rgb,matrices,index}=draw
 g.setAttribute('position',new T.BufferAttribute(position,3))
 g.setAttribute('normal',new T.BufferAttribute(normal,3,normal instanceof Int16Array))
 g.setAttribute('survey',new T.BufferAttribute(surface,4))
 // 4 bytes per vertex also aligns to GPU vertex strides on WebGPU.
 const tint=new Uint8Array(position.length/3*4)
 for(let i=0,j=0;i<tint.length;i+=4,j+=3){
   tint[i]=rgb[j];tint[i+1]=rgb[j+1];tint[i+2]=rgb[j+2];tint[i+3]=draw.crownHeight?.[i]??255
 }
 g.setAttribute('pigment',new T.BufferAttribute(tint,4,true))
 // The immutable source is no longer needed once these bytes are interleaved.
 // Distant cards still use their source when splitting the canopy.
 if(draw.layer!==5&&draw.layer!==6&&draw.kind!=='swan'){
   draw.rgb=null
   draw.crownHeight=null
 }
 attachGate(g,draw)
 const mobileCards=draw.layer===5||draw.layer===6
 const indices=new T.BufferAttribute(mobileCards?index.slice():index,1)
 if(mobileCards)indices.setUsage(T.DynamicDrawUsage)
 g.setIndex(indices)
 g.boundingBox=new T.Box3(new T.Vector3(...draw.local.slice(0,3)),new T.Vector3(...draw.local.slice(3)))
 g.boundingSphere=g.boundingBox.getBoundingSphere(new T.Sphere())
 if(draw.kind==='swan')return familyRig(g,mat,draw.layer)
 const o=matrices?new T.InstancedMesh(g,mat,matrices.length/16):new T.Mesh(g,mat)
 if(matrices){
   if(draw.layer===26)g.setAttribute('treeSite',new T.InstancedBufferAttribute(new Float32Array(matrices.length/4),4).setUsage(T.DynamicDrawUsage))
   o.instanceMatrix.setUsage(T.DynamicDrawUsage)
   if(draw.paint)g.setAttribute('carTint',new T.InstancedBufferAttribute(new Float32Array(draw.paint.length),3))
   o.frustumCulled=true
 }
 o.matrixAutoUpdate=false
 o.castShadow=![3,4,28].includes(draw.layer)
 o.receiveShadow=draw.layer!==4
 o.name=draw.kind+'_'+draw.layer
 o.userData.skipMirror=draw.layer===4||draw.layer===28
 o.userData.roomOnly=draw.layer>=21&&draw.layer<=25
 if(draw.blocks)o.userData.blocks=draw.blocks
 if(matrices&&draw.layer!==28&&index.length>450)o.userData.batch=draw.layer
 o.userData.faces=index
 return o
}
function update(mesh,draw,ids,faces){
 if(mesh.userData.birds)return true
 if(!faces.length||(ids&&!ids.length))return false
 if(ids&&!same(mesh.userData.ids,ids)){
   const m=mesh.instanceMatrix.array, source=draw.matrices, C=mesh.geometry.attributes.carTint
   for(let j=0;j<ids.length;j++){
     const i=ids[j]
     for(let k=0;k<16;k++)m[j*16+k]=source[i*16+k]
     const pivots=mesh.geometry.attributes.treeSite
     if(pivots)site(pivots.array,j*4,source,i*16)
     if(C)C.array.set(draw.paint.subarray(i*3,i*3+3),j*3)
   }
   mesh.count=ids.length
   mesh.instanceMatrix.needsUpdate=true
   if(C)C.needsUpdate=true
   mesh.boundingSphere=null
   const pivots=mesh.geometry.attributes.treeSite
   if(pivots){
     pivots.needsUpdate=true
     mesh.computeBoundingSphere()
     mesh.boundingSphere.radius+=2.76
   }
   mesh.userData.ids=ids
 }
 if(!same(mesh.userData.faces,faces)){
   const g=mesh.geometry
   g.index.array.set(faces)
   g.index.needsUpdate=true
   g.setDrawRange(0,faces.length)
   mesh.userData.faces=faces
 }
 return true
}
function estimate(draws){
 let b=0
 for(const d of draws){
   for(const a of Object.values(d))if(ArrayBuffer.isView(a))b+=a.byteLength
   b+=d.position.length/3*4
 }
 return b
}

export class Regions{
  world=new CampusCollision()
  loaded=new Map()
  pending=new Set()
  pool=new Map()
  cache=new Map()
  shown=new Set()
  failures=new Map()
  retryAt=new Map()
  frustum=new T.Frustum()
  previous=new T.Vector3(0,-1e4,0)
  dataBytes=0
  totalBytes=0
  transfers=0
  generation=0
  last=0
  dirty=true
  uploads=0
  constructor(scene,index,paint,mobile,report,time){
    this.exchange=new Exchange(time)
    Object.assign(this,{scene,index,paint,mobile,report})
    this.startup=true
    this.quality=mobile?'small':'balanced'
    this.season=0
    this.maxActive=mobile?6:12
    this.decoders=new Decoders(mobile?2:4,data=>this.done(data))
  }
  drop(url){
    const item=this.cache.get(url)
    if(!item)return
    for(const mesh of item.meshes.values()){
      mesh.removeFromParent()
      mesh.userData.release?.()
      mesh.geometry.dispose()
      if(mesh.isInstancedMesh)mesh.dispose()
      this.shown.delete(mesh)
    }
    this.dataBytes-=item.bytes
    this.cache.delete(url)
    this.loaded.delete(url)
  }
  seasonTo(season){
    if(this.season===season)return
    this.season=season
    // All four seasons share the same cached geometry. The material
    // colours cherry leaves in the shader; bloom organ masks are in index.
    this.dirty=true
  }
  done({draws,url,error,season,id}){
    const task=this.pool.get(url)
    if(task?.id!==id)return
    this.pool.delete(url);this.pending.delete(url)
    if(error){
      this.regions.discard(url)
      const n=(this.failures.get(url)||0)+1
      this.failures.set(url,n)
      const delay=Math.min(12000,300*2**Math.min(n-1,6))
      this.retryAt.set(url,performance.now()+delay)
      setTimeout(()=>{this.dirty=true},delay+12)
      if(n===3)this.report('有一小部分景物正在重新加载')
      if(n>=4&&this.startup&&this.plan?.wanted.some(e=>e.url===url))
        this.onFatal?.(new Error('场景数据未能完整读入，请检查网络后重试。'+error))
    }else{
      this.totalBytes+=task.bytes
      this.transfers++
      this.failures.delete(url)
      this.retryAt.delete(url)
      if(!this.loaded.has(url)){
        const bytes=estimate(draws)
        this.dataBytes+=bytes
        this.loaded.set(url,draws)
        this.cache.set(url,{meshes:new Map(),bytes,seen:performance.now()})
      }
    }
    this.dirty=true
  }
  submit(entry){
    const url=entry.url, id=++this.generation
    this.pending.add(url)
    this.pool.set(url,{id,bytes:entry.bytes,kind:entry.kind})
    this.regions.payload(entry).then(payload=>this.decoders.send({id,url,season:0,payload,compact:this.efficient,snorm:this.snorm}))
      .catch(e=>this.done({id,url,error:e.message||'场景读取失败'}))
  }
  select(camera,force=false){
    const time=performance.now()
    const moved=camera.position.distanceToSquared(this.previous)>.049
    if(!force&&this.plan&&!this.dirty&&(!moved||time-this.last<33))return this.plan
    this.last=time
    this.dirty=false
    const hard=this.startup||camera.position.distanceToSquared(this.previous)>16||this.season!==this.lastSeason
    this.lastSeason=this.season
    this.previous.copy(camera.position)
    const mobile=this.quality==='small'
    const options={
      continuous:true,previous:this.plan,mobile,compact:this.efficient,quality:this.quality,foundation:true,
      prefetch:!this.startup,
      loaded:this.loaded,pending:this.pending,season:this.season,
      maxRequests:Math.max(0,(this.startup?12:this.maxActive)-this.pending.size),
      requestBytes:6000000,canRequest:url=>!this.retryAt.has(url)||time>=this.retryAt.get(url)
    }
    const plan=this.plan=schedule(this.index,camera.position,options)
    for(const entry of plan.request)this.submit(entry)
    this.world.sync(plan.collision,this.loaded)
    const current=new Set(), roots=activeRoots(plan)
    const overlay=this.exchange.plan(plan,roots,hard)
    let changed=false,gate=null
    const render=(d,item,ids,idx)=>{
      if(!idx.length||(ids&&!ids.length))return
      let mesh=item.meshes.get(d)
      if(!mesh){
        if(!d.surface)prepare(d)
        if(d.layer===5)stretchCards(d)
        mesh=make(d,this.paint.get(d))
        item.meshes.set(d,mesh);this.uploads++
      }
      writeGate(mesh,d,ids,gate,overlay.far)
      const version=mesh.geometry.index.version+(mesh.instanceMatrix?.version||0)
      if(!update(mesh,d,ids,idx))return
      // Grass is excluded from both shadow and reflection passes. Selecting a
      // different subset of blades must not invalidate either cached pass.
      if(d.layer!==28&&version!==mesh.geometry.index.version+(mesh.instanceMatrix?.version||0))changed=true
      if(!this.shown.has(mesh)){this.scene.add(mesh);if(d.layer!==28)changed=true}
      current.add(mesh)
    }
    for(const entry of overlay.visible){
      gate=overlay.gates.get(entry.url)
      const item=this.cache.get(entry.url)
      for(const d of this.loaded.get(entry.url)){
        let ids=overlay.instances.get(entry.url)
        if(d.kind==='grass')ids=instanceSelection(d,camera.position,plan.grassRange,{limit:plan.limits.get(entry.url)})
        if(d.layer===5){
          const cap=splitCanopy(d,camera.position,roots,item.previous,this.index)
          item.previous=cap.overhead
          render(d,item,null,cap.sideIndex)
          render(cap.top,item,null,cap.topIndex)
        }else render(d,item,ids,visibleCards(d,roots))
      }
    }
    for(const m of this.shown)if(!current.has(m)){m.removeFromParent();if(m.castShadow||!m.userData.skipMirror)changed=true}
    this.shown=current
    this.changed=this.changed||changed
    const max=(this.efficient?160:this.mobile?235:576)*1048576
    const evict=[]
    let need=0,missing=0
    for(const e of plan.wanted){
      need+=e.bytes
      if(!this.loaded.has(e.url))missing+=e.bytes
    }
    for(const [url,item] of this.cache){
      if(plan.keep.has(url))item.seen=time
      else evict.push([url,item])
    }
    evict.sort((a,b)=>a[1].seen-b[1].seen)
    for(const [url,item] of evict){
      if(this.dataBytes<=max&&time-item.seen<30000)break
      this.drop(url)
    }
    this.progress=1-missing/Math.max(1,need)
    this.ready=plan.collisionReady&&missing===0
    return plan
  }
}
