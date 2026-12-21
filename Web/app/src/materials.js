import { silhouette,branches,leafCover,inAvenue } from './boulevard.js'
import { flowerMaterial } from './flowers.js'
import {flowers,transitionMask} from './transition.js'
import { glazing } from './facades.js'
import { finishBlade } from '../../perf/lod/blade_finish.mjs'
import {surfaceWeather, exposure} from './climate.js'
import { feather } from './swans.js'
import { water } from './lake.js'
import { finish,isTerrazzo } from '../../perf/interior_review/candidate.mjs'
import { frontage } from '../../perf/frontage_review/frontage.mjs'
import { indoor } from './indirect.js'
import { groundLighting } from '../../webbake/ground.mjs'
import * as T from 'three/webgpu'
import { attribute, uniform, texture, texture3D, int, float, vec2, vec3, clamp, smoothstep,
         step, select, sin, pow, cos, normalize, dot, min, max, reflect, abs, mix, fract,
         equirectUV, positionWorld, cameraPosition, normalWorld, normalWorldGeometry,
         fwidth, bumpMap, positionLocal, positionGeometry } from 'three/tsl'

const face=attribute('survey','vec4')
const tag=face.w.round()
const pigment=attribute('pigment','vec4').rgb.pow(2.2)
const tex=face.xy
const p=positionWorld
const up=normalWorldGeometry
const view=normalize(cameraPosition.sub(p))
const fresnel=float(1).sub(abs(dot(view,up)).saturate()).pow(3)
const pos=vec3(p.x,p.z.negate(),p.y)
const surface=vec3(up.x,up.z.negate(),up.y)
const between=(x,a,b)=>x.greaterThanEqual(a).and(x.lessThanEqual(b))
const combine=!__QA__||!location.search.includes('variants=1')
const match=(...ids)=>ids.map(i=>tag.equal(i)).reduce((a,b)=>a.or(b))

function daylight(maps){
 const outside=pos.add(surface.mul(.63)).add(vec3(174,307,2)).div(vec3(464,464,34))
 const room=pos.add(surface.mul(.226)).add(vec3(68,64,1)).div(vec3(136,120,26))
 const margin=vec3(68,60,13).sub(abs(pos.sub(vec3(0,-4,12))))
 const inside=min(margin.x,min(margin.y,margin.z)).mul(.68).saturate()
 return mix(texture3D(maps.broad,outside).rg, texture3D(maps.inner,room).rg,inside)
}
function joint(metres,pitch,thick){
 const x=metres.div(pitch)
 const border=abs(fract(x.add(.5)).sub(.5)).mul(pitch)
 const d=max(fwidth(metres).mul(.59),vec2(.00012))
 const shadow=vec2(1).sub(smoothstep(thick.sub(d),thick.add(d),border))
 return max(shadow.x,shadow.y)
}
function architecture(maps,env,d){
 const material=new T.MeshStandardNodeMaterial({side:T.DoubleSide})
 const stack=face.z.round()
 const meadow=stack.equal(8)
 const sway=sin(dot(tex,vec2(3.43,1.216))).mul(sin(dot(tex,vec2(-.824,2.67))))
 const cover=texture(maps.bank,select(meadow,tex.add(sway.mul(vec2(.033,.036))),tex)).depth(int(stack)).rgb
 const grit=cover.g.sub(.172)
 const baked=daylight(maps)

 const metal=match(8,180,202,222,228)
 const floor=match(16).and(abs(up.y).greaterThan(.9)).and(isTerrazzo(tag).not())
 const resin=match(17,243,244)
 const bricks=match(19,37)
 const glass=match(6,31)
 const lamp=match(7,181)
 const leaf=match(10,12,34,183,185,187,192,194,195,197,198,200,208)
 const contact=groundLighting(maps.ground,baked.x,select(leaf.or(lamp).or(glass).or(match(30)),0,1),true)
 const sky=contact.sky
 let base=pigment.mul(float(1).add(grit.mul(.44)))
 base=select(between(stack,1,6),cover.mul(select(between(tag,27,28),1.74,1)),base)
 base=select(stack.equal(7),mix(cover.mul(vec3(.715,.715,.79)),vec3(.111,.11,.123),.764),base)
 // Match the two scales of the desktop grass photographs. Use a second
 // grain direction to break repetition on slopes and beside the pond.
 const mottled=texture(maps.bank,tex.mul(vec2(.14326,-.16549)).add(.201)).depth(8).rgb
 const grassUV=vec2(dot(tex,vec2(.797,-.604)),dot(tex,vec2(.604,.797))).add(sway.mul(.021))
 const fleck=texture(maps.bank,grassUV).depth(17).g
 const dry=mottled.r.sub(.202).mul(1.66).clamp(-.186,.205)
 const speckle=fleck.mul(2.064).add(.447).clamp(.574,1.58).mul(sway.mul(.069).add(1))
 const tint=mottled.g.sub(.21).mul(2.46).clamp(-.29,.29)
 const blades=cover.mul(vec3(.95,1.04,1.008).sub(tint.mul(vec3(.55,.3,.22))))
   .mul(vec3(.821,.723,.856)).mul(speckle).mul(vec3(dry.add(1),dry.mul(-.42).add(1),1))
 base=select(meadow,mix(blades,pigment.mul(.69),.173),base)
 base=select(stack.equal(9),pigment.mul(cover.g.mul(2.19).add(.857)),base)
 base=select(stack.equal(18),mix(pigment,cover,.62),base)
 const algae=mix(vec3(.73,.882,.618),vec3(1),smoothstep(-.32,.31,p.y))
 base=select(stack.equal(19),pigment.mul(cover.mul(3.74).min(vec3(1.58)).add(.268)).mul(algae),base)
 base=select(stack.equal(20),pigment.mul(cover.g.mul(4.13).min(.92).add(.61)),base)
 base=select(stack.equal(21),pigment.mul(cover.r.mul(3.12).add(.749)),base)
 const oak=cover.mul(vec3(2.797,4.78,10.274)).clamp(.181,2.317)
 const veneer=between(tag,245,252).and(tag.notEqual(248))
 const colour=select(match(249),vec3(.747,.84,.83),select(match(252),vec3(.855,.827,.861),select(tag.lessThanEqual(247),vec3(.966,1.032,1.188),vec3(1))))
 const grain=select(match(247),.949,select(match(249),.548,.724))
 const wood=select(veneer,pigment.mul(mix(vec3(1),oak,grain)).mul(colour),pigment.mul(cover.r.sub(.35).mul(.66).add(1)))
 base=select(stack.equal(10),wood,base)
 base=select(stack.equal(11),pigment.mul(cover.g.mul(2.3).add(.71)),base)
 base=select(stack.equal(12),mix(pigment,cover,.58),base)
 const wallJoint=joint(tex.div(.62),vec2(.161,.071),vec2(.0016,.0015))
 const floorJoint=joint(tex.div(.62),vec2(.6),vec2(.00118))
 base=base.mul(select(bricks,float(1).sub(wallJoint.mul(.32)),select(floor,float(1).sub(floorJoint.mul(.51)),1)))
 if(combine&&!d.gallery||d.print){
   const mark=maps.print.sample(tex)
   base=select(between(tag,204,207).or(between(tag,216,218)),mark.rgb,base)
 }
 if(d.gallery)base=select(match(191),maps.gallery.sample(tex).rgb,base)
 if(combine&&!d.gallery||d.badge)base=select(match(190),texture(maps.badge,tex).rgb,base)
 const front=env.efficient?{base,roughness:float(-1),normalNode:null}:frontage({maps,tag,pigment,base,cover,roughness:float(-1)})
 const finer=env.efficient?{base:front.base,roughness:float(0),extra:vec3(0)}:finish({tag,base:front.base,maps,env})
 base=finer.base
 const autumnCherry=match(198,200).and(env.seasons.equal(2))
 base=select(autumnCherry,mix(base,vec3(.534,.165,.027),.62),base)
 const decorated=base.mul(mix(vec3(1),vec3(1.12,.96,.94),select(leaf,step(1.5,env.seasons).mul(.63),0)))
 const weather=mix(decorated,vec3(.187,.149,.089),select(match(1,13,14,12),step(2.5,env.seasons).mul(.28),0))
 const sheen=select(metal,.31,select(glass,.165,select(resin,select(match(243),.285,.374),select(veneer,.372,select(floor,.315,.755)))))
 const local=indoor(maps,env,weather)
 const ao=contact.ao.mul(local.contact)
 const brushed=texture(maps.bank,tex.mul(vec2(1.498,2.36))).depth(int(16)).r.sub(.221)
 const pores=texture(maps.bank,tex).depth(int(15)).r.sub(.232)
 const polish=select(resin,brushed.mul(.166),select(veneer,pores.mul(.267),grit.mul(.42)))
 const microsurface=clamp(select(front.roughness.lessThan(0),sheen.add(polish).add(finer.roughness),front.roughness),.105,.95)
 const outdoors=surfaceWeather({maps,env,tag,base:weather,sky,roughness:microsurface,grit,leaf})
 material.colorNode=outdoors.base.mul(ao).mul(local.tint)
 material.roughnessNode=outdoors.roughness
 material.normalNode=front.normalNode
 material.metalnessNode=select(metal,.32,select(glass,.41,0))
 const dim=sky.mul(.98).add(.136).clamp(.19,1)
 material.aoNode=dim
 const bounce=baked.g.mul(.41).add(float(1).sub(sky).mul(.205))
 const back=select(leaf,max(float(0),up.y.negate()).mul(.31).add(.11),0)
 const night=float(1).sub(smoothstep(.13,.69,env.sunDir.y))
 const fixture=select(p.y.lessThan(0),1.48,select(p.y.lessThan(.76),1.94,select(p.y.lessThan(4.1),2.69,3.21)))
 const fascia=vec3(1,.49,.134).mul(fixture).mul(night).add(vec3(.055,.05,.04))
 const roomLamp=base.mul(vec3(1.75,1.69,1.52)).mul(env.artificial)
 const lit=select(lamp,select(match(181),fascia,roomLamp),vec3(0))
 const light=base.mul(local.tint).mul(bounce.mul(env.artificial).add(back)).mul(vec3(1,.965,.86))
 material.emissiveNode=lit.add(outdoors.radiance).add(light.add(local.radiance).add(finer.extra).mul(ao)).add(select(glass,env.horizon.mul(fresnel.mul(.27).add(.036)),vec3(0)))
 return material
}

function leafTint(paint,env,evergreen){
 const ochre=vec3(.58,.231,.039).mul(paint.g.mul(5.3).add(.17))
 const alt=vec3(.41,.076,.029).mul(paint.g.mul(4.9).add(.14))
 const spot=sin(p.x.mul(.69).add(p.z.mul(.393))).mul(.26).add(.46)
 const autumn=mix(ochre,alt,spot)
 const spring=paint.mul(vec3(1.016,.928,.992)).add(vec3(.003,.006,.005))
 const late=mix(paint.mul(vec3(.82,1.02,.883)),autumn,select(evergreen,.075,.705))
 const dormant=mix(paint,vec3(.183,.154,.109),select(evergreen,.27,.755))
 return select(env.seasons.lessThan(.5),spring,select(env.seasons.lessThan(1.5),paint,select(env.seasons.lessThan(2.5),late,dormant)))
}
function planting(maps,env,d){
 const m=new T.MeshLambertNodeMaterial({side:T.DoubleSide})
 const cards=d.layer===5||d.layer===6
 let b=pigment,leaves=tag.equal(3),evergreen=tag.equal(2),alpha=float(1)
 if(cards){
   const top=d.kind==='crowns'
   const atlas=texture(top?maps.top:maps.atlas,tex)
   const trunk=tag.greaterThanEqual(32)
   const crown=atlas.rgb.mul(pigment)
   b=select(trunk,pigment,crown)
   leaves=trunk.not().and(atlas.g.greaterThan(atlas.r.mul(.982)))
   evergreen=match(2,5,8,9)
   alpha=select(trunk,1,atlas.a)
 }else if(d.layer===27){
   const img=texture(maps['leaf'+d.slot],tex)
   const bark=texture(maps.bark,tex)
   leaves=tag.greaterThanEqual(5)
   evergreen=float(d.slot).greaterThan(.5)
   b=select(leaves,img.rgb,bark.rgb).mul(pigment)
   alpha=select(leaves,img.a,1)
 }else if(d.layer===26){
   b=branches(maps.bark,pigment,tex,tag)
   evergreen=float(d.slot).equal(2)
 }else{
   leaves=float(1).equal(1)
 }
 if(d.layer===28){
   // The same visitor position must be used in the beauty, reflection
   // and shadow passes. Sink the tips gently before the radius cutoff.
   const fade=smoothstep(env.turf.w.mul(.65),env.turf.w.sub(.42),positionLocal.sub(env.turf.xyz).length())
   m.positionNode=positionLocal.sub(vec3(0,positionGeometry.y.mul(1.47).add(.044).mul(fade),0))
 }
 // Keep the vertex varying independent of the two per-fragment bark reads.
 const foliage=leafTint(d.layer===26?pigment:b,env,evergreen)
 b=select(leaves,d.layer===26?leafCover(foliage,env,d.slot):foliage,b)
 if(cards)b=b.mul(1.09).add(b.sqrt().mul(.07))
 if(d.layer===26){
   silhouette(m)
   b=finishBlade(m,d.slot,face,b)
   // Preserve fractional coverage of a leaf vein across the four samples.
   // A binary alpha test makes a remote branch blink when a pixel moves.
   if(env.coverage){m.alphaTest=.07;m.alphaToCoverage=true}
 }
 if(cards||d.layer===27){
   m.opacityNode=alpha
   m.alphaTest=cards?.31:.36
   if(env.coverage){
     const which=__QA__?new URLSearchParams(location.search).get('cutout')||'all':'all'
     if(which==='all'||which===(cards?'far':'near')){
       m.alphaToCoverage=true
       m.alphaTest=cards?.136:.16
     }
   }
 }
 const snow=env.air.snow.mul(select(leaves,smoothstep(-.163,.99,up.y),smoothstep(.57,.92,up.y)))
 const wet=env.air.wet.mul(.156)
 m.colorNode=mix(b.mul(cards?.92:.89).mul(float(1).sub(wet)),vec3(.651,.708,.763),snow.mul(d.layer===28?.856:.51))
 const trunkShade=d.layer===26?select(inAvenue,mix(.21,.99,smoothstep(.14,8.1,p.y)),1):float(1)
 m.emissiveNode=b.mul(select(leaves,cards?.32:d.layer===26?.156:.232,.043)).mul(env.outdoor).mul(trunkShade)
 return m
}
function vehicle(){
 const m=new T.MeshStandardNodeMaterial({side:T.DoubleSide})
 const body=tag.equal(0)
 m.colorNode=select(body,attribute('carTint','vec3'),pigment)
 m.roughnessNode=select(match(0,1,6),.245,.59)
 m.metalnessNode=select(match(0,4,6),.41,.09)
 m.emissiveNode=select(match(1,6),vec3(.086,.123,.158).mul(fresnel),vec3(0))
 return m
}
export function finishes(maps,env){
 const cache=new Map()
 return {get(d){
   let key='architecture',build=architecture
   if(d.kind==='swan'){key='feather';build=()=>feather(env)}
   else if(flowers(d)){key=d.kind;build=flowerMaterial}
   else if(d.layer===3){key='glazing';build=glazing}
   else if(d.layer===4){key='water';build=water}
   else if(d.layer===29){key='vehicle';build=vehicle}
   else if([5,6,26,27,28].includes(d.layer)){
     key='foliage'+d.layer+':'+d.slot+':'+(d.kind==='crowns')
     build=planting
   }else if(!combine||d.gallery)key+=':'+d.print+':'+d.badge+':'+d.gallery
   if(!cache.has(key)){
     const mat=build(maps,env,d)
     transitionMask(mat,env,d)
     mat.name=key
     cache.set(key,mat)
   }
   return cache.get(key)
 }}
}
