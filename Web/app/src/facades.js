// Unity meters (X up to the east, Y height, Z north). A pane selects
// a region, and the eye only steers the ray within that region.
import * as T from 'three/webgpu'
import { Fn, If, vec2, vec3, vec4, float, int, abs, min, max, mix, sin, dot, step,
  length, smoothstep, select, reflect, texture, equirectUV, normalize,
  log2, exp2, cameraPosition, positionWorld, normalWorldGeometry, attribute } from 'three/tsl'

const one=float(1)
const flip=vec3(1,1,-1)
const span=(v,a,b)=>v.greaterThan(a).and(v.lessThan(b))
const project=(r,p,center,lo,hi)=>{
 const safe=mix(min(r,vec3(-.0002)),max(r,vec3(.0002)),step(vec3(0),r))
 const limits=max(lo.sub(p).div(safe),hi.sub(p).div(safe))
 const hit=mix(vec3(140),limits,step(vec3(1.5),limits))
 const d=p.add(r.mul(min(min(hit.x,hit.z),hit.y))).sub(center)
 return d.div(length(d).max(.001))
}
function coatedMirror(maps,env,p,n,ray,dist){
 const incidence=abs(dot(n,normalize(cameraPosition.sub(positionWorld).mul(flip)))).saturate()
 const side=projection=>projection.x.mul(n.z).negate().add(projection.z.mul(n.x))
 const u=side(p)
 const bow=sin(vec2(u.mul(3.72).add(p.y.mul(.23)),p.y.mul(2.96).add(u.mul(.46))))
   .mul(one.sub(smoothstep(35,88,dist))).mul(.0034).mul(one.sub(abs(n.y)))
 const wave=vec3(n.z.negate().mul(bow.x),bow.y,n.x.mul(bow.x))
 const r=reflect(ray,normalize(n.add(wave)))
 const x=p.x,y=p.y,z=p.z
 const lake=n.x.lessThan(-.97).and(abs(n.z).lessThan(.08)).and(span(y,4.27,15.55))
   .and(abs(x.add(y.sub(4.293).mul(.129)).sub(78.36168)).lessThan(.026))
   .and(abs(z.add(192)).lessThan(18.468))
 const day=smoothstep(.19,.77,env.outdoor)
 const vapour=env.air.cloud
 const skyDir=normalize(vec3(r.x,abs(r.y).max(.022),r.z.negate()))
 const sky=texture(maps.sky,equirectUV(skyDir).mul(vec2(1,2)).sub(vec2(0,1))).level(0).rgb.mul(env.outdoor).min(vec3(2.84))
 const litSky=mix(mix(env.horizon.mul(env.outdoor),sky,smoothstep(-.07,.39,abs(r.y))),env.horizon.mul(env.outdoor),vapour.mul(.56))
 const lower=mix(vec3(.086,.118,.105),vec3(.29,.327,.35),env.air.snow).mul(env.outdoor)
 const groundSky=mix(lower,litSky,smoothstep(-.137,.104,r.y))
 const panorama=(d,i,lod)=>texture(maps.glass,equirectUV(d)).depth(int(i)).level(lod)
 const baseMip=maps.glass.image.width>300?1:2
 const field=Fn(()=>{
   const zone=float(-1).toVar()
   const center=vec3(0,6,0).toVar()
   const lo=vec3(-60,-.4,-42).toVar(),hi=vec3(60,42,-6).toVar()
   const outside=float(.31).toVar()
   const probe=vec4(0).toVar(),weight=float(0).toVar()
   If(lake,()=>{
     // The inclined west-facing curtain wall is opposite the pond. Blend
     // neighbouring capture stations continuously along its entire length.
     outside.assign(1)
     const west=x.sub(25).div(max(.001,r.x.negate()))
     const sideHit=select(r.z.lessThan(0),z.add(239),float(-145).sub(z)).div(max(.001,abs(r.z)))
     const water=y.add(.322).div(max(.001,r.y.negate()))
     const hit=p.add(r.mul(min(min(west,sideHit),water)))
     const s=z.add(204.3).div(12.3).clamp(0,2)
     const first=s.floor().min(1)
     const mip=log2(dist.mul(.034).max(1)).sub(baseMip).add(env.air.wet.mul(.36)).clamp(0,2.3)
     const at=i=>panorama(normalize(hit.sub(vec3(73,8.75,i.mul(12.3).sub(204.3)))),i.add(11),mip)
     probe.assign(mix(at(first),at(first.add(1)),smoothstep(.12,.88,s.sub(first))))
     weight.assign(one.sub(smoothstep(114,167,dist)))
   }).Else(()=>{
     If(abs(x).lessThan(63).and(span(z,3.8,40)),()=>{
       center.z.assign(21)
       lo.z.assign(6);hi.z.assign(36)
       If(x.lessThan(-19.86),()=>{
         zone.assign(0);center.x.assign(-35);lo.x.assign(-55);hi.x.assign(-20)
       }).ElseIf(x.lessThan(16.86),()=>{
         zone.assign(1);center.x.assign(-2);lo.x.assign(-20);hi.x.assign(17)
       }).Else(()=>{
         zone.assign(2);center.x.assign(35);lo.x.assign(17);hi.x.assign(61)
       })
     }).ElseIf(abs(x).lessThan(63).and(span(z,-44,-3.6)),()=>{
       zone.assign(select(x.lessThan(0),3,4))
       center.assign(vec3(select(x.lessThan(0),-28,27),6,-23))
     }).ElseIf(abs(x).lessThan(73).and(span(z,-130,-54)),()=>{
       zone.assign(5);center.assign(vec3(0,6,-85))
       lo.assign(vec3(-34,-.4,-164));hi.assign(vec3(53,50,-60))
     }).ElseIf(abs(x).lessThan(64).and(span(z,44,50)),()=>{
       zone.assign(6);center.assign(vec3(0,6,57))
       lo.assign(vec3(-71,-.4,48));hi.assign(vec3(74,42,71))
     }).ElseIf(span(x,-168,-125).and(abs(z.add(154)).lessThan(21)),()=>{
       zone.assign(7);center.assign(vec3(-145,4,-154))
       lo.assign(vec3(-180,-.4,-180));hi.assign(vec3(-117,42,-127))
     })
     If(zone.greaterThan(-.5),()=>{
       outside.assign(smoothstep(-.15,1.5,dot(center.sub(p),n)))
       const mip=log2(dist.mul(.25).max(1)).sub(.34+baseMip).add(env.air.wet.mul(.31)).clamp(0,3.65)
       probe.assign(panorama(project(r,p,center,lo,hi),zone,mip))
       weight.assign(one.sub(smoothstep(92,132,dist)).mul(outside))
     })
   })
   const skyRem=one.sub(probe.a)
   const staticLight=probe.rgb.mul(mix(vec3(.095,.133,.168),mix(vec3(1),env.warmth,.278),day))
   const scene=mix(staticLight,staticLight.mul(.76).add(probe.a.mul(.033)),vapour)
   const pano=scene.add(litSky.mul(skyRem))
   return vec4(mix(groundSky,pano,weight.mul(one.sub(env.air.haze.mul(.61)))),outside)
 })()
 const row=z.sub(select(z.greaterThan(21),42,0))
 const pane=abs(x).lessThan(53).and(abs(n.z).greaterThan(.98)).and(row.mul(n.z).greaterThan(0))
  .and(min(abs(abs(row).sub(2.546)),abs(abs(row).sub(5.962))).lessThan(.024))
 const front=max(field.w,select(pane,1,0)).mul(smoothstep(.6,2.8,dist).mul(.69).add(.31))
 const film=select(lake,front,0)
 const grazing=one.sub(incidence)
 const spec=mix(mix(mix(.069,.134,front),day.mul(.112).add(.344),film),.941,grazing.pow(4.42))
 const stop=mix(.103,.54,front).mul(grazing.mul(.31).add(1)).add(env.air.wet.mul(.024))
  .add(film.mul(day.mul(1.58).add(.51)))
  .add(select(pane,day.mul(smoothstep(1.2,8,dist)).mul(1.41),0))
 const alpha=one.sub(one.sub(spec).mul(exp2(stop.negate()))).clamp(.065,.977)
 const tint=attribute('pigment','vec4').rgb
 const shine=field.rgb.mul(mix(vec3(.94,.991,.99),tint,.12)).mul(spec)
 const scatter=vec3(.009,.016,.016).mul(grazing.add(.62)).mul(env.outdoor).add(film.mul(vec3(.004,.008,.012)))
 return vec4(shine.add(scatter).div(alpha),alpha)
}
export function glazing(maps,env){
 const mat=new T.MeshBasicNodeMaterial({transparent:true,depthWrite:false,side:T.DoubleSide})
 mat.forceSinglePass=true
 const p=positionWorld.mul(flip),d=cameraPosition.sub(positionWorld).mul(flip)
 const v=normalize(d),normal=normalWorldGeometry.mul(flip)
 const n=select(dot(normal,v).lessThan(0),normal.negate(),normal)
 const colour=coatedMirror(maps,env,p,n,v.negate(),length(d))
 mat.colorNode=colour.rgb
 mat.opacityNode=colour.a
 return mat
}
