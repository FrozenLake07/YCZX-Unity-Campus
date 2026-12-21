// Read each inert base64 fragment independently. Do not parse the campus as one JS string.
window.LuMingFiles=(()=>{
 const files=new Map(),images=new Map(),meter=document.querySelector('#meter'),status=document.querySelector('#stage')
 const key=k=>String(k).replace(/^\.\//,'')
 let count=0,parts=[],failure=null
 const lookup=k=>{
   const b=files.get(key(k))
   if(!b)throw Error('校园包缺少资源 '+k)
   return b
 }
 function take(k,mime,progress){
   const reader=document.currentScript,el=reader.previousElementSibling
   try{
     if(failure)return
     const v=el.textContent
     let data
     if(typeof Uint8Array.fromBase64==='function')data=Uint8Array.fromBase64(v)
     else{
       const raw=atob(v);data=new Uint8Array(raw.length)
       for(let i=0;i<raw.length;i++)data[i]=raw.charCodeAt(i)
     }
     parts.push(data)
     if(k){
       files.set(k,new Blob(parts,{type:mime}))
       count+=parts.reduce((n,a)=>n+a.byteLength,0);parts=[]
       const p=Math.round(progress)
       meter.style.width=p+'%'
       status.textContent='正在读取离线校园 · '+p+'%'
     }
   }catch(e){failure=e;status.textContent='请使用最新版浏览器打开完整的 HTML 文件'}
   finally{el.remove();reader.remove()}
 }
 function check(n,bytes){
   if(failure)throw failure
   if(files.size!==n||count!==bytes||parts.length)throw Error('校园文件不完整，请重新下载')
 }
 function url(k){
   if(!images.has(k))images.set(k,URL.createObjectURL(lookup(k)))
   return images.get(k)
 }
 async function response(k,options){
   if(options?.signal?.aborted)throw options.signal.reason
   return new Response(lookup(k))
 }
 return {take,check,url,response,bytes:async k=>lookup(k).arrayBuffer()}
})()
