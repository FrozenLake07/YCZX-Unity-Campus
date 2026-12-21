// Keep a small, revisioned set of public, immutable files for repeat visits.
// The file build and an ordinary localhost preview never open this store.
const entry=globalThis.lmEntry
const allowed=entry?.assets||{}
let store
async function localCache(){
  if(!store){
    store=(async()=>{
      const prefix='luming:'+new URL('.',location.href).pathname+':arrival:'
      const name=prefix+entry.version
      const bucket=await caches.open(name)
      // Remove only prior entry caches for this exact deployment directory.
      caches.keys().then(names=>Promise.all(names.filter(k=>k!==name&&k.startsWith(prefix)&&
        /^[a-f0-9]{16}$/.test(k.slice(prefix.length))).map(k=>caches.delete(k)))).catch(()=>{})
      return bucket
    })().catch(()=>null)
  }
  return store
}
const pause=ms=>new Promise(yes=>setTimeout(yes,ms))
const recent=new Map()

async function read(url,expected,attempts){
  const key=url.replace(/^\.\//,'')
  const fingerprint=Object.prototype.hasOwnProperty.call(allowed,key)?allowed[key]:null
  const cache=fingerprint&&globalThis.isSecureContext&&globalThis.crypto?.subtle&&'caches' in globalThis?
    await Promise.race([localCache(),pause(320)]):null
  const verify=async data=>{
    if(!data.byteLength||(expected&&data.byteLength!==expected))throw Error('校园资源不完整')
    if(fingerprint&&globalThis.crypto?.subtle){
      const bytes=new Uint8Array(await crypto.subtle.digest('SHA-256',data))
      const sign=Array.from(bytes,v=>v.toString(16).padStart(2,'0')).join('')
      if(fingerprint!==sign)throw Error('校园资源校验失败')
    }
    return data
  }
  if(cache){
    try{
      const hit=await Promise.race([cache.match(url),pause(500)])
      if(hit)return await verify(await hit.arrayBuffer())
    }catch{cache.delete(url).catch(()=>{})}
  }
  let failure
  for(let i=0;i<attempts;i++){
    const control=typeof AbortController==='function'?new AbortController():null
    let timer
    try{
      const block=async()=>{
        const response=await fetch(url,{cache:i?'reload':'default',signal:control?.signal})
        if(!response.ok||/text\/html/i.test(response.headers.get('content-type')||'')){
          throw Error('校园资源加载失败（HTTP '+response.status+'）')
        }
        return verify(await response.arrayBuffer())
      }
      const deadline=new Promise((_,fail)=>{timer=setTimeout(()=>{
        control?.abort()
        fail(Error('校园资源下载超时'))
      },i?45000:28000)})
      const data=await Promise.race([block(),deadline])
      if(cache)cache.put(url,new Response(data)).catch(()=>{})
      return data
    }catch(e){failure=e}
    finally{clearTimeout(timer)}
    if(i+1<attempts)await pause(380*(i+1))
  }
  throw failure
}

export function requestBytes(url,expected=0,attempts=2){
  if(!recent.has(url))recent.set(url,read(url,expected,attempts).finally(()=>recent.delete(url)))
  return recent.get(url)
}
