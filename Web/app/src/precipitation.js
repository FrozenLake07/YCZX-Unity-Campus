import * as T from 'three/webgpu'
import {vec2, vec3, float, abs, mix, smoothstep, max, sin, cos, dot, cross, length,
  normalize, fract, cameraWorldMatrix, cameraPosition, attribute, positionGeometry,
  varying, uniform, step} from 'three/tsl'
import { screenRoof } from './climate.js'

// Camera-local volume, world-locked trajectories. A drop moves to the far
// side of the box only while outside its radial fade, never on camera yaw.
// No new buffers or particle objects need to be allocated on a weather edit.
function layer(env,snow,small){
 const geometry=new T.InstancedBufferGeometry()
 const shape=new T.PlaneGeometry(2,2,1,1)
 geometry.setAttribute('position',shape.attributes.position)
 geometry.setAttribute('uv',shape.attributes.uv)
 geometry.setIndex(shape.getIndex())
 let seed=snow?40573:60285
 const rand=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)>>>7)/33554432
 const count=snow?(small?3170:6900):(small?5260:13400)
 const seeds=new Float32Array(count*4)
 for(let i=0;i<seeds.length;i++)seeds[i]=rand()
 geometry.setAttribute('origin',new T.InstancedBufferAttribute(seeds,4))
 geometry.instanceCount=count
 const m=new T.MeshBasicNodeMaterial({side:T.DoubleSide,depthTest:true,depthWrite:false,transparent:true})
 m.forceSinglePass=true
 const random=attribute('origin','vec4'),size=random.w
 const t=env.clock
 const amount=snow?env.air.snow:env.air.rain
 const fall=snow?size.mul(.67).add(.68):size.mul(3.37).add(7.06)
 const phase=random.x.mul(34).add(random.z.mul(72.12))
 const sway=sin(t.mul(.58).add(phase))
 const drift=cos(t.mul(.331).add(phase))
 const gust=sin(t.mul(.43)).add(sin(t.mul(.19)).mul(.6))
 const windX=snow?t.mul(.496).add(sway.mul(.65)).add(gust.mul(.666)):t.mul(1.257).add(gust.mul(.554))
 const windZ=snow?t.mul(-.271).add(drift.mul(.729)):t.mul(-.52).add(drift.mul(.074))
 const span=small?24:36,height=small?16:24
 const domain=vec3(span,height,span)
 const gravity=vec3(windX,t.mul(fall.negate()),windZ)
 const center=fract(random.xyz.add(gravity.sub(cameraPosition).div(domain)).add(.5)).sub(.5).mul(domain).add(cameraPosition)
 const delta=center.sub(cameraPosition)
 const distance=length(delta).max(.001)
 const shapeFade=float(1).sub(smoothstep(span*.301,span*.478,distance))
 const fade=shapeFade.mul(smoothstep(.38,1.83,distance)).mul(float(1).sub(smoothstep(height*.36,height*.487,abs(delta.y))))
 const roof=screenRoof(center,env.air)
 const exposed=smoothstep(roof.add(.017),roof.add(snow?.142:.196),center.y)
 const use=step(size.mul(.74),amount.add(.182)).mul(smoothstep(.0,.31,amount))
 const overcast=env.outdoor.mul(.5).add(.5)
 const intensity=size.mul(snow?.66:.217).add(snow?.288:.193)
 const density=varying(exposed.mul(fade).mul(use).mul(intensity).mul(amount.sqrt()))
 const radius=snow?size.mul(.0148).add(.0112).mul(distance.mul(.038).add(1)):
   size.mul(.00282).add(.00212).add(distance.mul(.000782))
 const down=snow?cameraWorldMatrix.element(1).xyz:normalize(vec3(gust.mul(-.215).sub(1.257),fall,.52))
 const side=snow?cameraWorldMatrix.element(0).xyz:normalize(cross(delta,down).add(vec3(1e-6,0,0)))
 const horizontal=side.mul(positionGeometry.x).mul(radius)
 const stretch=snow?radius:fall.mul(.0087).add(.021)
 const vertical=down.mul(positionGeometry.y).mul(stretch)
 const h=positionGeometry.xy
 m.positionNode=center.add(horizontal).add(vertical)
 const coord=varying(h)
 const radial=dot(coord,coord)
 const foggy=snow?float(1).sub(smoothstep(.031,1,radial)):float(1).sub(smoothstep(.016,.99,abs(coord.x))).mul(float(1).sub(coord.y.mul(coord.y)))
 m.opacityNode=density.mul(foggy)
 m.colorNode=snow?vec3(1.4,1.51,1.585).mul(overcast):
    mix(vec3(.563,.711,.881),env.horizon, .487).mul(overcast).mul(1.173)
 const mesh=new T.Mesh(geometry,m)
 mesh.name=snow?'雪片':'细雨'
 mesh.visible=false
 mesh.frustumCulled=false
 mesh.renderOrder=snow?203:202
 mesh.userData.skipMirror=true
 return {mesh,count,amount}
}
export function precipitation(scene,env,small){
 const systems=[layer(env,false,small),layer(env,true,small)]
 for(const {mesh} of systems)scene.add(mesh)
 function update(){
   for(const {mesh,amount} of systems)mesh.visible=amount.value>.004
 }
 return {update,systems}
}
