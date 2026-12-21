// A group contains an exact concatenation of gzip members. The byte map
// lives in the same index as the LOD schedule. Decode workers still receive
// individual small blocks, even for the layers common to the whole campus.
import {schedule} from '../../webdata/schedule.mjs'

export class Sections{
  directory=new Map()
  cache=new Map()
  pending=new Map()
  bytes=0
  constructor(index,mobile){
    this.limit=(mobile?9:18)*1048576
    this.index=index
    if(!index.packs)return
    for(const [path,ids] of index.packs){
      const section={path,size:0}
      if(!/^art\/area-[a-f0-9]{24}\.bin$/.test(path))throw Error('未知的区域资源')
      for(const i of ids){
        const row=index.files[i]
        if(!row||this.directory.has(row.url))throw Error('区域索引重复')
        this.directory.set(row.url,{section,start:section.size,end:section.size+row.bytes})
        section.size+=row.bytes
      }
    }
  }
  async download(section){
    const response=await fetch(section.path,{cache:'default',signal:AbortSignal.timeout(24000)})
    if(!response.ok)throw Error('区域资源 HTTP '+response.status)
    const data=await response.arrayBuffer()
    if(data.byteLength!==section.size)throw Error('收到的区域数据不完整')
    while(this.cache.size&&this.bytes+data.byteLength>this.limit){
      const oldest=this.cache.keys().next().value
      this.bytes-=oldest.size
      this.cache.delete(oldest)
    }
    this.cache.set(section,data)
    this.bytes+=data.byteLength
    return data
  }
  read(section){
    if(this.cache.has(section)){
      const data=this.cache.get(section)
      this.cache.delete(section)
      this.cache.set(section,data)
      return Promise.resolve(data)
    }
    if(!this.pending.has(section)){
      const task=this.download(section).finally(()=>this.pending.delete(section))
      this.pending.set(section,task)
    }
    return this.pending.get(section)
  }
  async prepare(place,quality,season,position){
    if(!this.directory.size)return
    const [x,y,z]=position??this.index.landmarks[place].position
    const {wanted}=schedule(this.index,[x,y+1.613,z],{mobile:quality==='small',continuous:true,foundation:true,quality,season})
    const order=new Set()
    let size=0
    for(const {url} of wanted){
      const entry=this.directory.get(url)
      if(!entry||order.has(entry.section))continue
      if(size+entry.section.size>this.limit*.85)break
      size+=entry.section.size
      order.add(entry.section)
    }
    // Overlap I/O with texture work, respecting the actual region priority.
    // An interrupted speculative fetch will be retried by the visible queue.
    const jobs=order.values()
    const run=async()=>{
      for(const section of jobs)try{await this.read(section)}catch{}
    }
    await Promise.all(Array.from({length:quality==='small'?3:6},run))
  }
  async transfer(worker,request){
    const entry=this.directory.get(request.url)
    if(!entry){worker.postMessage(request);return}
    const all=await this.read(entry.section)
    const payload=all.slice(entry.start,entry.end)
    worker.postMessage({...request,payload},[payload])
  }
  discard(url){
    const key=this.directory.get(url)?.section
    if(key&&this.cache.delete(key))this.bytes-=key.size
  }
}
