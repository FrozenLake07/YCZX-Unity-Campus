// Physical capsule walk at all five corridor lips and along each flight,
// plus low probes between landings that would hit the former wall.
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
let previous,passes=0,steps=0,walk=0,maxError=0
async function sync(p) {
  if(previous&&Math.hypot(...p.map((x,i)=>x-previous[i]))<1.6)return
  previous=p.slice()
  const rows=selectFiles(index,p,{filter:v=>v.layer===7,collisionRange:8})
  const ids=new Set(rows.map(v=>v.url))
  for(const id of cache.keys())if(!ids.has(id))cache.delete(id)
  for(const v of rows)if(!cache.has(v.url))cache.set(v.url,await decode(readAsset(v.url)))
  assert(world.sync(rows,cache))
}
async function route(parts){
 let p=parts[0]
 await sync(p)
 const floor=world.floor(p,{drop:.25})
 assert(floor,JSON.stringify({p}))
 p=[p[0],floor.y,p[2]]
 for(const end of parts.slice(1)){
   const d=(q)=>Math.hypot(end[0]-q[0],end[2]-q[2])
   let previous=d(p)
   while(previous>.01){
     await sync(p)
     const rate=Math.min(1,.051/previous)
     const next=world.move(p,[(end[0]-p[0])*rate,0,(end[2]-p[2])*rate])
     const rest=d(next.position)
     assert(next.grounded&&rest<previous-.0005,JSON.stringify({p,end,rest,previous,grounded:next.grounded}))
     steps++
     walk+=previous-rest
     previous=rest
     p=next.position
   }
   const e=Math.abs(p[1]-end[1])
   maxError=Math.max(e,maxError)
   assert(e<.026,JSON.stringify({p,end,e}))
 }
 passes++
}
async function both(points){
 await route(points);await route(points.slice().reverse())
}
for(let i=0;i<5;i++){
 const h=1.9+3.8*i
 // Classroom fronts start at 39.33. Cross the full span on the corridor
 // side of that line, and the wider stair vestibule nearer the first tread.
 for(const z of [-37.45,-38.65,-38.995])
  await both([[-25.64,h,z],[-16.09,h,z]])
 await both([[-23.68,h,-39.893],[-18.651,h,-39.893]])
 if(i===4)continue
 for(const offset of [-.40,0,.40]){
    const left=-22.56+offset,right=-19.73+offset
    await both([[left,h,-38.33],[left,h,-40.13],
      [left,h+1.90,-44.04],[left,h+1.90,-44.83],
      [right,h+1.90,-44.83],[right,h+1.90,-44.02],
      [right,h+3.8,-39.93],[right,h+3.8,-38.33]])
 }
}
console.log(JSON.stringify({passes,steps,metres:+walk.toFixed(2),maxErrorMm:+(maxError*1000).toFixed(2)}))
