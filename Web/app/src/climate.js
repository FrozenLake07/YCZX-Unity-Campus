import { requestBytes } from './network.js'
import * as T from 'three/webgpu'
import { uniform, texture, vec2, vec3, vec4, float, mix, smoothstep, abs, max, min, step,
         dot, sin, cos, positionWorld, normalWorldGeometry, cameraPosition, normalize, reflect,
         fract, length, select, If, Fn } from 'three/tsl'
import {unpack} from '../../webdata/decode.mjs'

export const skies=['晴','多云','薄雾','雨','雪']
const modes=[
 // diffuse cloud, haze, rain, snow, wetness
 [0,0,0,0,0],[.711,.073,0,0,0],[.82,1,0,0,.048],
 [1,.34,1,0,1],[.935,.52,0,1,.21]
]
const zero=float(0),one=float(1)
const coast=(a,b,t)=>one.sub(smoothstep(a,b,t))
const between=(v,a,b)=>v.greaterThanEqual(a).and(v.lessThanEqual(b))
const roofCoord=p=>p.xz.mul(vec2(1/512,-1/512)).add(vec2(.5,.59375))
const surfaceHeight=t=>t.mul(63.75).sub(8)

export async function shelterAtlas(){
 const pixels=await unpack(await requestBytes('art/shelter.bin'))
 if(pixels.length!==2048*2048*4)throw Error('屋檐数据大小异常')
 const field=new T.DataTexture(pixels,2048,2048,T.RGBAFormat)
 field.minFilter=field.magFilter=T.NearestFilter
 field.name='屋顶、雨棚及夜灯'
 field.generateMipmaps=false
 field.needsUpdate=true
 return field
}

export function climate(field){
 const params=modes[0].map(()=>uniform(0))
 const [cloud,haze,rain,snow,wet]=params
 let target=0,started=false
 let sheltered=false,shelter=0
 const pixels=field.image.data
 function heightAt(x,z,edge=false){
   const u=Math.floor(1024+4*x),v=Math.floor(1216-4*z)
   if(u<0||u>2047||v<0||v>2047)return -8
   return .25*pixels[4*(u+2048*v)+(edge?1:0)]-8
 }
 function selectSky(mode,instant=false){
   if(!Number.isInteger(mode)||mode<0||mode>=modes.length)mode=0
   target=mode
   if(!started||instant)for(let i=0;i<params.length;i++)params[i].value=modes[mode][i]
   started=true
 }
 function stepAir(dt,p){
   const state=modes[target]
   for(let i=0;i<params.length;i++){
     const f=params[i], delta=state[i]-f.value
     // Specular patches drain a little more slowly than the falling drops.
     const rate=i===4&&delta<0?1.24:i===3?1.86:i===2?3.53:2.24
     f.value=Math.abs(delta)<.0008?state[i]:f.value+delta*(1-Math.exp(-rate*dt))
   }
   sheltered=heightAt(p.x,p.z)>p.y+.21
   shelter+=((sheltered?1:0)-shelter)*(1-Math.exp(-5.42*dt))
 }
 return {cloud,haze,rain,snow,wet,field,selectSky,step:stepAir,heightAt,
   get sheltered(){return sheltered},get shelter(){return shelter},
   get mode(){return target}}
}

// The fall point has a deterministic world-space seed. Give each impact
// its own age and radius, and only evaluate the wave train close to camera.
function impact(q,clock,pace){
 const cell=q.floor()
 const seed=fract(vec3(cell.x,cell.y,cell.x).mul(vec3(.1031,.103,.0973)))
 const fold=seed.add(dot(seed,seed.yzx.add(33.33)))
 const random=fract(fold.xxy.add(fold.yxx).mul(fold.zyz))
 const local=fract(q).sub(random.xy.mul(.32).add(.34))
 const t=fract(clock.mul(pace).add(random.z))
 const d=length(local).max(.0001)
 const edge=d.sub(t.mul(.298).add(.006))
 const wave=cos(edge.mul(147)).mul(coast(.001,.067,abs(edge))).mul(coast(.04,.86,t))
 return local.div(d).mul(wave)
}
export function rainfallWaves(xz,env,distance){
 const {rain}=env.air
 return Fn(()=>{
   const n=vec2(0).toVar()
   If(rain.greaterThan(.001).and(distance.lessThan(19)),()=>{
     const w1=impact(xz.mul(2.7),env.clock,1.57)
     const w2=impact(xz.mul(3.65).add(vec2(.213,.58)),env.clock,1.82)
     n.assign(w1.add(w2.mul(.69)).mul(.068).mul(rain).mul(coast(5,19,distance)))
   })
   return n
 })()
}

// Horizontal surfaces use their own physical height. An awning can be
// wet on top and keep a dry pavement, both at the same XZ coordinates.
export function exposure(air,p=positionWorld){
 const sample=texture(air.field,roofCoord(p)).level(0)
 const h=surfaceHeight(sample.r)
 const outside=smoothstep(-.40,-.06,p.y.sub(h))
 const packed=sample.a.mul(255).round().div(16)
 const ground=fract(packed).mul(16/15),terrace=packed.floor().div(15)
 const drift=mix(ground,terrace,smoothstep(1.44,2.53,p.y))
 const sky=mix(drift,outside,smoothstep(4.62,6.2,p.y))
 return {outside,sky,height:h,lamps:sample.b}
}

export function surfaceWeather({env,maps,tag,base,sky,roughness,grit,leaf}){
 const {air}=env, p=positionWorld, n=normalWorldGeometry
 const facing=dot(n,vec3(0,1,0))
 const skyHit=exposure(air)
 const horizontal=smoothstep(.61,.94,facing)
 const street=tag.equal(2).or(tag.equal(211))
 const meadow=tag.equal(1).or(between(tag,12,14))
 const walk=street.or(tag.equal(3)).or(tag.equal(16)).or(between(tag,20,29))
    .or(between(tag,229,231)).or(tag.equal(176)).or(tag.equal(210))
 const hard=select(walk,1,0)
 const dryIndoors=skyHit.outside.mul(smoothstep(.013,.55,sky))
 const wet=air.wet.mul(dryIndoors).mul(horizontal).mul(mix(.293,1,skyHit.sky))
 const snow=air.snow.mul(smoothstep(.31,.93,facing))
 const viewDir=cameraPosition.sub(p),d=length(viewDir).max(.012)
 const eye=viewDir.div(d)
 if(env.efficient){
   // The compact pass reads the same roof mask. Approximate the sky reflection
   // without a separate mirrored street camera or its per-pixel ripple taps.
   const cover=snow.mul(dryIndoors).mul(select(leaf,.51,select(street,.24,select(walk,.48,.8))))
   const wetness=wet.mul(hard)
   const paint=mix(base.mul(one.sub(wet.mul(select(street,.27,.16)))),vec3(.71,.8,.86).mul(grit.add(.99)),cover)
   const glint=one.sub(abs(dot(eye,normalWorldGeometry)).saturate()).pow(3)
   return {base:paint,roughness:mix(roughness,float(.29),wetness),radiance:env.horizon.mul(glint).mul(wetness).mul(.16)}
 }
 const grain=texture(maps.bank,p.xz.mul(.112)).depth(0).g
 const speckle=texture(maps.bank,p.xz.mul(.692).add(.315)).depth(0).r
 const variation=grain.mul(2.22).add(grit.mul(.54)).add(speckle.sub(.167).mul(.86))
 // Do not mirror the entire asphalt slab. Rain sits in the low spots.
 const patch=smoothstep(.287,.52,variation)
 const wetFloor=wet.mul(hard)
 const pooled=wetFloor.mul(patch.mul(.613).add(.349))
 const dark=one.sub(wet.mul(select(walk,select(street,.283,.224),.1)))
 const open=skyHit.sky.mul(.823).add(skyHit.outside.mul(.177))
 const drift=smoothstep(.316,.973,open.add(variation.sub(.38).mul(.342)))
 const wind=select(leaf,skyHit.outside,drift.mul(smoothstep(.02,.37,sky)).mul(.967).add(skyHit.outside.mul(.033)))
 const snowCover=snow.mul(wind).mul(select(meadow,.843,select(leaf,.502,select(walk,select(street,.223,.464),.815))))
 const accumulation=smoothstep(.052,.979,snowCover.mul(variation.mul(1.24).add(.634)).add(grit.mul(.063)))
   .mul(snowCover.min(1).mul(2.965).saturate())
 const snowColour=vec3(.711,.805,.865).mul(grain.mul(.413).add(speckle.mul(.173)).add(.857))
 const paint=mix(base.mul(dark),snowColour,accumulation)
 const gloss=mix(mix(roughness,select(street,.315,.202),pooled),.81,accumulation)
 const shine=Fn(()=>{
   const power=vec3(0).toVar()
   // Inlaid terrazzo is dry here. A small, filtered reflection records
   // the current wall and door only while looking down into this room.
   const planeMirror=env.pavement
   const polished=tag.equal(16).or(tag.equal(210)).and(facing.greaterThan(.98))
      .and(p.x.greaterThan(-13.727)).and(p.x.lessThan(32.974))
      .and(p.z.greaterThan(42.5)).and(p.z.lessThan(54.109))
      .and(abs(p.y.sub(3.804)).lessThan(.002))
   If(polished.and(planeMirror.weight.greaterThan(.001)).and(abs(planeMirror.level.sub(3.804)).lessThan(.012)),()=>{
     const plane=planeMirror.projection.mul(vec4(p,1))
     const uv=plane.xy.div(max(plane.w,.005)).mul(vec2(.5,-.5)).add(.5)
     const margin=min(uv,one.sub(uv))
     const hit=smoothstep(.009,.108,min(margin.x,margin.y)).mul(step(.02,plane.w))
       .mul(planeMirror.weight).mul(coast(5.5,11,d))
     const spread=vec2(.00128,.00228).mul(eye.y.mul(-.66).add(1.26))
     const origin=uv.add(vec2(grit,variation.sub(.47)).mul(spread).mul(.826))
     const tap=off=>texture(planeMirror.map,origin.add(spread.mul(vec2(...off))).clamp(0,1)).level(0).rgb
     const reflected=tap([0,0]).mul(.36).add(
       tap([-.87,.32]).add(tap([.87,-.32])).add(tap([.32,.87])).add(tap([-.32,-.87])).mul(.16))
     const rho=one.sub(eye.y.saturate()).pow(3).mul(.462).add(.032)
     power.assign(reflected.clamp(0,2.4).mul(hit.mul(rho)))
   }).ElseIf(pooled.greaterThan(.001),()=>{
     const micro=rainfallWaves(p.xz,env,d)
     const normal=normalize(vec3(micro.x,1,micro.y).add(vec3(grit,0,variation.sub(.41)).mul(.069)))
     const incidence=dot(normal,eye).abs().saturate()
     const f=one.sub(incidence).pow(3.22).mul(.521).add(.073)
     const distanceFade=one.sub(smoothstep(21,95,d).mul(.435))
     const glass=env.pavement
     const ray=reflect(eye.negate(),normal)
     const ideal=vec3(eye.x.negate(),eye.y,eye.z.negate())
     const offset=glass.level.sub(p.y)
     const q=p.add(vec3(0,offset.mul(2),0)).add(ray.sub(ideal).mul(d.mul(.626).min(7.91)))
     const plane=glass.projection.mul(vec4(q,1))
     const uv=plane.xy.div(max(plane.w,.005)).mul(vec2(.5,-.5)).add(.5)
     const margin=min(uv,one.sub(uv))
     const hit=smoothstep(.006,.11,min(margin.x,margin.y)).mul(step(.02,plane.w))
       .mul(coast(.123,.663,abs(offset))).mul(glass.weight)
     const sample=texture(glass.map,uv.clamp(0,1)).level(0).rgb
     const broad=env.horizon.mul(.312).mul(eye.y.mul(.447).add(.568))
     const reflection=mix(broad,sample.mul(.748).add(broad.mul(.16)),hit)
     const lit=skyHit.lamps.mul(env.artificial).mul(coast(.16,.65,env.outdoor))
     power.assign(reflection.add(vec3(1,.72,.421).mul(lit.mul(.39)))
       .mul(f).mul(distanceFade).mul(pooled).mul(sky.mul(.625).add(.375)))
   })
   return power
 })()
 return {base:paint,roughness:gloss,radiance:shine}
}

export function screenRoof(p,air){
 const tex=texture(air.field,roofCoord(p)).level(0)
 return surfaceHeight(tex.g)
}
