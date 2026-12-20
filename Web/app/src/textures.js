import { expandContacts } from './contact.mjs'
import * as T from 'three/webgpu'
import { texture } from 'three/tsl'
import { HDRLoader } from 'three/addons/loaders/HDRLoader.js'
import { shelterAtlas } from './climate.js'
import { lakeMaps } from './lake.js'
import { layers } from './surface.js'
import { unpack } from '../../webdata/decode.mjs'

async function image(url,repeat=false){
 const img=await new T.TextureLoader().loadAsync(url)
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
async function chart(name,w,h){
 const response=await fetch('art/'+name+'.bin')
 if(!response.ok)throw Error('接触光照 '+response.status)
 const v=expandContacts(await unpack(await response.arrayBuffer()),w,h,name==='School')
 const t=new T.DataTexture(v,w,h,T.RGBAFormat)
 t.minFilter=t.magFilter=T.LinearFilter
 t.generateMipmaps=false;t.needsUpdate=true;t.name=name
 return t
}
async function lightField(name,mobile){
 const stride=mobile?2:1
 const result=await fetch('./art/'+name+stride+'.bin')
 if(!result.ok)throw Error('光照网格 '+result.status)
 const pixels=await unpack(await result.arrayBuffer())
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
 const res=await fetch('art/glass'+w+'.bin')
 if(!res.ok)throw Error('取景点反射数据 '+res.status)
 const pixels=await unpack(await res.arrayBuffer())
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
 const request=await fetch('art/surface'+size+'.bin')
 if(!request.ok)throw Error('校园地面与材质 '+request.status)
 const payload=await request.arrayBuffer(),view=new DataView(payload)
 let offset=4*layers.length
 const chunks=layers.map((name,id)=>{
   const length=view.getUint32(id*4,true),start=offset
   offset+=length
   if(length<12||offset>payload.byteLength)throw Error('材质数据不完整')
   return new Blob([new Uint8Array(payload,start,length)],{type:'image/webp'})
 })
 if(offset!==payload.byteLength)throw Error('校园材质版本不符')
 const plane=size*size*4,data=new Uint8Array(plane*layers.length)
 const canvas=new OffscreenCanvas(size,size)
 const ctx=canvas.getContext('2d',{willReadFrequently:true})
 ctx.imageSmoothingQuality='high'
 let cursor=0
 async function fill(){
  while(cursor<layers.length){
   const id=cursor++
   const bitmap=await createImageBitmap(chunks[id],{imageOrientation:'flipY'})
   ctx.drawImage(bitmap,0,0,size,size)
   bitmap.close()
   data.set(ctx.getImageData(0,0,size,size).data,id*plane)
  }
 }
 await Promise.all([fill(),fill(),fill()])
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
async function sky(){
 const request=await fetch('art/hemisphere.bin')
 if(!request.ok)throw Error('天空光照 '+request.status)
 const bytes=await unpack(await request.arrayBuffer())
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
export async function assets(index,mobile,progress){
 const src=index.textures
 const request={
   atlas:()=>image('data/'+src.atlas[mobile?'treesSmall':'trees'].url),
   top:()=>image('data/'+src.atlas[mobile?'crownsSmall':'crowns'].url),
   bank:()=>terrain(mobile),glass:()=>facadeMap(mobile),ground:()=>groundMap(mobile),
   broad:()=>lightField('Campus',mobile),inner:()=>lightField('Atrium',mobile),
   sky, lake:lakeMaps,shelter:shelterAtlas, print:()=>image('art/print.webp'),badge:()=>image('art/badge.webp'),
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
 prepareRooms(maps,mobile)
 return maps
}

// Three 4-channel contact fields occupy 50 MiB when expanded. Initiate each
// once on approach, long before desks are visible. A direct indoor link
// waits for its own bake behind the same loader as the geometry.
function prepareRooms(maps,mobile){
 const list=[
   ['desks','School',3072,2496,-55,-49,55,7],
   ['reading','LMReading',1024,2048,29,36,53,63],
   ['stacks','Library',1728,1944,-22,39,71,84],
   ['gallery','Gallery',0,0,14.63,42.83,36.02,59.41]
 ].map(([key,name,w,h,x0,z0,x1,z1])=>{
   const idle=new T.DataTexture(new Uint8Array(4),1,1,T.RGBAFormat)
   if(name==='Gallery'){
     idle.colorSpace=T.SRGBColorSpace
     idle.image.data.set([213,200,175,255])
   }
   idle.minFilter=idle.magFilter=T.LinearFilter
   idle.needsUpdate=true
   const node=maps[key]=texture(idle)
   return {x0,z0,x1,z1,node,idle,name,w,h,retry:0,errors:0,loaded:false}
 })
 function request(f){
   const download=f.name==='Gallery'?image('art/gallery'+(mobile?'-mobile':'')+'.webp'):chart(f.name,f.w,f.h)
   f.pending=download.then(t=>{
     f.node.value=t
     f.loaded=true
     f.idle.dispose()
   }).catch(e=>{
     f.retry=performance.now()+Math.min(8000,300*2**f.errors++)
     f.message=e.message
   }).finally(()=>{f.pending=null})
 }
 maps.rooms=(x,z)=>{
   let ready=true
   for(const f of list){
     if(f.loaded)continue
     const d=Math.hypot(Math.max(f.x0-x,0,x-f.x1),Math.max(f.z0-z,0,z-f.z1))
     if(d>76)continue
     if(!f.pending&&performance.now()>=f.retry)request(f)
     if(d<=25){
       if(f.errors>=5)throw Error('室内光照加载失败，请重新进入。'+f.message)
       ready=false
     }
   }
   return ready
 }
}
