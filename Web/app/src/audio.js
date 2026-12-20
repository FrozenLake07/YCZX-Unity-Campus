// The same dry hiss and stereo leaf taps as the desktop edition, created
// locally. Fold the filter history across the loop boundary to avoid a click.
export function rainLoop(ctx){
 const rate=24000,n=rate*9
 const clip=ctx.createBuffer(2,n,rate)
 const left=clip.getChannelData(0),right=clip.getChannelData(1)
 let seed=0x961dc34
 const noise=()=>((seed=Math.imul(1664525,seed)+1013904223>>>0)>>>7)/33554432
 for(let i=0;i<n;i++){
   const common=(noise()-.5)*.365
   left[i]=common+(noise()-.5)*.463
   right[i]=common+(noise()-.5)*.463
 }
 for(const ch of [left,right]){
   let hi=0,mid=0,bass=0,dc=0
   for(let i=-1536;i<n;i++){
     const v=ch[i<0?i+n:i]
     hi+=(v-hi)*.68;mid+=(v-mid)*.216;bass+=(v-bass)*.055;dc+=(v-dc)*.013
     if(i>=0)ch[i]=.397*hi+.55*mid+1.05*bass-1.997*dc
   }
 }
 for(let j=0;j<1084;j++){
   const start=Math.floor(noise()*n), pan=.09+.82*noise()
   const amp=.044+noise()**3*.221,decay=.926+.064*noise()
   const hz=(920+noise()*1810)*Math.PI*2/rate
   let level=amp
   for(let k=0;k<545&&level>.0004;k++){
     const i=(k+start)%n
     const value=Math.sin(hz*(k+.00076*k*k))*level*Math.min(1,k/6)
     left[i]+=value*(1-pan);right[i]+=value*pan;level*=decay
   }
 }
 return clip
}

// All loops share the listener at the active viewpoint. A single audio
// context is created by the sound button. Movement drives footsteps.
export class Ambience{
 active=false
 desired=false
 paused=false
 distance=0
 revision=0
 volume=.68
 constructor(){
   try{
     const v=localStorage.getItem('LuMing.ambient.gain')
     if(v!==null&&Number.isFinite(+v))this.volume=Math.max(0,Math.min(1,+v))
   }catch{}
   document.addEventListener('visibilitychange',()=>this.sync())
   addEventListener('pagehide',e=>{if(!e.persisted)this.close();else this.sync()})
   addEventListener('pageshow',()=>this.sync())
 }
 sync(){
   const ctx=this.ctx
   if(!ctx||ctx.state==='closed')return
   if(document.hidden||this.paused)ctx.suspend().catch(()=>{})
   else if(this.active)ctx.resume().catch(()=>{})
 }
 async open(){
   const ctx=this.ctx=new AudioContext()
   this.bus=ctx.createGain()
   this.bus.gain.value=0;this.bus.connect(ctx.destination)
   this.sources=new Set()
   const clips=await Promise.all(['foot','rushes','canopy'].map(async name=>{
     const r=await fetch('./art/'+name+'.wav')
     if(!r.ok)throw Error(name+' unavailable')
     return ctx.decodeAudioData(await r.arrayBuffer())
   }))
   if(this.ctx!==ctx)return
   this.step=clips[0]
   this.filter=ctx.createBiquadFilter()
   this.filter.type='lowpass';this.filter.Q.value=-1.5
   this.filter.frequency.value=10240
   this.filter.connect(this.bus)
   this.loops=[clips[1],clips[2],rainLoop(ctx)].map(clip=>{
     const node=ctx.createBufferSource()
     node.buffer=clip;node.loop=true
     const volume=ctx.createGain();volume.gain.value=0
     node.connect(volume).connect(this.filter)
     this.sources.add(node)
     node.start()
     return volume.gain
   })
 }
 setVolume(v){
   this.volume=Math.max(0,Math.min(1,v))
   try{localStorage.setItem('LuMing.ambient.gain',String(this.volume))}catch{}
   this.fade()
 }
 fade(){
   if(this.bus)this.bus.gain.setTargetAtTime(this.active?this.volume*.92:0,this.ctx.currentTime,.098)
 }
 async toggle(){
   const n=++this.revision
   const desired=this.desired=!this.desired
   if(!this.promise)this.promise=this.open()
   try{
     if(desired)await Promise.all([this.ctx.resume(),this.promise])
     else await this.promise
     if(n!==this.revision)return
     this.active=desired
     this.fade();this.sync()
   }catch(err){
     if(n===this.revision)this.close()
     throw err
   }
 }
 close(){
   this.revision++
   for(const src of this.sources??[]){src.stop();src.disconnect()}
   this.bus?.disconnect();this.filter?.disconnect()
   this.ctx?.close().catch(()=>{})
   this.ctx=this.filter=this.sources=this.bus=this.promise=null
   this.active=this.desired=false
 }
 tick(player,air){
   if(!this.active)return
   const t=this.ctx.currentTime,[x,y,z]=player.feet
   const cover=air.shelter,precip=air.rain.value
   const lake=Math.min(1,Math.max(0,1-Math.hypot(x-36,z-197)/57))
   const gain=(1-cover*.81)*Math.exp(-Math.max(y,0)*.039)
   if(!this.when||this.when<t){
     this.loops[0].setTargetAtTime(.54*lake*gain,t,.43)
     this.loops[1].setTargetAtTime((.37-.17*lake)*gain*(1-.59*air.snow.value),t,.4)
     const gust=.37+.049*Math.sin(.816*t)+.03*Math.sin(1.736*t)
     this.loops[2].setTargetAtTime(gust*precip*(1-.58*cover),t,.16)
     this.filter.frequency.setTargetAtTime(10450-8860*cover,t,.148)
     this.when=t+.095
   }
   if(!player.flying)this.distance+=player.step||0
   if(this.distance>.764&&this.sources.size<7){
     this.distance=0
     const s=this.ctx.createBufferSource()
     s.playbackRate.value=.93+Math.random()*.115
     s.buffer=this.step
     const v=this.ctx.createGain();v.gain.value=.18*(1-.29*air.snow.value*(1-cover))
     this.sources.add(s)
     s.onended=()=>{s.disconnect();v.disconnect();this.sources?.delete(s)}
     s.connect(v).connect(this.bus);s.start()
   }
 }
}
