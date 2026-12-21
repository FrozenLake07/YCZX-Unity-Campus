import { readGeometry } from './geometry.js'

// A blocked worker must not leave a hole in the arrival queue. Keep a view
// of the input until an answer arrives. Only the copy crosses the boundary.
export class Decoders{
  workers=[]
  tasks=new Map()
  local=Promise.resolve()
  turn=0
  constructor(count,finish){
    this.finish=finish
    try{
      for(let i=0;i<count;i++){
        const worker=new Worker(new URL(globalThis.lmEntry?.worker||'./decode.js',import.meta.url))
        this.workers.push(worker)
        worker.onmessage=({data})=>{
          const task=this.tasks.get(data?.id)
          if(!task||task.worker!==worker||task.job.url!==data.url)return
          clearTimeout(task.timer)
          this.tasks.delete(data.id)
          finish(data)
        }
        worker.onerror=e=>{e.preventDefault?.();this.recover()}
        worker.onmessageerror=()=>this.recover()
      }
    }catch{this.recover()}
  }
  recover(){
    for(const worker of this.workers)worker.terminate()
    this.workers.length=0
    for(const task of this.tasks.values()){
      clearTimeout(task.timer)
      this.queueLocal(task.job)
    }
    this.tasks.clear()
  }
  queueLocal(job){
    // Yield between blocks so touch, progress and paints keep running.
    this.local=this.local.then(()=>new Promise(go=>setTimeout(go,0))).then(async()=>{
      const {url,id}=job
      try{
        const draws=await readGeometry(job)
        this.finish({url,id,draws})
      }catch(e){this.finish({url,id,error:e.message||'场景解码失败'})}
    })
  }
  send(job){
    if(!this.workers.length){this.queueLocal(job);return}
    const worker=this.workers[this.turn++%this.workers.length]
    const timer=setTimeout(()=>this.recover(),12000)
    this.tasks.set(job.id,{worker,job,timer})
    try{
      const payload=job.payload.slice().buffer
      worker.postMessage({...job,payload},[payload])
    }catch{this.recover()}
  }
}
