import assert from 'node:assert/strict'
import fs from 'node:fs'
import {gzipSync} from 'node:zlib'
import * as T from 'three/webgpu'
import {blocks,blockSize} from '../src/blocks.js'
import {visibleCampus} from '../src/visibility.js'
import {unpack,decodeIndex} from '../../webdata/decode.mjs'
import {schedule} from '../../webdata/schedule.mjs'

// Three.js normally invokes these callbacks for the active camera and again
// for light and reflection cameras, with the same resident mesh.
const eye=new T.PerspectiveCamera(66,.6,.07,640)
const other=new T.PerspectiveCamera()
const original=()=>{}
const shown=[]
const renderer={
  fn:original,
  getRenderObjectFunction(){return this.fn},
  setRenderObjectFunction(fn){this.fn=fn},
  renderObject(mesh,_scene,camera,geometry){
    assert.equal(mesh.geometry,geometry)
    shown.push({mesh,camera,count:mesh.count,faces:Math.min(geometry.index.count,geometry.drawRange.count)})
  }
}
const material=new T.MeshBasicMaterial()
const data={index:new Uint16Array(4*blockSize),position:new Float32Array(36),layer:1}
for(let j=0;j<4;j++){
  const x=j&1?28:0
  data.position.set([x,0,-5,x,1,-5,x+1,0,-5],9*j)
  for(let k=0;k<blockSize;k++)data.index[j*blockSize+k]=j*3+k%3
}
blocks(data)
const g=new T.BufferGeometry()
g.setAttribute('position',new T.BufferAttribute(data.position,3))
g.setIndex(new T.BufferAttribute(data.index,1))
const building=new T.Mesh(g,material)
building.userData.blocks=data.blocks
const batch=new T.InstancedMesh(new T.BoxGeometry(1,2,1),material,3)
batch.geometry.computeBoundingBox()
batch.userData.batch=21
batch.geometry.setAttribute('handover',new T.InstancedBufferAttribute(new Float32Array([1,3,2,4,3,5]),2))
const move=(i,x)=>batch.setMatrixAt(i,new T.Matrix4().makeTranslation(x,0,-5))
move(0,0);move(1,19);move(2,0)
const draw=visibleCampus(renderer,eye,{render(){
  for(const camera of [eye,other])for(const mesh of [building,batch]){
    renderer.fn(mesh,null,camera,mesh.geometry,material,null)
  }
}})
draw()
assert.equal(shown.length,4)
assert.equal(shown[0].faces,3*blockSize)
assert.equal(shown[0].mesh.geometry.index,g.index)
assert.equal(shown[1].count,2)
assert.equal(shown[1].mesh.geometry.getAttribute('handover').getX(1),3)
assert.equal(shown[2].mesh,building)
assert.equal(shown[3].mesh,batch)
assert.equal(shown[3].count,3)
assert.equal(renderer.fn,original)
shown.length=0
move(0,19);move(1,0);batch.instanceMatrix.needsUpdate=true
draw()
assert.equal(shown[1].mesh.geometry.getAttribute('handover').getX(0),2)
shown.length=0
eye.rotation.y=Math.PI
draw()
assert.equal(shown.length,2)
assert(shown.every(x=>x.camera===other))
assert.equal(batch.count,3)
assert.equal(g.index.count,4*blockSize)
shown.length=0
eye.rotation.y=0
draw()
assert.equal(shown[0].faces,3*blockSize)
const fail=visibleCampus(renderer,eye,{render(){throw Error('device lost')}})
assert.throws(fail,/device lost/)
assert.equal(renderer.fn,original)
batch.geometry.dispose();batch.dispose();g.dispose();material.dispose()

const native=globalThis.DecompressionStream
try{
  const sample=new TextEncoder().encode('云游盐中')
  for(const api of [native,undefined,class{constructor(){throw Error('unavailable')}}]){
    globalThis.DecompressionStream=api
    assert.deepEqual(await unpack(gzipSync(sample)),sample)
    assert.deepEqual(await unpack(sample),sample)
  }
}finally{globalThis.DecompressionStream=native}

const index=await decodeIndex(fs.readFileSync(new URL('../../site/data/index.json.gz',import.meta.url)))
let checked=0
for(const site of index.landmarks)for(let season=0;season<4;season++){
  const [x,y,z]=site.position
  const compare=compact=>schedule(index,[x,y+1.613,z],{
    continuous:true,foundation:true,mobile:true,quality:'small',compact,season
  }).wanted.filter(t=>['base','glass','lake','shell','collision','canopy','horizon'].includes(t.kind)).map(t=>t.url).sort()
  assert.deepEqual(compare(true),compare(false),site.label)
  checked++
}
console.log('PASS camera blocks, instanced renewal, shadow view, gzip fallbacks and '+checked+' site/season structural checks')
