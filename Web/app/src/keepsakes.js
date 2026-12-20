// Only included in the opt-in local edition. Each photograph is a tiny
// solid, lit print in the room, with a non-image border and paper back.
import * as T from 'three/webgpu'
import { texture, uv, vec3, select, smoothstep } from 'three/tsl'

const up=new T.Vector3(0,1,0)
function paper({right,width,height}){
 const positions=[],st=[],tri=[]
 const r=new T.Vector3(...right),f=new T.Vector3().crossVectors(up,r)
 for(let k=0;k<12;k++){
   const x=k%4===1||k%4===2?1:-1,y=k%4>=2?1:-1
   const edge=k<8?.0014:0
   const p=r.clone().multiplyScalar(x*(width*.5+edge)).addScaledVector(f,y*(height*.5+edge))
   positions.push(p.x,k<4?0:.001,p.z)
   if(k<8)st.push(-.1,-.1)
   else st.push(.5+x*.5,.5+y*.5)
 }
 for(let i=0;i<8;i++){
   const j=(i&4)+(i+1)%4
   tri.push(i,j,j+4,i,j+4,i+4)
 }
 tri.push(0,2,1,0,3,2,8,9,10,8,10,11)
 const mesh=new T.BufferGeometry()
 mesh.setIndex(tri)
 mesh.setAttribute('position',new T.Float32BufferAttribute(positions,3))
 mesh.setAttribute('uv',new T.Float32BufferAttribute(st,2))
 mesh.computeVertexNormals()
 mesh.computeBoundingSphere()
 return mesh
}
function printMesh(spec,image,env){
 image.colorSpace=T.SRGBColorSpace
 image.anisotropy=8
 image.minFilter=T.LinearMipmapLinearFilter
 const material=new T.MeshBasicNodeMaterial({side:T.DoubleSide})
 const day=smoothstep(.13,.69,env.sunDir.y)
 const ink=select(uv().x.lessThan(0),vec3(.86,.848,.81),texture(image,uv()).rgb)
 material.colorNode=ink.mul(vec3(.915,.91,.89)).mul(day.mul(.29).add(.71))
 const obj=new T.Mesh(paper(spec),material)
 obj.position.fromArray(spec.center)
 if(__QA__)obj.userData.physicalPaper=true
 obj.userData.skipMirror=true
 obj.userData.roomOnly=true
 return obj
}
async function readPrint(name){
 const response=await fetch('art/'+name,{signal:AbortSignal.timeout(16000),cache:'no-store'})
 if(!response.ok)throw Error('Unavailable texture')
 const url=URL.createObjectURL(await response.blob())
 try{return await new T.TextureLoader().loadAsync(url)}
 finally{URL.revokeObjectURL(url)}
}

export function keepsakes({scene,env,player,camera,ui,state,world,root,records}){
 const sheets=records.map(r=>({...r,center3:new T.Vector3(...r.center),retry:0,failures:0}))
 let index=-1,original=null,touch=null,hold=0
 function prepare(s){
   if(s.obj||s.wait||s.retry>performance.now())return
   s.wait=readPrint(s.name).then(bitmap=>{
     s.obj=printMesh(s,bitmap,env)
     s.obj.visible=false
     scene.add(s.obj)
     s.failures=0
     world.dirty=true
   }).catch(()=>{
     s.retry=performance.now()+350*(++s.failures)
   }).finally(()=>{s.wait=null})
 }
 function fit(){
   const shot=sheets[index]
   if(!shot)return
   camera.position.fromArray(shot.eye)
   camera.lookAt(shot.center3.x,shot.center3.y+.001,shot.center3.z)
   camera.near=.022
   camera.fov=Math.max(26,Math.min(120,38/camera.aspect))
   camera.updateProjectionMatrix()
   camera.updateMatrixWorld()
 }
 function go(i){
   if(!original&&(i<0||i>=sheets.length||!state.ready||ui.panelName||state.stopped))return
   player.resetInput()
   if(!original){
     original={p:camera.position.clone(),rot:camera.quaternion.clone(),
       fov:camera.fov,near:camera.near,hidden:ui.hud.hidden,portrait:camera.aspect<.85}
     ui.hud.hidden=true
     ui.take=false
     document.getElementById('notice').hidden=true
   }
   if(i<0||i>=sheets.length){
     index=-1
     const q=original
     original=null
     camera.position.copy(q.p)
     camera.quaternion.copy(q.rot)
     camera.fov=q.fov
     camera.near=q.near
     if(q.portrait!==(camera.aspect<.85))player.adapt()
     camera.updateProjectionMatrix()
     camera.updateMatrixWorld()
     ui.hud.hidden=q.hidden
   }else{
     index=i
     const s=sheets[i]
     s.failures=s.retry=0
     prepare(s)
     fit()
   }
   world.startup=world.dirty=true
   state.ready=world.ready=false
   document.getElementById('loader').hidden=false
 }
 function update(){
   for(const s of sheets){
     const p=camera.position,active=s===sheets[index]
     const near=Math.abs(p.y-s.center3.y)<3.45&&p.distanceToSquared(s.center3)<13*13
     if(active||near)prepare(s)
     if(s.obj)s.obj.visible=active||near
     if(active&&!s.obj){
       if(s.failures>=2){
         go(-1)
         ui.notice('照片暂时无法载入，已返回漫游')
       }
       return false
     }
   }
   return true
 }
 // Capture before the browser toggles caret browsing or game input consumes Tab.
 addEventListener('keydown',e=>{
   if(e.isComposing||e.altKey||e.metaKey||e.ctrlKey)return
   if(e.code==='F7'){
     e.preventDefault()
     e.stopImmediatePropagation()
     if(!e.repeat&&!ui.panelName&&state.ready)go(index+1)
   }else if(index>=0){
     if(e.code==='Escape'||e.code==='Tab'){
       e.preventDefault()
       if(!e.repeat)go(-1)
     }
     e.stopImmediatePropagation()
   }
 },true)
 const badge=ui.hud.querySelector('.brand')
 // Leave a mouse drag over the title completely transparent. Touch users
 // can hold the existing wordmark, tap to advance or hold again to return.
 if(navigator.maxTouchPoints>0||matchMedia('(pointer:coarse)').matches){
   badge.style.pointerEvents='auto'
   badge.style.touchAction='none'
   badge.addEventListener('contextmenu',e=>e.preventDefault())
   badge.addEventListener('pointerdown',e=>{
     if(e.pointerType!=='touch'||!e.isPrimary||!ui.canMove())return
     badge.setPointerCapture(e.pointerId)
     hold=setTimeout(()=>{hold=0;go(0)},850)
   })
   const stop=()=>{clearTimeout(hold);hold=0}
   for(const name of ['pointerup','pointercancel','lostpointercapture'])badge.addEventListener(name,stop)
   addEventListener('blur',stop)
 }
 root.addEventListener('pointerdown',e=>{
   if(index<0||!e.isPrimary||!state.ready)return
   touch={id:e.pointerId,x:e.clientX,y:e.clientY,t:performance.now()}
   root.setPointerCapture(e.pointerId)
 })
 root.addEventListener('pointerup',e=>{
   if(!touch||index<0||e.pointerId!==touch.id)return
   const down=touch;touch=null
   if(Math.hypot(e.clientX-down.x,e.clientY-down.y)<22)go(performance.now()-down.t>=620?-1:index+1)
 })
 root.addEventListener('pointercancel',()=>{touch=null})
 return {get active(){return index>=0},fit,update}
}
