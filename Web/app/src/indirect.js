import { If, Fn, vec2, vec3, float, int, dot, min, max, mix, abs, clamp, select, step, texture,
         attribute, positionWorld, cameraPosition, normalWorldGeometry, normalize,
         fract, floor, reflect, exp2, smoothstep, length } from 'three/tsl'

const p=positionWorld
const n=normalWorldGeometry
const tag=attribute('survey','vec4').w.round()
const v=normalize(cameraPosition.sub(p))
const ray=reflect(v.negate(),n)
const fres=float(1).sub(dot(n,v).saturate()).pow(3)
const one=float(1)
const up=n.y.saturate()
const plan=vec2(p.x,p.z.negate())
const range=(x,a,b)=>step(a,x).mul(one.sub(step(b,x)))
const wide=(x,a,b,h)=>smoothstep(a,a+h,x).mul(one.sub(smoothstep(b-h,b,x)))

function classroom(maps,env,base){
 const sideB=step(35.95,plan.y)
 const side=step(.5,max(sideB,range(p.x,-18.116,15.116))).mul(2).sub(1)
 const z=plan.y.sub(sideB.mul(42))
 const across=z.mul(side)
 const level=p.y.sub(sideB.mul(1.9)).add(.023)
 const layer=floor(level.div(3.8))
 const h=level.sub(layer.mul(3.8))
 const foyer=step(sideB,.5).mul(range(p.x,-18.33,15.37)).mul(step(level,3.77))
 const cabin=range(p.x,-54.7,54.7).mul(wide(across,-2.89,6.04,.6)).mul(range(level,-.01,18.99)).mul(one.sub(foyer))
 const windowLight=smoothstep(-1.95,5.57,across).mul(env.outdoor)
 const top=tag.equal(243),seat=tag.equal(244)
 const resin=select(top,1,select(seat,.63,select(tag.equal(17),.49,0)))
 const span=select(p.x.lessThan(-18.12),8.866667,
   select(p.x.greaterThan(15.12),mix(9.866667,8.19575,sideB),mix(8.15,8.29225,sideB)))
 const origin=select(p.x.lessThan(-18.12),-37.5,
   select(p.x.greaterThan(15.12),mix(36,31.780624,sideB),mix(-5.575,-5.638625,sideB)))
 const x=fract(p.x.sub(origin).div(span).add(.5)).sub(.5).mul(span)
 // Nine arrangements recur across 87 rooms. Align by actual classroom
 // coordinates; an extra bay of A and the B west stair have no desks.
 const col=step(-18.12,p.x).add(step(15.12,p.x))
 const row=mix(range(layer,.5,2.5),2,sideB)
 const wall=range(p.x,-50.8,mix(-24.2,-33.067,sideB)).add(range(p.x,-18.116,mix(6.65,6.8,sideB)))
   .add(range(p.x,mix(21.2,19.487,sideB),mix(50.8,52.27,sideB)))
 const tY=z.add(one.sub(side).mul(1.673))
 const uv=vec2(x.add(5.12),tY.add(2.487)).div(vec2(10.24,8.32)).clamp(.001,.999)
 const hit=texture(maps.desks,uv.add(vec2(col,row)).div(3)).level(0)
 const match=one.sub(smoothstep(.013,.058,abs(hit.r.mul(1.47).sub(h).add(.023))))
 const edge=hit.b.mul(one.sub(smoothstep(.004,.024,abs(h.sub(.798)))))
 const raised=select(top,edge.mul(.939),hit.g.mul(match).mul(.699))
 const lower=hit.a.mul(.469).mul(one.sub(smoothstep(.03,.112,h)))
 const depth=raised.mul(range(h,.12,1.53)).add(lower).mul(smoothstep(.47,.82,n.y)).mul(wall).mul(cabin)
 if(env.efficient){
   const ao=one.sub(depth)
   const light=base.mul(vec3(.97,1.014,1.086)).mul(n.y.mul(.114).add(.225).add(windowLight.mul(.233)))
   return {contact:ao,radiance:light.mul(cabin)}
 }
 const travel=float(3.112).sub(h).div(max(ray.y,.1))
 const alongRay=ray.z.negate().mul(side)
 const source=vec2(x,across).add(vec2(ray.x,alongRay).mul(travel))
 const sx=abs(source.x)
 const a=min(abs(sx.sub(span.mul(.141))),abs(sx.sub(span.mul(.333))))
 const b=min(min(abs(source.y.sub(1.658)),abs(source.y.add(.9659))),abs(source.y.sub(4.2956)))
 const light=max(vec2(a.sub(.387),b.sub(.063)),vec2(0)).div(vec2(.451,.347).add(travel.mul(.023)))
 const panel=exp2(dot(light,light).mul(-2.76)).mul(smoothstep(.15,.38,ray.y))
 const t=float(5.795).sub(across).div(max(.083,alongRay))
 const window=wide(h.add(ray.y.mul(t)),.24,3.59,.87).mul(smoothstep(.09,.36,alongRay))
 const reveal=one.sub(smoothstep(.42,.55,abs(x.add(ray.x.mul(t))).div(span)))
 const shine=window.mul(reveal).mul(env.outdoor).mul(fres.mul(.179).add(.079))
 const rim=smoothstep(.11,.31,n.y).mul(one.sub(smoothstep(.72,.951,n.y))).mul(smoothstep(.037,.39,ray.y))
 const glint=shine.add(panel.mul(fres.mul(.175).add(.105))).add(fres.mul(.071)).add(rim.mul(.068))
 const surface=resin.mul(up.mul(.68).add(.32))
 // The additive band compensates for the translucent lime resin only.
 // Neutral grey desktops share its profile but have no dyed edge.
 const tint=smoothstep(.029,.16,base.g.sub(base.r))
 const neutral=base.mul(vec3(.206,.219,.229)).add(vec3(.014,.016,.018))
 const pear=base.mul(vec3(.306,.012,.287)).add(vec3(.047,.024,.024))
 const lightAtDesk=mix(neutral,pear,tint).mul(surface)
 const diffuse=base.mul(vec3(.97,1.014,1.086)).mul(n.y.mul(.114).add(.225).add(windowLight.mul(.233)))
 const walls=one.sub(smoothstep(.039,.45,min(h,float(3.8).sub(h)))).mul(one.sub(abs(n.y)))
 const contact=one.sub(depth).mul(one.sub(walls.mul(cabin).mul(.28)))
 const enamel=glint.mul(resin).mul(vec3(.94,.98,1))
 const under=select(tag.equal(249),base.mul(vec3(.61,.688,.821)),vec3(0))
 const radiance=diffuse.add(lightAtDesk).add(enamel).add(under).mul(cabin)
 return {radiance,contact}
}
function axes(q){return vec2(q.x.sub(q.y),q.x.add(q.y)).mul(Math.SQRT1_2)}
function study(maps,env,base){
 const q=axes(plan.sub(vec2(40.0837814,-49.13999282)))
 const h=p.y.sub(12.164)
 const gate=range(q.x,-3.36,7.197).mul(range(q.y,-8.22,10.2)).mul(range(h,-.012,2.943))
 const room=range(q.x,-3.36,4.216).mul(range(q.y,-5,10.2))
 const st=q.add(vec2(3.5,5.3)).div(vec2(8,16))
 const mask=texture(maps.reading,st)
 const own=float(1).sub(smoothstep(.007,.036,abs(h.sub(mask.b.mul(1.512)))))
 const top=select(tag.equal(247),1,0)
 const hit=select(h.lessThan(.013),mask.r,mask.g.mul(own)).mul(up)
 const contact=one.sub(gate.mul(room).mul(hit).mul(.672))
 const side=q.x.add(3.219).min(float(4.12).sub(q.x))
 const wall=one.sub(smoothstep(.014,.34,min(h,side))).mul(.29)
 const zenith=up.mul(.291).add(.425).add(min(n.y,0).mul(.248))
 const window=smoothstep(-1,10,q.y).mul(env.outdoor)
 const after=float(1).sub(step(.25,env.outdoor))
 const glossy=select(tag.equal(247),vec3(.925,1.035,1.135),vec3(.934,1,1.1))
 const wash=select(tag.equal(224),vec3(.021,.019,.018),vec3(0))
 const glow=wash.add(base.mul(glossy).mul(after.mul(-.272).add(1))).mul(zenith.add(window.mul(.215))).mul(one.sub(wall))
 const r=axes(vec2(ray.x,ray.z.negate()))
 const t=float(2.785).sub(h).div(max(.15,ray.y))
 const loc=q.add(r.mul(t))
 const a=min(abs(loc.x.add(1.255)),abs(loc.x.sub(2.204)))
 const b=abs(fract(loc.y.sub(1.285).div(2.058).add(.5)).sub(.5)).mul(2.058)
 const slot=max(vec2(0),vec2(a.sub(.716),b.sub(.034))).div(t.add(.85).mul(.147).clamp(.08,1.5))
 const shine=exp2(dot(slot,slot).mul(-1.65)).mul(smoothstep(.106,.48,ray.y)).mul(wide(loc.y,-4.96,10.14,.49))
 const finish=vec3(.044,.049,.052).add(fres.mul(.106)).mul(shine).mul(top)
 return {contact,radiance:glow.add(finish).mul(gate)}
}
// The first floor follows the diagonal curtain wall. Recover the volume
// signal in the stacks from adjacent 10 cm slices, with a normal offset to
// keep the floor and back panels from sampling their own interiors.
function volume(map,st,h,norm){
 const side=axes(vec2(norm.x,norm.z.negate()))
 const uv=st.add(side.mul(.109).div(vec2(36,27))).clamp(vec2(.002,.0028),vec2(.998,.9972))
 const z=h.add(norm.y.mul(.087)).mul(10).sub(.5).clamp(0,34.999)
 const sample=k=>texture(map,vec2(k.mod(6),floor(k.div(6))).add(uv).div(vec2(6,9))).level(0).a
 return mix(sample(floor(z)),sample(floor(z).add(1)),fract(z))
}
function stacks(maps,env,base){
 const q=axes(plan.sub(vec2(48.44,-61.2))),h=p.y.add(.404)
 const gate=wide(q.x,-17.627,17.65,.16).mul(wide(q.y,-12.77,12.76,.12)).mul(range(h,-.014,3.54))
 const uv=q.add(vec2(18,13.5)).div(vec2(36,27))
 const mask=texture(maps.stacks,uv.mul(vec2(1,2/3))).level(0)
 const raised=one.sub(smoothstep(.011,.052,abs(mask.b.mul(1.52).sub(h))))
 const floor=one.sub(smoothstep(.006,.057,abs(h)))
 const flat=mask.r.mul(floor).add(mask.g.mul(raised).mul(one.sub(floor))).mul(up)
 const cavity=volume(maps.stacks,uv,h,n)
 const join=one.sub(smoothstep(.017,.243,h)).mul(one.sub(abs(n.y)))
 const contact=one.sub(gate.mul(flat.mul(.705).add(join.mul(.168)).add(cavity.mul(.49)).clamp(0,.82)))
 const near=smoothstep(7.4,12.52,abs(q.y))
 const glass=near.mul(env.outdoor).mul(up.mul(.45).add(.55))
 const facing=up.mul(.247).add(.44).add(min(n.y,0).mul(.169))
 const lamp=facing.mul(vec3(.739,.807,.916)).mul(env.artificial.mul(.149).add(.87))
 const wash=lamp.add(glass.mul(vec3(.193,.235,.283)))
 const grain=tag.equal(4).or(tag.equal(252))
 const tone=select(grain,vec3(.863,.966,1.145),vec3(1))
 const tint=mix(vec3(1),tone,gate)
 const r=axes(vec2(ray.x,ray.z.negate()))
 const t=float(12.52).sub(q.y.mul(r.y.sign())).div(abs(r.y).max(.043))
 const lobe=wide(h.add(ray.y.mul(t)),.57,3.19,.63).mul(wide(q.x.add(r.x.mul(t)),-17.2,17.2,1.72))
 const daylight=lobe.mul(near).mul(fres.mul(.09).add(.022)).mul(up).mul(env.outdoor)
 const varnish=vec3(.855,.947,1.03).mul(daylight).mul(select(grain.or(floor.greaterThan(.93)),1,0))
 return {contact,tint,radiance:base.mul(tint).mul(wash).add(varnish).mul(gate)}
}
// The additional strip shares the material binding with the library,
// keeping the same number of texture units on mobile WebGL and WebGPU.
function foyerContact(atlas){
 const h=p.y.sub(3.804)
 const zone=wide(p.x,-21.48,36.83,.62).mul(wide(p.z,40.8,61.97,.56)).mul(range(h,-.017,4.016))
 return Fn(()=>{
   const shade=float(0).toVar()
   If(zone.greaterThan(.001),()=>{
     const uv=p.xz.sub(vec2(-22,40)).div(vec2(60,22.5))
     const mask=texture(atlas,vec2(uv.x,uv.y.add(2).div(3))).level(0)
     const low=one.sub(smoothstep(.02,.062,h.abs()))
     const aligned=one.sub(smoothstep(.019,.06,abs(mask.b.mul(1.514).sub(h))))
     const contact=mix(mask.g.mul(aligned),mask.r,low).mul(up)
     const q=uv.add(n.xz.mul(.139).div(vec2(60,22.5))).clamp(vec2(.003,.006),vec2(.997,.994))
     const k=h.add(n.y.mul(.117)).div(.113).sub(.5).clamp(0,34.999)
     const tap=i=>texture(atlas,vec2(i.mod(6),floor(i.div(6)).add(12)).add(q).div(vec2(6,18))).level(0).a
     const cavity=mix(tap(floor(k)),tap(floor(k).add(1)),fract(k))
     const toe=one.sub(smoothstep(.025,.213,h)).mul(one.sub(n.y.abs()))
     shade.assign(contact.mul(.72).add(cavity.mul(.42)).add(toe.mul(.138)).min(.791).mul(zone))
   })
   return one.sub(shade)
 })()
}
export function indoor(maps,env,base){
 if(env.efficient){
   const a=classroom(maps,env,base)
   const west=wide(p.x,-137.,-21.,21).mul(wide(p.z,138.,173.,5.1)).mul(one.sub(smoothstep(1.73,7.8,p.y)))
   const shade=west.mul(smoothstep(4.25,9.11,abs(p.z.sub(154.92))).mul(.487).add(.16))
   const floor=wide(p.x,-40.,3.,10).mul(wide(p.z,146.97,162.71,2.25)).mul(one.sub(smoothstep(-.24,.02,p.y)))
   const tint=mix(vec3(1),vec3(1.959,2.106,2.361),select(tag.equal(2),floor,0))
   const reading=wide(p.x,29.,53.,2).mul(wide(p.z,36.,63.,2)).mul(smoothstep(10.,12.,p.y))
   const gallery=wide(p.x,-22.,71.,3).mul(wide(p.z,39.,84.,2)).mul(one.sub(smoothstep(3.7,4.,p.y)))
   const bounce=base.mul(reading.mul(.42).add(gallery.mul(.36)))
   return {contact:a.contact.mul(one.sub(shade)),tint,radiance:a.radiance.add(bounce)}
 }
 const a=classroom(maps,env,base),b=study(maps,env,base)
 const c=stacks(maps,env,base)
 const edge=abs(p.z.sub(154.92))
 const flank=smoothstep(4.25,9.11,edge)
 const under=wide(p.x,-137.,-21.,21).mul(wide(p.z,138.,173.,5.1)).mul(one.sub(smoothstep(1.73,7.8,p.y)))
 const cross=wide(p.x,-40.,3.,10).mul(wide(p.z,146.97,162.71,2.25)).mul(one.sub(smoothstep(-.24,.02,p.y)))
 const t=one.sub(under.mul(flank.mul(.487).add(.16)))
 const asphalt=select(tag.equal(2),cross,0)
 const tone=mix(vec3(1),vec3(1.959,2.106,2.361),asphalt)
 return {contact:a.contact.mul(b.contact).mul(c.contact).mul(foyerContact(maps.stacks)).mul(t),tint:c.tint.mul(tone),radiance:a.radiance.add(b.radiance).add(c.radiance).add(foyerLight(env,base))}
}

function foyerLight(env,base){
 const band=wide(p.x,-21.1,30.291,.57).mul(wide(p.z,42.56,54.515,.323)).mul(range(p.y,3.79,7.79))
   .mul(one.sub(smoothstep(14.922,15.092,p.x).mul(smoothstep(50.571,50.868,p.z))))
 return Fn(()=>{
   const out=vec3(0).toVar()
   If(band.greaterThan(.001),()=>{
     const daylight=env.outdoor
     const pane=one.sub(smoothstep(42.79,50.1,p.z))
     const door=wide(p.x,-14.52,-11.93,.53)
     const front=n.x.max(0).mul(.57).add(.38)
     const museum=wide(p.x,27.91,30.09,.496)
     const kept=step(-13.943,p.x)
     const warm=vec3(1.07,.967,.831).mul(museum.mul(.29).add(.097)).mul(env.artificial.mul(.27).add(.72))
     const bounce=vec3(.971,1.016,1.09).mul(daylight).mul(front)
       .mul(pane.mul(door.mul(.567).add(.129)).add(.071).mul(kept).add(.053))
     // Soft lateral window wash, with a steep fall-off behind the jamb.
     const facing=smoothstep(.67,.935,n.x).mul(door)
     const opening=one.sub(smoothstep(47.20,50.52,p.z))
     const fill=vec3(1.099,.995,.887).mul(.077).add(
       vec3(1.016,1.013,.978).mul(opening.mul(opening).mul(.446).add(.037)).mul(daylight))
     const ambient=mix(warm.add(bounce),fill,facing).mul(base).mul(band)
     out.assign(ambient)
     // North window and its dark mullions reflected by acrylic formula
     // panels. Very shallow gloss on the printed circuitry / backing.
     const relief=insidePanel().and(ray.z.lessThan(-.02))
     If(relief,()=>{
       const t=p.z.sub(42.72).div(ray.z.negate().max(.02))
       const w=p.xy.add(ray.xy.mul(t))
       const paneHit=wide(w.x,-13.37,-6.97,.23).mul(wide(w.y,4.33,7.28,.247))
       const strips=fract(w.x.add(13.37).div(.798)).sub(.5).abs()
       const opening=one.sub(smoothstep(.316,.475,strips).mul(.828))
       const spec=paneHit.mul(opening).mul(smoothstep(.17,.75,abs(ray.z))).mul(daylight)
       const acrylic=tag.equal(17).or(tag.equal(8))
       const strength=select(acrylic,.088,.007)
       out.addAssign(vec3(.912,.983,1.061).mul(spec.mul(strength).add(select(acrylic,.012,.003))))
     })
   })
   const south=wide(p.z,53.70,59.628,.66).mul(wide(p.x,-14.44,15.525,.32)).mul(range(p.y,3.79,7.817))
   If(south.greaterThan(.001),()=>{
     const roof=smoothstep(7.32,7.57,p.y).mul(float(.43).sub(n.y.mul(.62)).saturate())
     const endPane=smoothstep(12.27,13.79,p.x.sub(.396).abs()).mul(n.x.abs().mul(.71).add(.29))
     const bounceRoof=roof.mul(.246).add(endPane.mul(.39)).add(up.mul(.106)).add(.044)
     out.addAssign(base.mul(vec3(.956,1.002,1.062)).mul(bounceRoof).mul(south).mul(env.outdoor.mul(.85).add(.14)))
   })
   // Same boundary and fixture layout as the room in the source mesh.
   const sector=p.y.greaterThan(3.807).and(p.y.lessThan(7.36))
     .and(p.x.greaterThan(15.136)).and(p.x.lessThan(35.925))
     .and(p.z.greaterThan(42.925)).and(p.z.lessThan(59.305)).and(p.x.add(p.z).lessThan(83.846))
     .and(p.x.greaterThan(29.786).or(p.z.greaterThan(50.872)))
   If(sector,()=>{
     const delta=p.xz.sub(vec2(23.842,53.064))
     const arc=one.sub(smoothstep(.35,.82,length(delta).sub(4.56).abs())).mul(smoothstep(.46,1.86,delta.y))
     const high=smoothstep(4.68,6.87,p.y)
     const cove=arc.mul(high.mul(.442).add(.186))
     const floorGrazing=one.sub(smoothstep(.13,.57,abs(p.y.sub(3.818))))
     const ledge=smoothstep(6.54,7.09,p.y)
     const linear=one.sub(smoothstep(.24,1.41,abs(p.z.sub(50.983)))).mul(one.sub(smoothstep(29.415,30.45,p.x)))
     const exhibit=max(linear,one.sub(min(
       smoothstep(.12,.95,min(abs(p.z.sub(43.12)),abs(p.z.sub(59.06)))),
       smoothstep(.1,.92,min(abs(p.x.sub(15.387)),abs(p.x.sub(35.67)))))))
     const s=select(n.x.abs().greaterThan(.71),p.z.negate(),p.x)
     const beam=fract(s.sub(20.051).div(.868).add(.5)).sub(.5).abs()
     const foot=one.sub(smoothstep(.08,.84,abs(p.y.sub(5.982))))
     const pool=one.sub(smoothstep(.02,.54,beam.mul(high.mul(.39).add(.72))))
     const cone=exhibit.mul(foot.mul(pool.mul(.43).add(.16)).add(.13).add(pool.mul(.091)))
     const disc=one.sub(smoothstep(.41,3.82,length(p.xz.sub(vec2(23.85,54.221)))))
     const fill=disc.mul(.163).add(.176).add(ledge.mul(.104)).add(floorGrazing.mul(.113))
     const warm=vec3(1.115,.883,.623).mul(cove.add(cone)).add(vec3(1.101,.968,.789).mul(fill))
     const glint=select(tag.equal(17).or(tag.equal(8)).or(tag.equal(191)),.065,.018)
     const toLamp=normalize(vec3(23.85,6.70,54.221).sub(p))
     const shine=reflect(v.negate(),n)
     const hot=smoothstep(.843,.997,dot(shine,toLamp)).mul(disc).mul(glint)
     const emission=select(tag.equal(7),base.mul(vec3(1.26,1.148,.898)),vec3(0))
     If(tag.equal(210).and(n.y.greaterThan(.98)).and(p.y.sub(3.818).abs().lessThan(.002)),()=>{
       const image=p.xz.add(shine.xz.mul(float(2.873).div(shine.y.max(.065))))
       const d=length(image.sub(vec2(23.85,54.221)))
       const discLight=one.sub(smoothstep(.11,1.50,d))
       const halo=one.sub(smoothstep(.04,.66,d.sub(2.492).abs()))
       const fade=env.outdoor.mul(.18).add(.825)
       out.addAssign(vec3(1,.939,.797).mul(discLight.mul(.128).add(halo.mul(.016))).mul(fade))
     })
     out.addAssign(base.mul(warm).add(vec3(1,.921,.793).mul(hot)).mul(env.outdoor.mul(.16).add(.833)).add(emission))
   })
   return out
 })()
}
function insidePanel(){
 return abs(p.x.add(13.674)).lessThan(.048).and(p.z.greaterThan(47.20)).and(p.z.lessThan(50.30))
   .and(p.y.lessThan(6.19)).and(n.x.greaterThan(.69))
}
