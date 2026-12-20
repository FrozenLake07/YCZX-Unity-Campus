import { decode, studyUV } from '../../webdata/decode.mjs'
import { prepare } from './surface.js'

// Bound the fetch and decode work to a small pool. No large geometry is
// structured-cloned. The graphics thread only creates buffers for visible tiles.
self.onmessage = async ({data:{url,season,id,payload}}) => {
 try {
   if(!payload){
     const r=await fetch('data/'+url,{signal:AbortSignal.timeout(45000)})
     if(!r.ok) throw Error(url+' HTTP '+r.status)
     payload=await r.arrayBuffer()
   }
   const draws=await decode(payload,{season})
   const transfer=new Set()
   for(const d of draws){
     if(d.layer!==7) prepare(d,studyUV)
     for(const value of Object.values(d)) if(ArrayBuffer.isView(value)) transfer.add(value.buffer)
   }
   postMessage({id,url,season,draws},[...transfer])
 }catch(error){postMessage({id,url,error:error.message})}
}
