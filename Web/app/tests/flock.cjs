// Standalone physics regression. Node 24+, no renderer or source asset required.
const assert=require('node:assert/strict')
const { ReedFamily, STEP, gapFor, clearLake }=require('../src/flock.mjs')
const {hypot,min,max,abs}=Math
const rounded=x=>+x.toFixed(5)
const flockState=r=>r.all.map(q=>[q.x,q.z,q.a,q.phase,q.dip,q.strokes,q.mode,q.flees,q.feeds,q.travel])

function checkEdges(){
 for(const [x,z] of [[30.76,191],[33.68,178.52],[59.3,209.2],[37.44,193],[42.22,193],[40,190.21],[40,196.54]])
   assert(clearLake(x,z))
 for(const [x,z] of [[30.759,192],[33.67,189.30],[33.67,195.01],[59.30001,192],[40,178.519],[53,209.21],[39.8,193.39],[42.21,196.53]])
   assert(!clearLake(x,z))
 const r=new ReedFamily(),camera={x:30,z:191}
 for(const d of [0,-1,NaN,Infinity])r.frame(d,camera)
 assert.equal(r.clock,0)
 r.frame(30,camera)
 assert(r.clock>0&&r.clock<=.125)
 assert(r.acc>=0&&r.acc<STEP)
 const far=new ReedFamily(),high=new ReedFamily(),near=new ReedFamily()
 for(let i=0;i<15*60;i++){
   high.frame(STEP,{x:31.4,z:191.1,y:8})
   far.frame(STEP,{x:1e5,z:1e5,y:1.54})
   near.frame(STEP,{x:29.51,z:191.21,y:1.54})
   if(i===60)assert.equal(near.all[0].mode,'avoid')
   if(i===156)assert(near.all[0].x>32)
 }
 assert.deepEqual(flockState(high),flockState(far))
 assert(near.all[0].flees>0&&near.all[0].travel>3)
}
function simulate(hz,mode){
 const r=new ReedFamily(),a=r.all,eye={x:24.062,z:191.21,y:1.74}
 let minGap=1e3,maxCatchup=0,follow=0,close=0,shore=0,nearHull=0
 let glide=0,peak=0,maxTurn=0,emergency=0,closest=1e3,dipWatch=0
 const active=new Set(),dipped=Array(6).fill(0)
 for(let j=0;j<hz*600;j++){
   const t=j/hz
   if(mode==='bank'){eye.x=29.51;eye.z=191.5}
   if(mode==='jog'){eye.x=29.42;eye.z=191.5+Math.sin(t*.82)*2.61}
   r.frame(1/hz,eye)
   assert(r.acc>=0&&r.acc<STEP)
   if(hz>60&&j%2===0)continue
   for(const q of a){
     assert(clearLake(q.x,q.z),'outside lake or inside the mooring')
     assert(Number.isFinite(q.a+q.glance+q.dip+q.turn+q.phase+q.effort))
     assert(q.dip>=0&&q.dip<=1&&abs(q.turn)<=1.00001)
     const v=hypot(q.x-q.ox,q.z-q.oz)/STEP
     const da=q.a-q.oa
     peak=max(peak,v)
     maxTurn=max(maxTurn,abs(Math.atan2(Math.sin(da),Math.cos(da)))/STEP)
     if(t>4)closest=min(closest,hypot(q.x-eye.x,q.z-eye.z))
     if(q.x<32)shore++
     if(q.x>42.22)nearHull++
     if(q.mode==='avoid'){emergency++;if(q.dip>q.odip)dipWatch++}
     if(q.mode==='float'&&v<.15)glide++
     if(q.dip>.937)dipped[q.i]++
     active.add(q.mode)
     for(let k=0;k<q.i;k++){
       const p=a[k]
       const d=hypot(q.x-p.x,q.z-p.z)
       minGap=min(minGap,d-gapFor(q,p))
     }
     if(q.young){
       const lead=a[q.parent],d=hypot(q.x-lead.x,q.z-lead.z)
       maxCatchup=max(maxCatchup,d)
       follow++;if(d<3)close++
     }
   }
 }
 assert(abs(r.clock-600)<1e-6)
 assert(shore>0&&nearHull>0,'visits both the near bank and open water')
 assert(minGap>-.0005,'body clearance within half a millimetre')
 assert(peak<2.18&&maxTurn<=3.48001,'speed and turn limits')
 assert(glide>0&&active.has('float')&&active.has('feed')&&active.has('swim')&&active.has('follow'))
 assert(dipped.every(n=>n>0)&&dipWatch===0)
 assert(a.every(q=>q.travel>55&&q.rests>0&&q.feeds>0))
 assert(close/follow>.96,'cygnets return to a parent')
 if(mode==='far')assert.equal(emergency,0)
 else assert(emergency>0&&closest>1.4,'a visitor causes a turn before the shoreline')
 console.log(JSON.stringify({hz,mode,seconds:rounded(r.clock),nearest:rounded(closest),gap:rounded(minGap),
    speed:rounded(peak),turn:rounded(maxTurn),maxCatchup:rounded(maxCatchup),within3m:rounded(close/follow),
    travel:a.map(q=>rounded(q.travel)),dips:a.map(q=>q.feeds),alerts:a.map(q=>q.flees)}))
 return flockState(r)
}
function routeTest(){
 const r=new ReedFamily(),a=r.all
 let clear=0
 // Place both parents on opposite sides of the berth with water between.
 // A direct segment is illegal. Their young use the same safe channels.
 for(const q of a){
   const parent=q.parent===0
   q.x=(parent?35.33:44.24)+(q.young?parent?-.92:.92:0)
   q.z=193.39+(q.young?q.i%2?.45:-.45:0)
   if(!q.young)r.destination(q,parent?44.21:35.56,193.39)
 }
 for(let i=0;i<60*60;i++){
   r.frame(STEP,{x:0,z:0})
   for(const q of a)assert(clearLake(q.x,q.z))
   if(a[0].x>42.22)clear|=1
   if(a[1].x<37.44)clear|=2
 }
 assert.equal(clear,3)
}
checkEdges()
routeTest()
for(const mode of ['far','bank','jog']){
 const ref=simulate(60,mode)
 for(const hz of [30,120]){
   const state=simulate(hz,mode)
   // A continuously moving observer is sampled at the display cadence.
   if(mode!=='jog')assert.deepEqual(state,ref)
 }
}
console.log('PASS 9 ten-minute simulations, boat crossing, high viewpoint and nearby retreat')

