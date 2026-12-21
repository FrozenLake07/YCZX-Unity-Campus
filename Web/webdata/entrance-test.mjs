// Sweep the walking capsule across the platform, the west entrance and the art centre.
import fs from 'node:fs'
import path from 'node:path'
import assert from 'node:assert/strict'
import {decode,decodeIndex} from './decode.mjs'
import {CampusCollision} from './collision.mjs'
import {selectFiles} from './schedule.mjs'

const dir=path.resolve(process.argv[2])
const index=await decodeIndex(fs.readFileSync(path.join(dir,'index.json.gz')))
import {Sections} from '../app/src/sections.js'
const packs=new Sections(index,false).directory
function readAsset(url){
  const chunk=packs.get(url)
  if(!chunk)return fs.readFileSync(path.join(dir,url))
  const data=fs.readFileSync(path.join(dir,'..',chunk.section.path))
  assert.equal(data.byteLength,chunk.section.size)
  return data.subarray(chunk.start,chunk.end)
}
const world=new CampusCollision(),cache=new Map()
let previous,pairs=0,stops=0,steps=0,highest=0
async function sync(p) {
  if(previous&&Math.hypot(p[0]-previous[0],p[2]-previous[2])<2.2)return
  previous=p.slice()
  const rows=selectFiles(index,p,{filter:v=>v.layer===7,collisionRange:6})
  const ids=new Set(rows.map(v=>v.url))
  for(const id of cache.keys())if(!ids.has(id))cache.delete(id)
  for(const v of rows)if(!cache.has(v.url))cache.set(v.url,await decode(readAsset(v.url)))
  assert(world.sync(rows,cache))
}
async function run(a,b,stopX=null,stopZ=null,current=null){
 let p=current??[a[0],3.804,a[1]]
 await sync(p)
 const floor=world.floor(p,{drop:.26})
 assert(floor&&Math.abs(floor.y-p[1])<.023,JSON.stringify([p,floor?.y]))
 p[1]=floor.y
 const n=Math.ceil(Math.hypot(b[0]-a[0],b[1]-a[1])/.061)
 const d=[(b[0]-a[0])/n,0,(b[1]-a[1])/n]
 for(let i=0;i<n;i++){
   await sync(p)
   const next=world.move(p,d);steps++
   const h=Math.abs(next.position[1]-3.804)
   highest=Math.max(h,highest)
   assert(next.grounded&&h<.027,JSON.stringify({p,h,grounded:next.grounded}))
   p=next.position
 }
 const err=Math.hypot(p[0]-b[0],p[2]-b[1])
 if(stopX===null&&stopZ===null)assert(err<.03,JSON.stringify({a,b,p,err}))
 else{
   const standoff=stopX===null?Math.sign(b[1]-a[1])*(stopZ-p[2]):Math.sign(b[0]-a[0])*(stopX-p[0])
   assert(standoff>.1&&standoff<.47,JSON.stringify({a,b,p,stopX,standoff}))
   stops++
 }
 return p
}
async function both(a,b){
 await run(a,b);await run(b,a);pairs++
}
for(const mid of [-10.288,-3.0775,4.097,11.252]){
 for(const dx of [-2.47,-1.36,-.39,0,.39,1.36,2.47]){
   const x=mid+dx
   await both([x,59.073],[x,53.57])
 }
}
for(const z of [54.94,55.67,56.6,57.95,58.72]){
  await both([-13.06,z],[13.972,z])
  await run([-12.184,z],[-14.5,z],-13.726)
  if(z<55||z>57.18)await run([13.212,z],[15.735,z],14.91)
  else await both([12.107,z],[24.906,z])
}
for(const gap of [-.34,0,.34]){
  await both([11.2,56.08+gap],[34,56.08+gap])
  await both([-15.715,52.145+gap],[-11.89,52.145+gap])
  // The north part of the east partition is solid in both directions.
  await run([12,46.471+gap],[17.5,46.471+gap],14.91)
  await run([17.5,46.471+gap],[12,46.471+gap],15.10)
  // Follow the open south bay from the stair lobby to both north doors.
  await both([17.5+gap,46.471],[17.5+gap,56.08])
  await both([13.858+gap,56.08],[13.858+gap,46.471])
}
for(const z of [53.52,53.26,51.011,50.875]){
  await run([-12.15,z],[-14.58,z],-13.79)
}
// The west opening centres on the last stair flight. After the east
// opening, turn across the continuous landing onto the teaching bridge.
for(const offset of [-.286,0,.286]){
  await both([12.178+offset,46.37],[12.178+offset,38.418])
  await both([13.858+offset,46.37],[13.858+offset,41.128])
  await both([13.858+offset,41.128+offset],[17.40+offset,41.128+offset])
  await both([17.40+offset,41.128+offset],[17.40+offset,36.79])
}
await both([12.178,38.418],[12.327,37.394])
await both([12.344,41.51],[17.40,41.51])
await both([17.36,41.128],[20.508,41.128])
for(const x of [13.018,15.25,16.36,17.26,18.744]){
  await run([x,44.42],[x,41.87],null,x===13.018?43.363:42.644)
  await run([x,41.075],[x,43.778],null,42.644)
}
for(const z of [43.93,44.58,49.58,50.18,50.67,51.34,53.18,54.1]){
  await run([12.88,z],[16.12,z],14.91)
  await run([16.12,z],[12.88,z],z>53.96?15.282:15.10)
}
// Walk directly along the junction the player pointed out. An old return
// wall, footplate, floor step or occluded collider will stop this sweep.
for(const x of [13.70,14.024,14.239,14.48])await both([x,48.10],[x,58.85])
// Both directions of a complete tour, not a series of disconnected
// line segments. Include the threshold at the beginning and the end.
const pathGallery=[[11.252,56.08],[16.4,56.08],[25.54,56.08],[30.5,56.08],[34.0,56.08],[37.1923,52.79372],[39.58656,50.39946],[41.18887,48.79716],[42.1378,47.84822],[43.43746,49.18607],[44.9033,51.08041],[45.21018,52.72231],[45.43928,54.63715],[45.40746,55.22193],[45.03835,55.97995],[44.20468,56.10935],[43.10583,56.29744],[42.32448,58.16774],[40.28518,59.67246],[37.88243,61.78529],[38.12356,63.69236],[39.88637,65.45518],[41.98295,63.4972],[44.00951,62.0943],[44.83824,60.632],[45.34382,59.45891],[45.34453,57.95773],[45.31978,57.21456],[45.10836,56.61281],[45.03835,55.97995],[45.40746,55.22193],[45.43928,54.63715],[45.21018,52.72231],[44.9033,51.08041],[43.43746,49.18607],[42.1378,47.84822],[41.18887,48.79716],[39.58656,50.39946],[37.1923,52.79372],[34.0,56.08],[30.5,56.08],[25.54,56.08],[16.4,56.08],[11.252,56.08]]
const outer=[[11.252,56.08],[16.4,56.08],[25.54,56.08],[30.5,56.08],[31.14936,58.48311],[34.96774,62.30148],[35.95769,63.29143],[38.12356,63.69236],[39.88637,65.45518],[41.98295,63.4972],[44.00951,62.0943],[44.83824,60.632],[45.34382,59.45891],[45.34453,57.95773],[45.31978,57.21456],[45.10836,56.61281],[45.03835,55.97995],[45.40746,55.22193],[45.43928,54.63715],[45.21018,52.72231],[44.9033,51.08041],[43.43746,49.18607],[42.1378,47.84822],[41.18887,48.79716],[39.58656,50.39946],[37.1923,52.79372],[34.0,56.08],[30.5,56.08],[25.54,56.08],[16.4,56.08],[11.252,56.08]]
const cross=[[11.252,56.08],[16.4,56.08],[25.54,56.08],[30.5,56.08],[31.14936,58.48311],[34.96774,62.30148],[35.95769,63.29143],[37.88243,61.78529],[40.28518,59.67246],[42.32448,58.16774],[43.10583,56.29744],[44.20468,56.10935],[45.03835,55.97995],[45.40746,55.22193],[45.43928,54.63715],[45.21018,52.72231],[44.9033,51.08041],[43.43746,49.18607],[42.1378,47.84822],[41.18887,48.79716],[39.58656,50.39946],[37.1923,52.79372],[34.0,56.08],[30.5,56.08],[25.54,56.08],[16.4,56.08],[11.252,56.08]]
assert.deepEqual(pathGallery[14],pathGallery[29])
for(const route of [pathGallery,outer,cross]){
 for(const path of [route,route.slice().reverse()]){
  let current
  for(let i=1;i<path.length;i++)
     current=await run(path[i-1],path[i],null,null,current)
  assert(Math.hypot(current[0]-path[0][0],current[2]-path[0][1])<.03)
 }
 pairs+=route.length-1
}

// Administrative building, ground floor at the covered link to the auditorium.
// Keep the capsule, height and streamed tiles continuous across both thresholds.
const westEntrance={routes:0,passes:0,barriers:0,steps:0,maxStepMm:0}
async function westWalk(route,barrierZ=null){
 let p=[route[0][0],-.39,route[0][1]]
 await sync(p)
 const base=world.floor(p,{rise:.11,drop:.18})
 assert(base,JSON.stringify({route,reason:'no starting floor'}))
 p[1]=base.y
 for(let j=1;j<route.length;j++){
   const [ax,az]=route[j-1],[bx,bz]=route[j]
   const n=Math.ceil(Math.hypot(bx-ax,bz-az)/.05)
   const d=[(bx-ax)/n,0,(bz-az)/n]
   for(let i=0;i<n;i++){
     await sync(p)
     const q=world.move(p,d),h=q.position[1]
     westEntrance.steps++
     assert(q.grounded&&h>-.5&&h<-.31,JSON.stringify({route,p,h,grounded:q.grounded}))
     if(barrierZ===null)westEntrance.maxStepMm=Math.max(westEntrance.maxStepMm,Math.round(Math.abs(h-p[1])*1000))
     assert(Math.abs(h-p[1])<(barrierZ===null ? .018 : .055),JSON.stringify({route,p,h}))
     if(barrierZ===null)assert(!q.blocked,JSON.stringify({route,p,blockedAt:q.position}))
     p=q.position
   }
   if(barrierZ===null)assert(Math.hypot(p[0]-bx,p[2]-bz)<.02,JSON.stringify({route,p,bx,bz}))
 }
 if(barrierZ!==null){
   const distance=(barrierZ-p[2])*Math.sign(route.at(-1)[1]-route[0][1])
   assert(distance>.12&&distance<.54,JSON.stringify({route,p,distance}))
   westEntrance.barriers++
 }
}
// Approach the threshold from the direct link, then enter the building.
await westWalk([[-36.71,65.97],[-39.085,62],[-39.085,57.2]])
westEntrance.passes++
const vestibule=[[-39.085,64],[-39.085,57.6],[-40.5,53.25],[-40.5,49.2],[-32,49.2]]
for(const entry of [[[-49.2,72],[-49.2,64]],[[-31,64]]]){
 const route=[...entry,...vestibule]
 await westWalk(route)
 await westWalk([...route].reverse())
 westEntrance.routes+=2
}
for(const dx of [-.53,-.26,0,.26,.53]){
 const x=-39.085+dx
 await westWalk([[x,62.4],[x,57.2]])
 await westWalk([[x,57.2],[x,62.4]])
 westEntrance.passes+=2
}
for(const x of [-40.63,-37.54]){
 await westWalk([[x,62],[x,58]],59.705)
 await westWalk([[x,58],[x,62]],59.705)
}
for(const x of [-33.3,-30])await westWalk([[x,62],[x,58]],59.94)

// The removed elbow of the white colonnade and the former art entrance
// should both be traversable. Only the relocated facade has three steps.
const art={paths:0,stairs:0,steps:0}
async function avenue(a,b,onStairs=false){
 let p=[a[0],-.45,a[1]]
 await sync(p)
 const floor=world.floor(p,{rise:.12,drop:.17})
 assert(floor&&Math.abs(floor.y+.45)<.02,JSON.stringify({a,floor:floor?.y}))
 p[1]=floor.y
 const n=Math.ceil(Math.hypot(a[0]-b[0],a[1]-b[1])/.05)
 const d=[(b[0]-a[0])/n,0,(b[1]-a[1])/n]
 const levels=[]
 for(let i=0;i<n;i++){
   await sync(p)
   const q=world.move(p,d)
   art.steps++
   assert(q.grounded,JSON.stringify({a,b,p}))
   if(q.blocked){
     assert(onStairs&&p[0]<-29.95&&p[0]>-30.48,JSON.stringify({a,b,p}))
     break
   }
   if(onStairs){
     if(Math.abs(q.position[1]-p[1])>.04)levels.push(Math.round(q.position[1]*100))
   }else assert(Math.abs(q.position[1]+.45)<.02,JSON.stringify({a,b,p}))
   p=q.position
 }
 if(onStairs){
   assert.deepEqual(levels,[-28,-11,6])
   assert(p[0]<-29.95&&p[0]>-30.48)
   art.stairs++
 }else{
   assert(Math.hypot(b[0]-p[0],b[1]-p[2])<.02)
   art.paths++
 }
}
for(const x of [-27.88,-28.31,-28.84,-29.3]){
 await avenue([x,249.43],[x,261.3])
 await avenue([x,261.3],[x,249.43])
}
for(const x of [-23.89,-24.3,-24.76,-25.04]){
 await avenue([x,204.41],[x,216.81])
 await avenue([x,216.81],[x,204.41])
}
for(const z of [252.5,253,254.2,255.4,256.8,257])await avenue([-25,z],[-32,z],true)
assert.equal(index.landmarks[30].label,'艺术中心')
assert.deepEqual(index.landmarks[30].position,[-19.76,-.4775,256.6])

console.log(JSON.stringify({art,westEntrance,openWays:2*pairs,wallStops:stops,steps,maxHeightErrorMm:+(highest*1000).toFixed(2)}))
