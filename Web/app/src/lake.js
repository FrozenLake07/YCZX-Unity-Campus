import { requestBytes } from './network.js'
import * as T from 'three/webgpu'
import { rainfallWaves } from './climate.js'
import { Fn, If, uniform, texture, vec2, vec3, vec4, float, dot, mix, abs, max, min, pow, smoothstep, step, fract, sin, cos, normalize,
         select, length, reflect, fwidth, positionWorld, cameraPosition, equirectUV } from 'three/tsl'
import {unpack} from '../../webdata/decode.mjs'

export async function lakeMaps(){
 const bits=await unpack(await requestBytes('art/lake.bin'))
 if(bits.length!==256*256*4+384*704)throw Error('岸线尺寸不符')
 const slopes=new T.DataTexture(bits.subarray(0,262144),256,256,T.RGBAFormat)
 const banks=new T.DataTexture(bits.subarray(262144),384,704,T.RedFormat)
 slopes.wrapS=slopes.wrapT=T.RepeatWrapping
 for(const field of [slopes,banks]){
   field.generateMipmaps=true
   field.magFilter=T.LinearFilter
   field.minFilter=T.LinearMipmapLinearFilter
   field.anisotropy=4
   field.needsUpdate=true
 }
 return {slopes,banks}
}

// All three planes share one colour target. Capture only the nearest surface
// that can contribute to this frame. A world-space projection remains valid
// between captures, even as the viewer changes direction.
export function mirror(renderer,scene,mobile,pavement=null){
 const gpu=!!renderer.backend.isWebGPUBackend
 const rt=new T.RenderTarget(4,4,{type:gpu?T.HalfFloatType:T.UnsignedByteType,samples:0,depthBuffer:true,stencilBuffer:false})
 rt.texture.name=pavement?'雨后路面':'岸上实景倒影'
 const ground={y:-.44,range:15}
 // The returned light at the polished 2F foyer can use the wet-paving
 // buffer. Never allocate a third mirror, nor capture it for other rooms.
 const hall={y:3.804,range:11,box:new T.Box3(new T.Vector3(-13.73,3.795,42.8),new T.Vector3(32.97,3.805,54.11))}
 // All architecture materials can reflect a wet street. A separate copy
 // prevents the attachment from being sampled during its own render.
 const street=pavement?new T.RenderTarget(4,4,{type:rt.texture.type,depthBuffer:false,stencilBuffer:false}):null
 if(street)renderer.initRenderTarget(street)
 const cam=new T.PerspectiveCamera()
 cam.coordinateSystem=renderer.coordinateSystem
 const unitUp=new T.Vector3(0,1,0),direction=new T.Vector3(),plane=new T.Plane(),q=new T.Vector4(),clip=new T.Vector4()
 const m=new T.Matrix4(),volume=new T.Frustum(),size=new T.Vector2()
 const bounds=[
   [29.14,150.4,72.5,235,-.322,49],
   [-9.04,99.72,9.04,117.8,-1.424,29],
   [-166,-83.5,320,-72.5,-.59,22]
 ].map(([a,b,c,d,y,range])=>({y,range,box:new T.Box3(new T.Vector3(a,y-.04,b),new T.Vector3(c,y+.04,d))}))
 const level=uniform(-99),projection=uniform(new T.Matrix4()),weight=uniform(0)
 const last=new T.Vector3(1e5,1e5,1e5),rotation=new T.Quaternion(),hidden=[]
 let tick=-1000,active=null,zoom=0,shots=0
 const update=(camera,world,force,now,prime=false)=>{
   const eye=camera.position
   const low=world.quality==='small'
   m.multiplyMatrices(camera.projectionMatrix,camera.matrixWorldInverse)
   volume.setFromProjectionMatrix(m,camera.coordinateSystem,camera.reversedDepth)
   let best=Infinity,site=null
   if(pavement){
     const {air}=pavement
     const hallDist=hall.box.distanceToPoint(eye)
     if(eye.y>4.04&&eye.y<7.85&&eye.z>42.0&&eye.z<59.7&&hallDist<6&&volume.intersectsBox(hall.box)){
       site=hall;best=hallDist
     }else{
     if(air.wet.value<.054||air.rain.value<.025||eye.y<-.19||eye.y>14.6||
        (air.sheltered&&eye.y>3.3&&air.heightAt(eye.x,eye.z)>eye.y+4)){
       weight.value=0;active=null;return
     }
     camera.getWorldDirection(direction)
     if(direction.y>Math.sin(camera.fov*Math.PI/360)+.12){weight.value=0;active=null;return}
     const floor=eye.y-1.613
     // Keep the projected plane consistent across kerbs, road markings
     // and storm drains. Crossing steps should not change it every frame.
     const terrace=ground.y>3
     const path=ground.y>-.18&&!terrace
     ground.y=(floor>(terrace?2.64:3.09)&&floor<(terrace?5.54:5.18))?3.801:
       (floor>(path?-.22:-.10)&&floor<(path?.64:.44))?-.018:-.44
     site=ground;best=eye.y-ground.y
     }
   }else for(const e of bounds){
     if(eye.y<e.y+.045||(!prime&&!volume.intersectsBox(e.box)))continue
     const d=e.box.distanceToPoint(eye)
     if(d<best&&d<e.range*(low?.64:1)){site=e;best=d}
   }
   if(!site){level.value=-99;weight.value=0;active=null;return}
   const full=world.quality==='full',limit=site===hall?6:site.range*(low?.64:1)
   weight.value=1-T.MathUtils.smoothstep(best,limit*.74,limit)
   const moved=last.distanceToSquared(eye)>.000086||rotation.angleTo(camera.quaternion)>.0035||Math.abs(camera.fov-zoom)>.05
   if(site===active&&!force&&Math.abs(level.value-site.y)<.01){
     if(!moved && now-tick<(site===bounds[0]?98:490))return
     if(now-tick<(world.efficient?105:low?65:full?13:pavement?37:23))return
   }
   const height=site.y
   camera.getWorldDirection(direction)
   cam.position.copy(eye);cam.position.y=2*height-eye.y
   direction.y*=-1
   cam.up.copy(unitUp).applyQuaternion(camera.quaternion)
   cam.up.y*=-1
   cam.lookAt(direction.add(cam.position))
   cam.near=camera.near;cam.far=camera.far
   cam.updateMatrixWorld()
   // Replace z with a plane equation. Resolve both WebGPU reverse depth
   // and the [-1,1] GL clip convention without assuming a fixed far plane.
   cam.projectionMatrix.copy(camera.projectionMatrix)
   const rev=camera.reversedDepth
   // The street is a mesh of slabs at slightly different elevations.
   // Clip past the highest paver or its underside occludes the reflection.
   plane.set(unitUp,-height+(site===hall?-.012:street?-.213:.006)).applyMatrix4(cam.matrixWorldInverse)
   clip.set(plane.normal.x,plane.normal.y,plane.normal.z,plane.constant)
   q.set(Math.sign(clip.x)||1,Math.sign(clip.y)||1,rev?0:1,1).applyMatrix4(camera.projectionMatrixInverse)
   const denominator=q.dot(clip)
   if(denominator<=.0001){level.value=-99;weight.value=0;active=null;return}
   clip.multiplyScalar((rev?-1:gpu?1:2)/denominator)
   const a=cam.projectionMatrix.elements
   const w=rev?1:gpu?0:-1
   a[2]=clip.x+w*a[3];a[6]=clip.y+w*a[7]
   a[10]=clip.z+w*a[11];a[14]=clip.w+w*a[15]
   cam.projectionMatrixInverse.copy(cam.projectionMatrix).invert()
   projection.value.multiplyMatrices(cam.projectionMatrix,cam.matrixWorldInverse)
   renderer.getDrawingBufferSize(size)
   const scale=pavement?Math.min(low?.273:full?.55:.38,(low?422:full?925:701)/Math.max(size.x,size.y)):
     Math.min(world.efficient?.31:low?.38:full?.82:.565,(world.efficient?336:low?484:full?1536:980)/Math.max(size.x,size.y))
   rt.setSize(Math.max(8,Math.round(size.x*scale)),Math.max(8,Math.round(size.y*scale)))
   if(street&&(street.width!==rt.width||street.height!==rt.height)){
     street.setSize(rt.width,rt.height)
     renderer.initRenderTarget(street)
   }
   const gain=weight.value
   const previous=renderer.getRenderTarget()
   const mrt=renderer.getMRT(),auto=renderer.autoClear
   try{
     // Prevent read/write feedback and omit small items behind solid walls.
     for(const o of scene.children)if(o.visible&&(o.userData.skipMirror||o.userData.roomOnly)){
       o.visible=false;hidden.push(o)
     }
     if(street)weight.value=0
     renderer.autoClear=true
     renderer.setMRT(null);renderer.setRenderTarget(rt)
     renderer.render(scene,cam)
     if(street)renderer.copyTextureToTexture(rt.texture,street.texture)
     shots++
   }finally{
     weight.value=gain
     for(const o of hidden)o.visible=true
     hidden.length=0
     renderer.setMRT(mrt);renderer.setRenderTarget(previous)
     renderer.autoClear=auto
   }
   active=site;tick=now;last.copy(eye);rotation.copy(camera.quaternion);zoom=camera.fov
   level.value=height
 }
 return {level,projection,weight,map:street?.texture??rt.texture,update,get shots(){return shots}}
}

const one=float(1)
const smooth=(a,b,x)=>smoothstep(a,b,x)
const fade=(a,b,x)=>one.sub(smooth(a,b,x))
export function water(maps,env){
 const m=new T.MeshBasicNodeMaterial({side:T.DoubleSide,fog:false})
 const p=positionWorld
 const xy=vec2(p.x,p.z.negate())
 const ray=cameraPosition.sub(p),dist=length(ray).max(.01),view=ray.div(dist)
 const lake=step(143,p.z),pool=step(0,p.z).sub(lake)
 const t=env.clock.mul(one.sub(pool.mul(.42)))
 const width=max(fwidth(xy).x,fwidth(xy).y)
 const bank=texture(maps.lake.banks,xy.sub(vec2(27,-237)).div(vec2(48,88))).r
 const v=xy.add(vec2(0,108.765)),spans=abs(abs(v).sub(4.98553))
 const edgePool=min(float(4.04654).sub(max(spans.x,spans.y)),length(v).sub(3.6035)).max(0)
 const edge=mix(mix(float(5.5).sub(abs(xy.y.sub(78))).max(0),edgePool,pool),one.sub(bank).mul(2.25),lake)
 const shore=fade(.025,float(1.54).sub(pool.mul(.77)),edge)
 const rim=fade(.015,float(.29).sub(pool.mul(.184)),edge)
 const drift=(x,y)=>vec2(x,y).mul(t).fract()
 const waves=uv=>texture(maps.lake.slopes,uv).mul(2).sub(1)
 const tide=waves(xy.mul(.0123).add(drift(-.003,.005))).xy
 const uv=xy.mul(float(.091).add(pool.mul(.041))).add(tide.mul(.013))
 const alt=vec2(dot(xy,vec2(.8,.6)),dot(xy,vec2(-.6,.8))).mul(.159).add(tide.yx.mul(vec2(.009,-.009)))
 const a=waves(uv.add(drift(.017,-.011))),b=waves(alt.add(drift(-.018,-.022)))
 const fine=waves(uv.add(alt).mul(2.4).add(drift(.02,.034))).zw
 const breeze=dot(tide,vec2(.39,.18)).add(1)
 let slope=a.xy.mul(.039).add(vec2(dot(b.xy,vec2(.8,-.6)),dot(b.xy,vec2(.6,.8))).mul(.026))
 slope=slope.add(fine.mul(fade(12,23,dist).mul(.012))).add(tide.mul(.003))
 slope=slope.mul(breeze).mul(one.sub(pool.mul(.713))).mul(one.sub(shore.mul(.56)))
 const wake=env.family.waves(p.xz,env.clock)
 slope=slope.mul(env.air.rain.mul(.451).add(1)).add(wake.xy).add(rainfallWaves(p.xz,env,dist))
 const n=normalize(vec3(slope.x,1,slope.y))
 const dir=reflect(view.negate(),n)
 const ideal=vec3(view.x.negate(),view.y,view.z.negate())
 const incidence=dot(n,view).saturate()
 // The wide summer day photograph shows suspended silt. Restrict the
 // opaque scatter to the lake. Keep edge glints, swan wakes and the hull.
 const summer=select(env.seasons.equal(1),1,.09)
 const silt=summer.mul(lake).mul(smooth(.51,.87,env.sunDir.y)).mul(smooth(.18,.81,env.air.cloud))
   .mul(one.sub(env.air.rain.mul(.36)).sub(env.air.haze.mul(.31))).mul(one.sub(env.air.snow))
 const f=float(.149).add(pool.mul(.079)).add(pow(one.sub(incidence),4.19).mul(.816))
   .mul(one.sub(shore.mul(.198)).sub(rim.mul(.162)))
 const mirror=env.mirror
 const sample=p.add(dir.sub(ideal).mul(dist.mul(.342).min(8.95)))
 const proj=mirror.projection.mul(vec4(sample,1))
 const uv1=proj.xy.div(max(proj.w,.001)).mul(vec2(.5,-.5)).add(.5)
 const margin=min(uv1,one.sub(uv1))
 const ok=smooth(.001,.033,min(margin.x,margin.y)).mul(step(.01,proj.w)).mul(fade(.008,.081,abs(mirror.level.sub(p.y)))).mul(mirror.weight)
 const real=texture(mirror.map,uv1.clamp(0,1)).rgb
 const panorama=texture(maps.sky,equirectUV(vec3(dir.x,max(.02,dir.y),dir.z)).mul(vec2(1,2)).sub(vec2(0,1))).rgb
 const haze=mix(vec3(.061,.099,.084).mul(env.outdoor),env.horizon.mul(.736),smooth(-.02,.096,dir.y))
 const fallback=mix(haze,panorama.mul(env.outdoor).min(vec3(3)),smooth(.079,.42,dir.y))
 const scene=mix(fallback,real,ok)
 const boat=xy.sub(vec2(39.823,-193.391))
 const hull=abs(vec2(dot(boat,vec2(-.852629,-.522516)),dot(boat,vec2(.522516,-.852629))).add(slope.mul(.086)))
 const contact=fade(.001,.163,max(hull.x.sub(.401).add(hull.y.mul(.267).pow(2)),hull.y.sub(1.966)))
 const light=one.sub(rim.mul(.3)).add(a.z.mul(.038)).add(b.w.mul(.026))
 const depth=mix(vec3(.031,.083,.072),vec3(.102,.156,.098),shore.mul(a.z.mul(.13).add(.79)))
 const bed=mix(depth,vec3(.024,.063,.051).mul(mix(.38,1,smooth(.01,1.32,edge))),pool)
   .mul(light).mul(env.outdoor.mul(.84).add(.16))
 const glimmer=pow(max(dot(dir,env.sunDir),0),214).mul(env.outdoor).mul(1.42).mul(one.sub(env.air.cloud))
 const diffusion=mix(vec3(.437,.451,.316),vec3(.374,.424,.292),shore)
    .mul(a.z.mul(.053).add(b.w.mul(.026)).add(1))
 const submerged=mix(bed,diffusion,silt)
 const skim=smooth(.021,.105,view.y).mul(one.sub(max(contact,wake.z).mul(.88)))
 const reflection=f.mul(one.sub(silt.mul(.819).mul(skim)))
 const tint=mix(submerged,scene.mul(vec3(.83,.902,.862)),reflection).add(glimmer.mul(env.warmth))
    .mul(one.sub(contact.mul(.68))).mul(one.sub(wake.z.mul(.53)))
 m.colorNode=mix(tint,env.horizon,max(smooth(87,390,dist).mul(.76),env.air.haze.mul(smooth(3,78,dist))))
 return m
}
