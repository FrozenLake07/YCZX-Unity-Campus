import { HDRLoader } from 'three/addons/loaders/HDRLoader.js'
import { FloatType } from 'three'
import { expandContacts } from '../src/contact.mjs'
import { schedule } from '../../webdata/schedule.mjs'
import { gzipSync, gunzipSync } from 'node:zlib'
import { createHash } from 'node:crypto'
import assert from 'node:assert/strict'

const digest=b=>createHash('sha256').update(b).digest('hex')

// Prepare a lower resolution, linear-light RGBE mip level for small screens.
// The desktop texture and the shape of the sky dome do not change.
export function skyLevel(encoded){
  const hdr=gunzipSync(encoded)
  const parse=buffer=>new HDRLoader().setDataType(FloatType).parse(buffer)
  const {data,width,height}=parse(hdr.buffer.slice(hdr.byteOffset,hdr.byteOffset+hdr.length))
  assert(width===2048&&height===512)
  const w=width/2,h=height/2
  const raw=Buffer.alloc(w*h*4)
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){
    const a=8*(y*width+x),b=a+width*4,j=(y*w+x)*4
    const mean=i=>(data[a+i]+data[a+i+4]+data[b+i]+data[b+i+4])*.25
    const r=mean(0),g=mean(1),blue=mean(2),peak=Math.max(r,g,blue)
    if(peak<1e-30)continue
    const exp=Math.floor(Math.log2(peak))+1
    const scale=255*Math.pow(2,-exp)
    raw[j]=Math.round(r*scale)
    raw[j+1]=Math.round(g*scale)
    raw[j+2]=Math.round(blue*scale)
    raw[j+3]=exp+128
  }
  // Radiance readers also accept flat RGBE instead of scanline RLE.
  assert(!(raw[0]===2&&raw[1]===2&&raw[2]<128))
  const output=Buffer.concat([Buffer.from('#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n-Y '+h+' +X '+w+'\n'),raw])
  const check=parse(output.buffer.slice(output.byteOffset,output.byteOffset+output.length))
  assert.equal(check.width,w)
  assert.equal(check.height,h)
  assert(check.data.every(Number.isFinite))
  return gzipSync(output,{level:9})
}

// The standard per-area layout is still valid for deep links and other
// locations. Concatenate the same small compressed records for the gate.
export function arrival(db,read,write){
  const ids=new Map(db.files.map((file,i)=>[file.url,i]))
  const regions=new Map()
  for(const [name,members] of db.packs){
    let offset=0
    for(const i of members){
      regions.set(i,[name,offset])
      offset+=db.files[i].bytes
    }
  }
  const [x,y,z]=db.landmarks[48].position
  const chosen=new Set()
  for(let season=0;season<4;season++){
    const {wanted}=schedule(db,[x,y+1.613,z],{continuous:true,foundation:true,season,mobile:true,compact:true,quality:'small'})
    for(const row of wanted)chosen.add(ids.get(row.url))
  }
  let rows=[],members=[],size=0
  const packs=[],inputs=new Map()
  const flush=()=>{
    if(!size)return
    const data=Buffer.concat(rows)
    const path='art/area-'+digest(data).slice(0,24)+'.bin'
    write(path,data)
    packs.push([path,members])
    size=0;members=[];rows=[]
  }
  for(const i of chosen){
    const file=db.files[i]
    const [key,offset]=regions.get(i)||['data/'+file.url,0]
    if(!inputs.has(key))inputs.set(key,read(key))
    const bytes=inputs.get(key).subarray(offset,offset+file.bytes)
    assert.equal(file.url,'tiles/'+digest(bytes).slice(0,20)+'.dat')
    if(size+bytes.length>1340000)flush()
    size+=bytes.length
    members.push(i)
    rows.push(bytes)
  }
  flush()
  db.arrival=packs
  return packs.map(([key])=>key)
}

// The nine classroom light-field cells have even dimensions. Filter pairs
// inside each cell, including the desk contact channel, without mixing rooms.
export function deskLevel(encoded){
  const w=3072,h=2496
  const rgba=expandContacts(gunzipSync(encoded),w,h,true)
  const compact=Buffer.alloc(w*h)
  for(let y=0,j=0;y<h;y+=2)for(let x=0;x<w;x+=2){
    const first=(y*w+x)*4,next=first+w*4
    for(let c=0;c<4;c++)compact[j++]=(rgba[first+c]+rgba[first+c+4]+rgba[next+c]+rgba[next+c+4]+2)>>2
  }
  return gzipSync(compact,{level:9})
}
