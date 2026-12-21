import { expandContacts } from './contact.mjs'
import * as T from 'three/webgpu'
import { texture } from 'three/tsl'
import { HDRLoader } from 'three/addons/loaders/HDRLoader.js'
import { shelterAtlas } from './climate.js'
import { lakeMaps } from './lake.js'
import { layers } from './surface.js'
import { unpack } from '../../webdata/decode.mjs'

import { requestBytes } from './network.js'

async function decodeWebp(blob){
 const url=URL.createObjectURL(blob)
 try{
   return await new Promise((resolve,reject)=>{
     const el=new Image()
     el.onload=()=>resolve(el)
     el.onerror=()=>reject(Error('此浏览器未能读取 WebP 材质'))
     el.src=url
   })
 }finally{URL.revokeObjectURL(url)}
}
async function image(url,repeat=false){
 const data=await requestBytes(url)
 const img=new T.Texture(await decodeWebp(new Blob([data],{type:'image/webp'})))
 img.needsUpdate=true
 img.colorSpace=T.SRGBColorSpace
 if(repeat)img.wrapS=img.wrapT=T.RepeatWrapping
 img.anisotropy=4
 img.name=url
 return img
}
async function groundMap(mobile){
 const t=await image('art/ground'+(mobile?'-mobile':'')+'.webp')
 t.colorSpace=T.NoColorSpace
 t.flipY=false
 t.premultiplyAlpha=false
 t.minFilter=t.magFilter=T.LinearFilter
 t.anisotropy=1
 t.generateMipmaps=false
 return t
}
async function chart(name,w,h,efficient=false){
 const small=efficient&&name==='School'&&globalThis.lmEntry?.desks
 const response=await requestBytes(small||'art/'+name+'.bin')
 const raw=await unpack(response)
 if(small){w/=2;h/=2}
 const v=small?raw:expandContacts(raw,w,h,name==='School')
 if(v.length!==w*h*4)throw Error('室内光照尺寸不符')
 const t=new T.DataTexture(v,w,h,T.RGBAFormat)
 t.minFilter=t.magFilter=T.LinearFilter
 t.generateMipmaps=false;t.needsUpdate=true;t.name=name
 return t
}
async function lightField(name,mobile){
 const stride=mobile?2:1
 const pixels=await unpack(await requestBytes('art/'+name+stride+'.bin'))
 const [w,d,h]=name==='Campus'?[464,464,34]:[408,360,78]
 if(pixels.length!==w*d*h*2/stride**2)throw Error('光照网格大小不符')
 const volume=new T.Data3DTexture(pixels,w/stride,d/stride,h)
 volume.format=T.RGFormat
 volume.minFilter=volume.magFilter=T.LinearFilter
 volume.needsUpdate=true
 volume.name=name
 return volume
}
async function facadeMap(mobile){
 const w=mobile?256:512
 const pixels=await unpack(await requestBytes('art/glass'+w+'.bin'))
 if(pixels.length!==w*w*28)throw Error('全景数据尺寸不符')
 const t=new T.DataArrayTexture(pixels,w,w/2,14)
 t.wrapS=T.RepeatWrapping
 t.magFilter=T.LinearFilter
 t.minFilter=T.LinearMipmapLinearFilter
 t.generateMipmaps=true
 t.name='校园反射全景'
 t.needsUpdate=true
 return t
}
async function terrain(mobile){
 const size=mobile?512:1024
 const payload=await requestBytes('art/surface'+size+'.bin'),view=new DataView(payload)
 let offset=4*layers.length
 const chunks=layers.map((name,id)=>{
   const length=view.getUint32(id*4,true),start=offset
   offset+=length
   if(length<12||offset>payload.byteLength)throw Error('材质数据不完整')
   return new Blob([new Uint8Array(payload,start,length)],{type:'image/webp'})
 })
 if(offset!==payload.byteLength)throw Error('校园材质版本不符')
 const plane=size*size*4,data=new Uint8Array(plane*layers.length)
 // Apply the flip explicitly, even in WebViews without OffscreenCanvas.
 const canvas=document.createElement('canvas')
 canvas.width=canvas.height=size
 const ctx=canvas.getContext('2d',{willReadFrequently:true})
 if(!ctx)throw Error('无法分配校园材质画布')
 ctx.setTransform(1,0,0,-1,0,size)
 ctx.imageSmoothingQuality='high'
 let cursor=0
 async function fill(){
  while(cursor<layers.length){
   const id=cursor++
   const bitmap=await decodeWebp(chunks[id])
   ctx.clearRect(0,0,size,size)
   ctx.drawImage(bitmap,0,0,size,size)
   data.set(ctx.getImageData(0,0,size,size).data,id*plane)
  }
 }
 await Promise.all([fill(),fill(),fill()])
 canvas.width=canvas.height=1
 const bank=new T.DataArrayTexture(data,size,size,layers.length)
 bank.name='校园表面'
 bank.wrapS=bank.wrapT=T.RepeatWrapping
 bank.colorSpace=T.SRGBColorSpace
 bank.magFilter=T.LinearFilter
 bank.minFilter=T.LinearMipmapLinearFilter
 bank.generateMipmaps=true
 bank.anisotropy=mobile?4:8
 bank.needsUpdate=true
 return bank
}
async function sky(mobile){
 const file=mobile&&globalThis.lmEntry?.sky||'art/hemisphere.bin'
 const bytes=await unpack(await requestBytes(file))
 const image=new HDRLoader().parse(bytes.buffer)
 const t=new T.DataTexture(image.data,image.width,image.height,T.RGBAFormat,image.type)
 t.colorSpace=image.colorSpace
 t.flipY=image.flipY
 t.magFilter=image.magFilter
 t.needsUpdate=true
 t.wrapS=T.RepeatWrapping
 t.minFilter=T.LinearFilter
 return t
}
export async function assets(index,mobile,progress,efficient=false){
 const src=index.textures
 const request={
   atlas:()=>image('data/'+src.atlas[mobile?'treesSmall':'trees'].url),
   top:()=>image('data/'+src.atlas[mobile?'crownsSmall':'crowns'].url),
   bank:()=>terrain(mobile),glass:()=>facadeMap(mobile),ground:()=>groundMap(mobile),
   broad:()=>lightField('Campus',mobile),inner:()=>lightField('Atrium',mobile),
   sky:()=>sky(mobile), lake:lakeMaps,shelter:shelterAtlas,badge:()=>image('art/badge.webp'),
   bark:()=>image('data/'+src.garden.bark.url,true)
 }
 for(const [i,group] of ['garden','pine','shrub0','shrub1','shrub2'].entries()){
   request['leaf'+i]=()=>image('data/'+src[group][mobile?'leafSmall':'leaf'].url,true)
 }
 const entries=Object.entries(request)
 let count=0
 const all=await Promise.all(entries.map(async ([k,start])=>{
   const resource=await start()
   progress(++count/entries.length)
   return [k,resource]
 }))
 const maps=Object.fromEntries(all)
 prepareRooms(maps,mobile,efficient)
 return maps
}

// Three 4-channel contact fields occupy 50 MiB when expanded. Initiate each
// once on approach, long before desks are visible. A direct indoor link
// waits for its own bake behind the same loader as the geometry.
function prepareRooms(maps,mobile,efficient){
 const list=[
   // Keep timetables readable at 4096 without uploading an unused atlas at the gates.
   ['print','Print',0,0,-51,-48,53,54],
   ['desks','School',3072,2496,-55,-49,55,7],
   ['reading','LMReading',1024,2048,29,36,53,63],
   ['stacks','Library',1728,1944,-22,39,71,84],
   ['gallery','Gallery',0,0,14.63,42.83,36.02,59.41]
 ].map(([key,name,w,h,x0,z0,x1,z1])=>{
   const idle=new T.DataTexture(new Uint8Array(4),1,1,T.RGBAFormat)
   if(name==='Gallery'||name==='Print'){
     idle.colorSpace=T.SRGBColorSpace
     idle.image.data.set([213,200,175,255])
   }
   idle.minFilter=idle.magFilter=T.LinearFilter
   idle.needsUpdate=true
   const node=maps[key]=texture(idle)
   return {x0,z0,x1,z1,node,idle,name,w,h,retry:0,errors:0,loaded:false}
 })
 function request(f){
   const download=f.name==='Print'?image('art/print.webp'):
     f.name==='Gallery'?image('art/gallery'+(mobile?'-mobile':'')+'.webp'):chart(f.name,f.w,f.h,efficient)
   f.pending=download.then(t=>{
     if(f.name==='Print'&&efficient&&
        (new URLSearchParams(location.search).get('compat')==='1'||navigator.deviceMemory<=4)){
       // Keep 4K text on normal devices. Reduce the atlas in low memory mode.
       const board=document.createElement('canvas')
       board.width=board.height=2048
       const ctx=board.getContext('2d')
       if(ctx){
         ctx.imageSmoothingQuality='high'
         ctx.drawImage(t.image,0,0,board.width,board.height)
         t.image=board
         t.needsUpdate=true
       }
     }
     f.node.value=t
     f.loaded=true
     if(!mobile)f.idle.dispose()
   }).catch(e=>{
     f.retry=performance.now()+Math.min(8000,300*2**f.errors++)
     f.message=e.message
   }).finally(()=>{f.pending=null})
 }
 maps.rooms=(x,z)=>{
   let ready=true
   for(const f of list){
     if(efficient&&(f.name==='Library'||f.name==='LMReading'))continue
     const d=Math.hypot(Math.max(f.x0-x,0,x-f.x1),Math.max(f.z0-z,0,z-f.z1))
     if(f.loaded){
       if(mobile&&d>112){
         const old=f.node.value
         f.node.value=f.idle
         f.idle.needsUpdate=true
         f.loaded=false
         f.errors=f.retry=0
         old.dispose()
       }
       continue
     }
     if(d>(efficient?50:76))continue
     if(!f.pending&&performance.now()>=f.retry)request(f)
     if(d<=(f.name==='Print'?38:25)){
       if(f.errors>=5)throw Error('室内光照加载失败，请重新进入。'+f.message)
       ready=false
     }
   }
   return ready
 }
}
