import { readGeometry } from './geometry.js'

// This bundle has no runtime imports, so a classic worker can run it even
// when the WebView cannot create a module worker or fetch relative URLs.
self.onmessage=async ({data})=>{
  const {id,url}=data
  try{
    // A previously cached v17.6.1 page may still request an unpacked tile.
    if(!data.payload&&/^tiles\/[a-f0-9]{20}\.dat$/.test(url)){
      const response=await fetch('data/'+url)
      if(!response.ok)throw Error('校园资源加载失败')
      data.payload=await response.arrayBuffer()
    }
    const draws=await readGeometry(data)
    const transfer=new Set()
    for(const d of draws)for(const value of Object.values(d)){
      if(ArrayBuffer.isView(value))transfer.add(value.buffer)
    }
    self.postMessage({id,url,draws},[...transfer])
  }catch(error){self.postMessage({id,url,error:error.message||'场景解码失败'})}
}
