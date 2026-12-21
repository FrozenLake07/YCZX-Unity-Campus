import * as T from 'three/webgpu'
import {blockSize} from './blocks.js'

// Campus meshes can span several blocks or floors. Use the actual camera
// frustum on the main pass only. The source always stays fully resident for
// shadows, water reflections, collision and a turn in the opposite direction.
export function visibleCampus(renderer,camera,pass){
  const frustum=new T.Frustum(),pv=new T.Matrix4(),box=new T.Box3(),matrix=new T.Matrix4()
  const batches=new WeakMap()
  function create(source,size){
    const geometry=source.geometry,instanced=source.isInstancedMesh
    const g=new T.BufferGeometry(),pairs=[]
    for(const [key,a] of Object.entries(geometry.attributes)){
      if(instanced&&a.isInstancedBufferAttribute){
        const filtered=new T.InstancedBufferAttribute(new a.array.constructor(a.array.length),a.itemSize,a.normalized).setUsage(T.DynamicDrawUsage)
        g.setAttribute(key,filtered)
        pairs.push([a,filtered])
      }else g.setAttribute(key,a)
    }
    g.setIndex(geometry.index)
    const m=instanced?new T.InstancedMesh(g,source.material,size):new T.Mesh(g,source.material)
    if(instanced)pairs.push([source.instanceMatrix,m.instanceMatrix.setUsage(T.DynamicDrawUsage)])
    m.matrixAutoUpdate=false
    m.matrixWorld=source.matrixWorld
    m.receiveShadow=source.receiveShadow
    m.name=source.name
    const entry={mesh:m,pairs,flags:new Uint8Array(size),version:-1}
    batches.set(source,entry)
    geometry.addEventListener('dispose',()=>{
      g.dispose()
      if(instanced)m.dispose()
      batches.delete(source)
    })
    return entry
  }
  // Keep one contiguous range per opaque mesh. A rapid turn should never
  // generate or upload new geometry indices, even for a very large facade.
  function inside(b,j){
    for(const p of frustum.planes){
      const {x,y,z}=p.normal
      if(p.constant+x*b[j+(x>0?3:0)]+y*b[j+(y>0?4:1)]+z*b[j+(z>0?5:2)]<0)return false
    }
    return true
  }
  function filterBlocks(source,data){
    let a=0,b=data.length-6
    while(a<=b&&!inside(data,a))a+=6
    if(a>b)return null
    while(b>a&&!inside(data,b))b-=6
    if(a===0&&b===data.length-6)return source
    const {mesh}=batches.get(source)||create(source,0)
    const begin=a/6*blockSize
    const end=Math.min((b/6+1)*blockSize,source.geometry.index.count)
    mesh.geometry.setDrawRange(begin,end-begin)
    return mesh
  }
  function filterInstances(source){
    const {count,instanceMatrix,geometry}=source
    const item=batches.get(source)||create(source,instanceMatrix.count)
    const {flags,mesh,pairs}=item
    // Include tree wind, the fine movement at the tip of the canopy
    // and the seasonal handover in each conservative box.
    const growth=source.userData.batch===26?2.9:.45
    let n=0,changed=item.version!==instanceMatrix.version
    item.version=instanceMatrix.version
    for(let i=0;i<count;i++){
      matrix.fromArray(instanceMatrix.array,i*16)
      box.copy(geometry.boundingBox).applyMatrix4(matrix).expandByScalar(growth)
      const on=frustum.intersectsBox(box)?1:0
      if(on!==flags[i]){flags[i]=on;changed=true}
      n+=on
    }
    if(!n)return null
    if(n===count)return source
    mesh.count=n
    for(const pair of pairs){
      const [a,out,version]=pair
      if(!changed&&version===a.version)continue
      pair[2]=a.version
      let cursor=0
      for(let i=0;i<count;i++)if(flags[i]){
        for(let j=i*a.itemSize,end=j+a.itemSize;j<end;j++)out.array[cursor++]=a.array[j]
      }
      out.needsUpdate=true
    }
    return mesh
  }
  function render(object,scene,eye,geometry,material,group,lights,clipping,passId){
    if(eye===camera&&!group){
      const {blocks,batch}=object.userData
      if(blocks)object=filterBlocks(object,blocks)
      else if(batch&&object.count>1)object=filterInstances(object)
      if(!object)return
      geometry=object.geometry
    }
    renderer.renderObject(object,scene,eye,geometry,material,group,lights,clipping,passId)
  }
  return ()=>{
    camera.updateMatrixWorld()
    pv.multiplyMatrices(camera.projectionMatrix,camera.matrixWorldInverse)
    frustum.setFromProjectionMatrix(pv,camera.coordinateSystem,camera.reversedDepth)
    for(const plane of frustum.planes)plane.constant+=.48
    const saved=renderer.getRenderObjectFunction()
    renderer.setRenderObjectFunction(render)
    try{pass.render()}finally{renderer.setRenderObjectFunction(saved)}
  }
}
