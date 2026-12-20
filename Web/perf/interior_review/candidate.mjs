// W8 candidate interior-only corrections, campus coordinates in metres. Import in materials.js.
// See Lab Classroom176, StudyWing176 and reading176.py for the metric limits.
// No dependence on DOM, external images, local files, time or randomness at render.
import { DataTexture, RedFormat, RepeatWrapping, LinearFilter, LinearMipmapLinearFilter } from 'three/webgpu'
import { Fn, If, abs, attribute, dot, exp2, float, floor, fract, max, min, mix, normalize,
         cameraPosition, normalWorldGeometry, positionWorld, reflect, select, smoothstep, step,
         texture, vec2, vec3, vec4, dFdx, dFdy } from 'three/tsl'

const p=positionWorld, n=normalWorldGeometry
const one=float(1)
const plan=vec2(p.x,p.z.negate())
const inside=(x,a,b)=>x.greaterThan(a).and(x.lessThan(b))
const across=(x,y)=>vec2(x.sub(y),x.add(y)).mul(Math.SQRT1_2)
const B=plan.y.greaterThan(20)
const middle=inside(p.x,-18.116,15.116)
const sign=select(B.or(middle),1,-1)
const depth=plan.y.sub(select(B,42,0)).mul(sign)
const level=p.y.sub(select(B,1.9,0)).sub(.0033).div(3.8)
const storey=floor(level.add(.5))
const bays=inside(p.x,-50.8,-24.2).or(middle.and(B.or(storey.greaterThan(.5))))
  .or(select(B,inside(p.x,19.487,52.27),inside(p.x,21.2,50.8)))
const classBand=bays.and(inside(depth,-2.469,5.795)).and(inside(storey,-.5,4.5))
const q=across(p.x.sub(40.0837814),plan.y.add(49.13999282))
const h=p.y.sub(12.164)
const room=inside(q.x,-3.36,4.216).and(inside(q.y,-5,10.2)).and(inside(h,-.012,2.943))

// The hall and classroom topcoats share a binder but have distinct stone,
// joint pitch and illumination. Keep stair treads and vertical faces excluded.
const hallBand=inside(p.x,-13.727,36.24).and(inside(plan.y,-59.494,-42.50)).and(inside(p.y,3.800,3.808))
export function isTerrazzo(tag){
  return tag.equal(16).and(n.y.greaterThan(.98)).and(hallBand.or(classBand.and(abs(level.sub(storey)).lessThan(.0025))))
}

// Adapted from the project's Aggregate.cs. Retain physical chip size in a smaller
// repeat and de-correlate the second footprint with a rotated, offset projection.
let chips
function aggregate(){
  if(chips)return chips
  const N=512,pixels=new Uint8Array(N*N)
  let seed=1927
  function rand(){
    seed^=seed<<13;seed^=seed>>>17;seed^=seed<<5
    return (seed>>>0)/4294967296
  }
  for(let i=0;i<pixels.length;i++)pixels[i]=112+32*rand()
  for(const [count,radius] of [[719,6.1],[3000,3.1],[8438,1.34]]){
    for(let j=0;j<count;j++){
      const x=Math.floor(rand()*N),y=Math.floor(rand()*N)
      const angle=rand()*2*Math.PI,u=Math.cos(angle),v=Math.sin(angle)
      const dx=radius*(.42+rand()),dy=dx*(.36+.59*rand())
      const r=Math.ceil(dx+1),skew=.45*rand(),tone=rand()<.31?26+70*rand():132+79*rand()
      for(let b=-r;b<=r;b++)for(let a=-r;a<=r;a++){
        const s=(a*u+b*v)/dx,t=(b*u-a*v)/dy
        const cut=Math.max(Math.abs(s),Math.abs(t),Math.abs(s+.69*t),Math.abs(t-.71*s+skew))
        if(cut>=1.1)continue
        const i=((x+a)&(N-1))+N*((y+b)&(N-1))
        pixels[i]=Math.round(pixels[i]+(tone-pixels[i])*Math.min(1,(1.1-cut)*dy))
      }
    }
  }
  chips=new DataTexture(pixels,N,N,RedFormat)
  chips.name='LuMing • classroom stone chips'
  chips.wrapS=chips.wrapT=RepeatWrapping
  chips.minFilter=LinearMipmapLinearFilter
  chips.magFilter=LinearFilter
  chips.anisotropy=4
  chips.generateMipmaps=true
  chips.needsUpdate=true
  return chips
}
const turn=u=>vec2(u.x.mul(.8).sub(u.y.mul(.6)),u.x.mul(.6).add(u.y.mul(.8)))
// The alpha channel of LMReading.bin is an 8 x 8 atlas, with 128 x 256
// samples per 5 cm layer. Use two EXPLICIT level-zero reads inside the gate.
function volumeAO(atlas){
  const nd=across(n.x,n.z.negate())
  const ab=q.add(nd.mul(.096)).add(vec2(3.5,5.3)).div(vec2(8,16))
    .clamp(vec2(.5/128,.5/256),vec2(1-.5/128,1-.5/256))
  const w=h.add(n.y.mul(.081)).mul(20).sub(.5).clamp(0,62.999)
  const tap=i=>texture(atlas,vec2(fract(i.mul(.125)),floor(i.mul(.125)).mul(.125)).add(ab.mul(.125))).level(0).a
  return mix(tap(floor(w)),tap(floor(w).add(1)),fract(w))
}
export function finish({tag,base,maps,env}){
  const stone=aggregate()
  const veneer=tag.equal(245).or(tag.equal(246))
  const table=tag.equal(247)
  const pigment=attribute('pigment','vec4')
  const cushion=tag.equal(248).and(pigment.g.greaterThan(.164))
  const screen=tag.equal(224).or(tag.equal(0)).and(inside(h,.845,1.18))
    .and(abs(n.y).lessThan(.43)).and(pigment.g.lessThan(.148)).and(abs(q.x).lessThan(2.04)).and(abs(q.y).lessThan(2.63))
  const floorHere=isTerrazzo(tag)
  const cabinet=tag.equal(201).and(classBand)
  // Use actual room height here. Nearest-storey rounding belongs to floor joins.
  const wallBand=bays.and(inside(depth,-2.47,5.86)).and(inside(level,-.01,5))
  const shelf=veneer.and(inside(q.x,3.754,4.12)).and(inside(q.y,-2.823,4.173)).and(inside(h,.005,2.62))
  const roomFloor=tag.equal(9).and(h.lessThan(.021)).and(n.y.greaterThan(.96))
  // Keep derivatives outside dynamic branches to satisfy WGSL uniformity and
  // to retain filtering on shallow sightlines. Only the floor reads chips.
  const coat=Fn(()=>{
    const dx=dFdx(plan).toVar(),dy=dFdy(plan).toVar()
    const gain=vec3(1).toVar(),delta=float(0).toVar()
    If(floorHere,()=>{
      const scale=1/.455
      const r=texture(stone,plan.mul(scale)).grad(dx.mul(scale),dy.mul(scale)).r.sub(.508)
      const s=texture(stone,turn(plan).mul(1.39).add(.231)).grad(turn(dx).mul(1.39),turn(dy).mul(1.39)).r.sub(.508)
      const pebbles=r.mul(2.36).add(s.mul(1.71)).clamp(-.505,.701)
      const band=one.sub(smoothstep(.103,.112,min(depth.add(2.469),float(5.795).sub(depth))))
      const pitch=select(hallBand,1.38,1.18)
      const centre=select(hallBand,plan.add(vec2(13.59,42.928)),vec2(p.x,depth).add(vec2(.46,2.455)))
      const edge=abs(fract(centre.div(pitch).add(.5)).sub(.5)).mul(pitch)
      const w=abs(dx).add(abs(dy)).max(vec2(.0003))
      const coverage=vec2(1).sub(smoothstep(vec2(.00145).sub(w.mul(.5)),vec2(.00145).add(w.mul(.5)),edge))
        .mul(min(vec2(1),vec2(.0029).div(w)))
      const joint=max(coverage.x,coverage.y)
      gain.assign(vec3(1.048,1.019,.983).add(s.mul(vec3(.105,.046,-.07)))
        .mul(pebbles.add(1)).mul(one.sub(band.mul(.49))).mul(one.sub(joint.mul(.246))))
      delta.assign(pebbles.mul(.043).add(joint.mul(.064)).sub(.439))
      If(hallBand,()=>{
        gain.assign(vec3(.998,1.019,1.054).add(s.mul(vec3(.067,.037,-.041)))
          .mul(pebbles.mul(1.06).add(1)).mul(one.sub(joint.mul(.18))))
        delta.assign(pebbles.mul(.034).add(joint.mul(.038)).sub(.515))
      })
    })
    If(cabinet,()=>{
      const low=abs(level.sub(storey)).mul(3.8)
      const front=one.sub(smoothstep(.91,1.12,low)).mul(one.sub(abs(n.y)))
      gain.assign(vec3(1).sub(front.mul(vec3(.172,.187,.21))))
      delta.assign(-.364)
    })
    If(room,()=>{
      const shade=volumeAO(maps.reading)
      const under=one.sub(smoothstep(.58,.746,h)).toVar()
      const heavy=select(table.or(veneer),under,0)
      const ao=exp2(max(0,shade.sub(.26)).mul(heavy.mul(-1.06).sub(1.18))).toVar()
      // Height, albedo and the actual slat faces distinguish the open slots,
      // side grain and the dark upper panel. No superimposed stripe texture.
      If(veneer.and(h.greaterThan(2.76)),()=>{
        const lip=abs(n.y).mul(one.sub(smoothstep(2.804,2.827,h)))
        const side=one.sub(smoothstep(2.80,2.875,h))
        gain.assign(vec3(.826,.963,1.493).mul(side.mul(.265).add(.108).add(lip.mul(.99))))
        delta.assign(.119)
      }).ElseIf(shelf,()=>{
        const pitch=(4.17+2.82-.020)/9, rise=(2.616-.081-.020)/7
        const off=abs(fract(vec2(float(4.16).sub(q.y),h.sub(.091)).div(vec2(pitch,rise)).add(.5)).sub(.5)).mul(vec2(pitch,rise))
        const recess=smoothstep(3.768,4.068,q.x)
        const side=one.sub(smoothstep(.011,.19,off.x)).mul(smoothstep(.30,.77,abs(n.y).add(abs(across(n.x,n.z.negate()).x))))
        const rail=one.sub(smoothstep(.012,.131,off.y)).mul(one.sub(abs(n.y)))
        const edge=max(side,rail)
        const flank=abs(across(n.x,n.z.negate()).y)
        const occluded=one.sub(flank.mul(recess.mul(.245).add(.099)))
        const shadow=one.sub(edge.mul(.47).mul(recess.mul(.66).add(.34))).mul(occluded)
        gain.assign(vec3(.975,1.027,1.282).mul(ao).mul(shadow).mul(recess.mul(.129).add(1.04)))
        delta.assign(.061)
      }).ElseIf(table.or(veneer),()=>{
        const weight=select(table,.64,.46)
        // Limit the return to the upper surface of the recessed 16 mm shelf.
        const tray=table.and(inside(h,.617,.621)).and(n.y.greaterThan(.98))
        const shadow=one.sub(under.mul(select(tray,.462,weight)))
        const lower=one.sub(smoothstep(.723,.753,h)).mul(one.sub(under))
        const contact=one.sub(smoothstep(.750,.832,h)).mul(step(.75,h)).mul(one.sub(abs(n.y)))
        const depth=one.sub(lower.mul(.30)).mul(one.sub(contact.mul(.25)))
        const amount=select(table,under.mul(.624).add(.365),.66)
        gain.assign(vec3(.989,1,1.026).mul(mix(one,ao,amount)).mul(shadow).mul(depth))
      }).ElseIf(cushion,()=>{
        gain.assign(vec3(1.20,1.18,.98))
        delta.assign(-.257)
      }).ElseIf(screen,()=>{
        gain.assign(vec3(1.13,1.09,.81))
        delta.assign(-.419)
      }).ElseIf(roomFloor,()=>{
        gain.assign(vec3(1.18,1.18,1.19).mul(ao))
        delta.assign(-.183)
      })
    })
    return vec4(gain,delta)
  })()
  const extra=Fn(()=>{
    const add=vec3(0).toVar()
    const view=normalize(cameraPosition.sub(p))
    const ray=reflect(view.negate(),n)
    const grazing=one.sub(abs(dot(n,view)).saturate()).pow(3)
    If(room.and(cushion.or(screen)),()=>{
      const band=smoothstep(-.07,.276,ray.y)
      const bright=grazing.mul(.042).add(band.mul(.023))
      const matte=select(tag.equal(224),.033,.031)
      const shine=select(cushion,.020,matte).add(bright)
      add.assign(vec3(1.025,1,.975).mul(shine).mul(env.outdoor.mul(.12).add(.88)))
    })
    // Add local reflected light to the dark green enamel and chalk ledge.
    If(wallBand.and(tag.equal(204).or(tag.equal(206))),()=>{
      const dust=one.sub(smoothstep(1.036,1.139,level.sub(floor(level.add(.012))).mul(3.8)))
      const light=env.outdoor.mul(.44).add(.56).add(dust.mul(.154))
      add.assign(vec3(.026,.027,.025).mul(light))
    }).ElseIf(wallBand.and(tag.equal(203)),()=>{
      // Only inward-facing shades transmit the current exterior sky.
      const inward=smoothstep(-.12,.08,view.z.mul(sign)).mul(abs(n.z))
      add.assign(vec3(.09,.111,.137).mul(inward).mul(env.outdoor))
    })
    If(floorHere,()=>{
      const window=select(hallBand,ray.z.abs(),ray.z.negate().mul(sign))
      const sky=smoothstep(.065,.72,window).mul(env.outdoor)
      const bounce=grazing.mul(.016).add(.005).mul(sky)
      add.assign(vec3(.92,.961,1).mul(bounce))
    })
    return add
  })()
  return {base:base.mul(coat.rgb),roughness:coat.a,extra}
}

