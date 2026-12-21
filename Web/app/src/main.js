import { compact, embedded, viewport, view } from './device.js'
import { requestBytes } from './network.js'
import * as T from 'three/webgpu'
import { decodeIndex } from '../../webdata/decode.mjs'
import { visibleCampus } from './visibility.js'
import { printView } from './post.js'
import { Visitor } from './controller.js'
import { adminWest } from './bearings.js'
import { precipitation } from './precipitation.js'
import { swans } from './swans.js'
import { mirror } from './lake.js'
import { assets } from './textures.js'
import { environment } from './sky.js'
import { finishes } from './materials.js'
import { Sections } from './sections.js'
import { Regions } from './stream.js'
import { Interface } from './interface.js'
import { keepsakes } from './keepsakes.js'

const $=id=>document.getElementById(id)
let root=$('campus')
const params=new URLSearchParams(location.search)
const client=globalThis.lmEntry
const compatible=params.get('compat')==='1'
const mobile=compact||compatible
client?.start()
viewport()
addEventListener('resize',viewport)
addEventListener('pageshow',viewport)
window.visualViewport?.addEventListener('resize',viewport)
window.visualViewport?.addEventListener('scroll',viewport)
document.addEventListener('focusin',viewport)
document.addEventListener('focusout',()=>requestAnimationFrame(viewport))
const boot=performance.now()
let died=false
function invalid(error){
 if(died)return
 died=true
 console.error(error)
 if(client){client.fail(error);return}
 $('loader').hidden=false
 $('stage').textContent='校园加载遇到问题'
 $('fault').textContent=error?.message||String(error)
 $('retry').hidden=false
}
addEventListener('unhandledrejection',e=>invalid(e.reason))
addEventListener('error',e=>{if(e.error)invalid(e.error)})
$('retry').onclick=()=>location.reload()

async function tour(){
 const ratio=()=>view.width/Math.max(1,view.height)
 const camera=new T.PerspectiveCamera(74,ratio(),.072,820)
 const scene=new T.Scene()
 async function makeRenderer(forceWebGL){
   const settings={canvas:root,antialias:!mobile,powerPreference:'high-performance',forceWebGL,alpha:false,reversedDepthBuffer:!forceWebGL}
   if(compatible)settings.outputBufferType=T.UnsignedByteType
   const device=new T.WebGPURenderer(settings)
   let timeout
   try{
     await Promise.race([device.init(),new Promise((_,reject)=>{
       timeout=setTimeout(()=>reject(Error('图形设备响应超时')),forceWebGL?16000:8000)
     })])
   }finally{clearTimeout(timeout)}
   device.onDeviceLost=()=>invalid(Error('图形设备连接已中断'))
   return device
 }
 async function openRenderer(){
   const gl=compatible||params.get('renderer')==='webgl'||!navigator.gpu
   try{return await makeRenderer(gl)}
   catch{
     // A canvas that briefly acquired WebGPU cannot be reused for WebGL.
     if(!gl){
       const replacement=root.cloneNode(false)
       root.replaceWith(replacement)
       root=replacement
       try{return await makeRenderer(true)}catch{}
     }
     throw Error('当前浏览器无法启动 WebGL 2 或 WebGPU')
   }
 }
 const state={time:1,season:0,weather:0,stopped:false,backend:'',ready:false,first:0}
 const setProgress=(title,progress)=>{
   if(died)return
   client?.progress(title,progress)
   if($('stage').textContent!==title)$('stage').textContent=title
   $('meter').style.width=(progress*100)+'%'
 }
 const readIndex=async()=>decodeIndex(await requestBytes(client?.index||'./data/index.json.gz'))
 setProgress('正在读取校园地图',.03)
 const [index,renderer]=await Promise.all([readIndex(),openRenderer()])
 if(died)return
 renderer.toneMapping=T.NeutralToneMapping
 renderer.outputColorSpace=T.SRGBColorSpace
 state.backend=renderer.backend.isWebGPUBackend?'WebGPU':'WebGL 2'
 // Many in-app WebViews present a high-density screen but a limited GPU.
 // Keep CSS controls at native size. Only shrink the drawing buffer.
 const efficient=compatible||(mobile&&(embedded||!renderer.backend.isWebGPUBackend)&&params.get('quality')!=='full')
 const high=compatible?1:efficient?1.22:mobile?1.58:1.65
 let density=efficient?Math.min(high,1.06):high
 const resize=()=>{
   if(view.width<1||view.height<1)return
   const cap=compatible?410000:efficient?630000:mobile?1400000:2750000
   const pixelRatio=Math.min(window.devicePixelRatio||1,density,Math.sqrt(cap/(view.width*view.height)))
   renderer.setPixelRatio(pixelRatio)
   renderer.setSize(view.width,view.height,false)
   camera.aspect=ratio()
   camera.updateProjectionMatrix()
 }
 resize()
 camera.coordinateSystem=renderer.coordinateSystem
 camera.updateProjectionMatrix()
 setProgress('正在铺设地面与光照',.105)
 const entry=params.get('place')==='admin-west'?adminWest:undefined
 const wanted=entry?.place??Number(params.get('place')??48)
 const place=index.landmarks[wanted]?wanted:48
 const regions=new Sections(index,mobile,efficient,place)
 const requested=compatible?'small':params.get('quality')
 const quality=['small','balanced','full'].includes(requested)?requested:(mobile?'small':'balanced')
 const season=Math.min(3,Math.max(0,parseInt(params.get('season'))||0))
 const resources=assets(index,mobile,f=>setProgress('正在铺设地面与光照',.105+.26*f),efficient)
 regions.prepare(place,quality,season,entry?.position).catch(()=>{})
 const textures=await resources
 const env=environment(renderer,scene,textures,mobile,efficient)
 env.efficient=efficient
 env.mirror=mirror(renderer,scene,mobile)
 env.pavement=mirror(renderer,scene,mobile,env)
 env.family=swans()
 env.particles=precipitation(scene,env,mobile)
 const mat=finishes(textures,env)
 const finalPass=printView(renderer,scene,camera,mobile)
 const drawView=efficient?visibleCampus(renderer,camera,finalPass):finalPass.render
 const ui=new Interface(index,state)
 const world=new Regions(scene,index,mat,mobile,msg=>ui.notice(msg),env.lodTime)
 world.efficient=efficient
 world.snorm=efficient&&!renderer.backend.isWebGPUBackend
 world.onFatal=invalid
 const player=new Visitor(camera,root,index,world,ui)
 world.regions=regions
 world.quality=quality
 let last=performance.now(),count=0,ema=0,frames=0
 let nextCheck=0,slow=0,elapsed=0,samples=0
 function adaptPixels(now,delta){
   if(now<nextCheck||delta>.55||delta<.002)return
   samples++
   elapsed+=delta
   if(delta>.039)slow++
   if(elapsed<1.65||samples<10)return
   const before=density
   if(slow>samples*.24||elapsed/samples>.038)density=Math.max(.78,density-.16)
   else if(slow<=samples*.025&&elapsed/samples<.020)density=Math.min(high,density+.08)
   if(Math.abs(before-density)>.01){
     resize()
     world.dirty=true
     nextCheck=now+(before<density?4200:1800)
   }
   slow=elapsed=samples=0
 }
 function jump(place,arrival){
   player.teleport(place,arrival)
   world.startup=true;world.ready=false
   state.ready=false
   $('loader').hidden=false
   setProgress('正在前往'+index.landmarks[place].label,.376)
   ui.location(place)
   client?.at(place,state.season,state.time,state.weather)
 }
 function weather(time,season,sky=state.weather){
   state.weather=sky
   state.time=time
   state.season=season
   env.change(time,season,sky)
   client?.at(ui.place??player.id??place,season,time,sky)
   world.seasonTo(season)
   env.sun.shadow.needsUpdate=true
 }
 weather(Math.min(3,Math.max(0,parseInt(params.get('light')??'1',10)||0)),season,Math.min(4,Math.max(0,parseInt(params.get('weather'))||0)))
 ui.setup({player,scene,renderer,camera,world,jump,weather,env})
 const album=__ALBUM__?keepsakes({scene,env,player,camera,ui,state,world,root,records:__ALBUM__}):null
 ui.album=album
 jump(place,entry)
 addEventListener('luminglayout',()=>{
   const portrait=camera.aspect<.85
   player.resetInput()
   resize()
   if(album?.active)album.fit()
   else if(portrait!==(camera.aspect<.85)||!player.customFov)player.adapt()
   world.dirty=true
 })
 // Warm each shader layout on the frame behind the arrival screen. The
 // beauty and water passes have distinct sample counts and render targets.
 const warm=__QA__?params.get('warm')||'once':'once'
 const bench=__QA__&&params.has('bench')
 const marks=[],variants=[]
 if(__QA__ && bench&&renderer.backend.isWebGPUBackend){
   const backend=renderer.backend,base=backend.createRenderPipeline
   backend.createRenderPipeline=function(slot,promises){
     const {material,object,pipeline,context}=slot
     variants.push([count,material.name||material.type,object.name,!!object.isInstancedMesh,context.sampleCount,pipeline.fragmentProgram.code.length])
     return base.call(this,slot,promises)
   }
 }
 function arrive(now){
   const touched=[],seen=new Set()
   if(warm!=='off'){
     for(const item of world.shown)for(const mesh of item.userData.birds||[item]){
       if(!mesh.isMesh||!mesh.frustumCulled||!mesh.material)continue
       const key=mesh.material.id*4+Number(!!mesh.isInstancedMesh)+2*Number(!!mesh.isSkinnedMesh)
       if(warm!=='all'&&seen.has(key))continue
       seen.add(key)
       mesh.frustumCulled=false
       touched.push(mesh)
     }
   }
   try{
     finalPass.render()
     if(!efficient)env.mirror.update(camera,world,true,now,warm!=='off')
   }finally{
     for(const mesh of touched)mesh.frustumCulled=true
   }
 }
 function paint(now){
   if(died)return
   if(document.hidden||client?.open){last=now;requestAnimationFrame(paint);return}
   const delta=Math.max(.00001,(now-last)/1000),dt=Math.min(.065,delta)
   last=now
   if(!state.stopped&&state.ready&&!ui.panelName&&!album?.active){
     player.tick(dt)
     if(mobile)adaptPixels(now,delta)
   }
   if(!state.stopped)env.clock.value+=dt
   const start=bench?performance.now():0
   const transition=world.exchange.tick(state.stopped?0:dt)
   if(transition===2)world.dirty=true
   if(transition>0)env.sun.shadow.needsUpdate=true
   const plan=world.select(camera)
   const interiorsReady=textures.rooms(camera.position.x,camera.position.z)&&(album?.update()??true)
   const selected=bench?performance.now():0
   env.turf.value.set(camera.position.x,camera.position.y,camera.position.z,plan.grassRange)
   env.family.update(state.ready&&!state.stopped?dt:0,camera,world.shown)
   if(!state.ready){
     if(died)return
     setProgress(album?.active?'正在对焦':'正在前往'+index.landmarks[player.id].label,.376+world.progress*.595)
     if(world.ready&&interiorsReady){
       if(!album?.active)player.tick(0)
       state.ready=true
       world.startup=false;world.dirty=true
       env.update(camera,true)
       env.particles.update()
       arrive(now)
       if(died)return
       $('loader').hidden=true
       client?.ready()
       state.first=performance.now()-boot
       nextCheck=performance.now()+900
       slow=elapsed=samples=0
       ui.arrived()
     }
   }
   if(state.ready){
     if(!state.stopped||world.changed||!world.ready){
       env.update(camera,world.changed,state.stopped?0:dt)
       env.particles.update()
       camera.updateMatrixWorld()
       const changed=world.changed||env.sun.shadow.needsUpdate
       const ready=bench?performance.now():0
       if(!efficient)env.pavement.update(camera,world,changed,now)
       const glass=bench?performance.now():0
       env.mirror.update(camera,world,changed,now)
       world.changed=false
       const water=bench?performance.now():0
       drawView()
       if(bench){
         const end=performance.now()
         if(end-start>16||delta>.035){
           if(marks.length>80)marks.shift()
           marks.push([count,now-start,delta*1000,selected-start,ready-selected,glass-ready,water-glass,end-water,world.uploads,renderer.info.render.drawCalls,changed?1:0].map(k=>+k.toFixed(1)))
         }
       }
       ui.tick(dt)
       count++
     }
     if(delta>0&&delta<.5){ema=ema*.94+delta*.06;frames++}
   }
   requestAnimationFrame(paint)
 }
 if(__QA__){
   window.tour={drawView,variants,marks,Raycaster:T.Raycaster,player,state,world,finalPass,camera,scene,env,mat,ui,jump,weather,renderer,info:()=>({
     ...state,sheltered:env.air.sheltered,activeWeather:env.air.mode,particles:env.particles.systems.map(v=>v.mesh.visible?v.count:0),count,frames,fov:camera.fov,mirror:env.mirror.shots,pavement:env.pavement.shots,ms:+(1000*ema).toFixed(2),eye:camera.position.toArray(),yaw:player.yaw,pitch:player.pitch,travelled:player.travelled,
     calls:renderer.info.render.drawCalls,triangles:renderer.info.render.triangles,
     mem:renderer.info.memory,geom:Math.round(world.dataBytes/1e6),loaded:world.loaded.size,
     progress:world.progress,receiving:world.pending.size,downloads:world.transfers,bytes:world.totalBytes,
     missing:world.failures.size,quality:world.quality
   })}
 }
 requestAnimationFrame(paint)
}
tour().catch(invalid)
