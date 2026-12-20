// Laminar swimming and foraging on the three authored LuMing swan meshes.
// X is the local bill direction. World +Z points south. Units are metres.
import * as T from 'three/webgpu'
import { Fn, If, Loop, abs, attribute, cameraPosition, dot, float, floor, fract, fwidth, int,
         length, max, mix, normalWorldGeometry, normalize, positionWorld,
         sin, smoothstep, uniform, uniformArray, vec2, vec3 } from 'three/tsl'
import { ReedFamily, STEP, WATER } from './flock.mjs'

const {sin:S,cos:C,abs:A,PI}=Math
const tau=2*PI, deg=PI/180
const ease=x=>x*x*(3-2*x)
const lerp=(a,b,u)=>a+(b-a)*u
const ramp=(a,b,x)=>ease(Math.min(1,Math.max(0,(x-a)/(b-a))))
const wrap=(a,b,u)=>a+Math.atan2(S(b-a),C(b-a))*u

// Neck centres measured on the source loops. Each adult has its own rest
// curve, so a single set of angles would put the second bird's eyes underwater.
const profile=[
 {p:[[.341,.190],[.374,.284],[.361,.429],[.361,.574],[.418,.691]],
  loops:[3,6,10,14,18],feed:[-8,-37,-22,-19,-9,45],tip:.981},
 {p:[[.293,.221],[.277,.331],[.212,.441],[.180,.600],[.275,.694]],
  loops:[3,6,9,13,18],feed:[-6,-62,-27,-23,49,54],tip:.929},
 {p:[[.341,.197],[.352,.224],[.362,.279],[.383,.320],[.394,.337]],
  loops:[3,4,6,8,9],feed:[-11,-31,0,-3,1,0],tip:.686}
]

// Classify connected components once per streamed geometry. The eyes, ivory
// stripe, nostrils and bill move rigidly with the skull. Most feather islands
// carry no motion of their own and share a smooth wing-root envelope.
function bindSurface(g,id){
 const p=g.getAttribute('position'),index=g.index.array
 const count=p.count, sets=new Int32Array(count)
 for(let i=0;i<count;i++)sets[i]=i
 function root(i){
   while(sets[i]!==i){sets[i]=sets[sets[i]];i=sets[i]}
   return i
 }
 for(let i=0;i<index.length;i+=3){
   const k=root(index[i])
   sets[root(index[i+1])]=k
   sets[root(index[i+2])]=k
 }
 const parts=new Map()
 for(let i=0;i<count;i++){
   const r=root(i),x=p.getX(i),y=p.getY(i)
   let part=parts.get(r)
   if(!part)parts.set(r,part={x,y,top:y,end:x,first:i,size:0})
   part.x=Math.min(x,part.x);part.y=Math.min(y,part.y)
   part.top=Math.max(part.top,y);part.end=Math.max(part.end,x)
   part.size++
 }
 const joints=new Uint16Array(count*4),weights=new Float32Array(count*4)
 const rings=profile[id].loops
 const centre=profile[id].p
 for(let i=0;i<count;i++){
   const piece=parts.get(root(i)),x=p.getX(i),y=p.getY(i),z=p.getZ(i)
   let lo=0,hi=0,u=0
   if(piece.x>.30&&piece.y>.28)lo=5
   else if(piece.x>.114&&piece.y<.18&&piece.top>.33){
     // Weight a complete 18-vertex ring together, even where the curve
     // doubles back. For a retessellated mesh fall back to local height.
     const loops=piece.size===(id===2?234:396)
     const t=loops?Math.floor((i-piece.first)/18):y
     let nearest=0,d=1e5
     for(let j=0;j<5;j++){
       const step=loops?rings[j]:centre[j][1]
       const v=A(t-step)
       if(v<d){d=v;nearest=j}
     }
     const start=loops?rings[nearest]:centre[nearest][1]
     const width=loops?(id===2?.99:nearest===0?2.8:2.33):(id===2?.031:.082)
     lo=nearest;hi=lo+1
     u=ramp(start-width,start+width,t)
     // The downy shoulder has nearly tangent rings 3–4. Rotate them as
     // a unit and spread the initial bend over the three broad base rings.
     if(id===2&&loops&&t<=5){
       lo=0;hi=1;u=ramp(0,2.8,t)
     }
   }else if(piece.end<.27&&piece.top>.101){
     hi=z<0?6:7
     u=ramp(.056,.224,y)*ramp(-.015,.126,A(z))*ramp(-.255,.121,-x)
   }
   joints[4*i]=lo;joints[4*i+1]=hi
   weights[4*i]=1-u;weights[4*i+1]=u
 }
 g.setAttribute('skinIndex',new T.BufferAttribute(joints,4))
 g.setAttribute('skinWeight',new T.BufferAttribute(weights,4))
}

// Each skinned mesh owns a small skeleton. All four cygnets can keep the
// same position, index, pigment and skin buffers despite different poses.
export function familyRig(g,mat,layer){
 const id=layer-10,group=new T.Group(),birds=[]
 group.geometry=g
 group.name='鹿鸣湖 · '+['黑天鹅甲','黑天鹅乙','雏鸟'][id]
 bindSurface(g,id)
 for(let i=id;i<(id===2?6:id+1);i++){
   const bird=new T.SkinnedMesh(g,mat)
   const root=new T.Bone()
   const bones=[root]
   root.name='躯干';bird.add(root)
   const c=profile[id].p
   for(let j=0;j<5;j++){
     const joint=new T.Bone()
     joint.name=['颈根','下颈','颈弯','上颈','颅首'][j]
     joint.position.set(c[j][0]-(j?c[j-1][0]:0),c[j][1]-(j?c[j-1][1]:0),0)
     bones[j].add(joint);bones.push(joint)
   }
   for(const side of [-1,1]){
     const wing=new T.Bone()
     wing.name=side<0?'左翼':'右翼'
     wing.position.set(.139,.177,side*.078)
     root.add(wing);bones.push(wing)
   }
   bird.bind(new T.Skeleton(bones))
   bird.userData.number=i
   bird.name=i<2?group.name:group.name+(i-1)
   bird.castShadow=bird.receiveShadow=true
   // Conservative bound covers even the bill reaching in front to feed.
   bird.boundingSphere=new T.Sphere(new T.Vector3(.177,.22,0),1.025)
   group.add(bird);birds.push(bird)
 }
 group.userData.birds=birds
 group.userData.release=()=>{
   for(const bird of birds)bird.skeleton.dispose()
   birds.length=0
   group.clear()
 }
 return group
}

// Use a single linear-light conversion of the actual vertex paint. Tint only
// the dark body plumage. Keep the red bill, iris and pale cygnets distinct.
function barbs(){
 // Rest-space rows remain attached to moving feathers. A slight curl and
 // stagger keep the darker outer coverts distinct from the soft breast.
 const p=attribute('position','vec3')
 const wing=float(1).sub(smoothstep(.148,.338,p.x)).mul(smoothstep(.017,.131,p.y))
 const y=abs(p.z).mul(.913).sub(p.y.mul(.782))
 const row=y.mul(25.92).add(p.x.mul(2.83)).add(sin(p.x.mul(14).add(y.mul(6))).mul(.143))
 const shaft=p.x.mul(p.x.mul(5.81).add(12.5)).add(y.mul(1.36))
 const across=fract(row).sub(.5)
 const reach=shaft.add(floor(row).mul(.612)).sub(across.mul(across).mul(1.61))
 const pigment=sin(floor(reach).mul(5.61).add(floor(row).mul(1.93)))
 const taper=float(1).sub(smoothstep(.31,.5,abs(across)))
 const vane=float(1).sub(smoothstep(.04,.30,fract(reach)))
 const quill=float(1).sub(smoothstep(.016,.097,abs(across)))
 const detail=pigment.mul(.26).add(vane.mul(.62)).add(quill.mul(.25)).sub(.157)
 const footprint=max(fwidth(row),fwidth(shaft))
 return wing.mul(taper).mul(detail).mul(float(1).sub(smoothstep(.105,.515,footprint)))
}
export function feather(env){
 const m=new T.MeshStandardNodeMaterial({side:T.DoubleSide,metalness:0})
 m.name='鹿鸣湖 · 羽衣'
 const paint=attribute('pigment','vec4').rgb
 const pigment=paint.add(.055).div(1.055).pow(2.4)
 const one=float(1),n=normalWorldGeometry
 const view=normalize(cameraPosition.sub(positionWorld))
 const dark=one.sub(smoothstep(.245,.519,paint.r))
 const bill=smoothstep(.19,.39,paint.r.sub(paint.g))
 const rim=one.sub(abs(dot(n,view)).saturate()).pow(3)
 const wet=one.sub(smoothstep(WATER+.021,WATER+.125,positionWorld.y))
 const daylight=env.outdoor.mul(.76).add(.24)
 const sky=vec3(.016,.02,.029).mul(n.y.mul(.208).add(.792))
 const down=vec3(.028,.023,.018)
 const edge=mix(down,sky,dark).mul(rim).mul(bill.mul(-.7).add(1))
 const cover=barbs()
 const lift=vec3(.011,.012,.013).mul(smoothstep(.074,.142,paint.b))
 const charcoal=vec3(.014,.014,.012).add(lift).add(cover.mul(vec3(.011,.012,.015)))
 m.colorNode=pigment.mul(one.sub(wet.mul(.12)).add(cover.mul(.137)))
 m.roughnessNode=mix(float(.731).sub(wet.mul(.262)).sub(cover.mul(.091)),float(.342),bill)
 m.emissiveNode=pigment.mul(.126).add(edge).add(charcoal.mul(dark)).mul(daylight)
 return m
}

// Pose at the fractional physics time. The fixed step history also suppresses
// half-rate motion on 120/144 Hz displays. No keyframed translation is added.
function pose(bird,q,u,t,body){
 const model=profile[Math.min(2,q.i)],j=bird.skeleton.bones
 const a=wrap(q.oa,q.a,u)
 const x=lerp(q.ox,q.x,u),z=lerp(q.oz,q.z,u)
 const phase=wrap(q.ophase,q.phase,u),stroke=wrap(q.ostroke*tau,q.strokes*tau,u)
 const speed=lerp(q.opower,q.effort,u)
 const watch=lerp(q.oreact,q.vigilance,u)
 const turn=lerp(q.oturn,q.turn,u)
 const rest=lerp(q.osettle,q.settle,u)
 const feed=ease(lerp(q.odip,q.dip,u))
 const idle=1-feed
 const glance=(q.young?.478:1)*idle*(lerp(q.ogaze,q.glance,u)+turn*.14+.719*rest)
 const pulse=S(stroke),breath=S(phase+t*.516),bob=S(phase)
 const cycle=S(stroke*2+.41)
 const roll=(.014*bob+.017*speed*pulse+.036*turn+.012*rest)*(.51+.49*idle)
 const buoyancy=q.s*(.0088*bob+.0028*cycle*speed+.0021*breath)
 const pitch=(.012*breath+.010*cycle*speed)*idle+deg*model.feed[0]*feed
 bird.position.set(x,WATER+buoyancy,z)
 bird.scale.setScalar(q.s)
 bird.rotation.set(roll,-a,pitch,'YXZ')
 const bend=model.feed
 const pause=A(rest)*(q.young?.38:1)*idle
 const attentive=watch*idle
 // Lift through the lower curve first, then draw the bill back between bites.
 const nibble=feed*(1.08*S(t*8.17+q.i*1.83)+ramp(.57,.97,C(t*4.08+phase))*7.4)
 j[1].rotation.set(-glance*.071,-glance*.103,deg*(feed*bend[1]+idle*1.51*bob+3.1*attentive+4.72*pause),'YXZ')
 j[2].rotation.set(-glance*.11,-glance*.095,deg*(feed*bend[2]+idle*(1.11*breath-1.26*speed*cycle)+3.7*pause),'YXZ')
 j[3].rotation.set(-glance*.096,-glance*.145,deg*(feed*bend[3]+idle*1.51*S(phase+.95)+2.7*attentive+6.3*pause),'YXZ')
 j[4].rotation.set(-glance*.051,-glance*.191,deg*(feed*bend[4]+idle*1.95*breath-11.7*pause+nibble*.24),'YXZ')
 j[5].rotation.set(glance*.119,-glance*.466,deg*(feed*bend[5]+idle*1.98*bob+6.7*attentive-10.73*pause+nibble*.76),'YXZ')
 const fluff=.012*A(rest)+.013*breath+.017*watch
 j[6].rotation.set(fluff-turn*.009,.009*breath,-.013*watch-.009*bob)
 j[7].rotation.set(-fluff-turn*.009,-.009*breath,-.013*watch-.009*bob)
 body.set(x,z,C(a)*q.s,S(a)*q.s)
}

const RINGS=3,LIFE=1.49
function rippleSource(q){
 return {next:.21+q.i*.113,ring:0,feeding:false,age:[LIFE,LIFE,LIFE]}
}
function disturb(q,source,body,rings,dt,t,u){
 const base=q.i*RINGS
 for(let k=0;k<RINGS;k++){
   const ring=rings[base+k]
   source.age[k]=Math.min(LIFE,source.age[k]+dt)
   ring.z=source.age[k]/LIFE
   if(ring.z>=1)ring.w=0
 }
 const dipping=q.dip>.93
 const touch=dipping&&!source.feeding
 source.feeding=dipping
 if(!touch&&t<source.next)return
 const power=lerp(q.opower,q.effort,u)
 const reach=touch?profile[Math.min(2,q.i)].tip:-.191
 const blade=touch?0:.111*(source.ring%2?1:-1)
 const ring=rings[base+source.ring]
 ring.set(body.x+body.z*reach-body.w*blade,body.y+body.w*reach+body.z*blade,
   0,touch?.674:.21+.79*power)
 source.age[source.ring]=0
 source.ring=(source.ring+1)%RINGS
 source.next=t+(q.young?.91:1)*(.932-.46*power+.059*S(q.phase))
}

// Water receives a local contact shadow and a short trail of independent
// expanding pressure rings. Centres stay at the last paddle or bill contact.
// No second water plane, transparent overlays, or screen-space offsets.
function rippleField(hulls,rings,limits){
 const positions=uniformArray(hulls,'vec4')
 const history=uniformArray(rings,'vec4')
 const bound=uniform(limits)
 return (xz,clock)=>Fn(()=>{
   const slope=vec2(0).toVar(),shade=float(0).toVar()
   const footprint=fwidth(xz).toVar()
   const inRange=xz.x.greaterThan(bound.x).and(xz.y.greaterThan(bound.y))
     .and(xz.x.lessThan(bound.z)).and(xz.y.lessThan(bound.w))
   If(inRange,()=>{
     const width=max(footprint.x,footprint.y)
     Loop(6,({i})=>{
       const h=positions.element(i).toVar()
       const diff=xz.sub(h.xy)
       const r2=dot(diff,diff)
       // Missing or evicted groups have zero direction and size.
       If(r2.lessThan(16).and(dot(h.zw,h.zw).greaterThan(.00001)),()=>{
         const size=length(h.zw).max(.05).toVar()
         const dir=h.zw.div(size)
         const side=vec2(dir.y.negate(),dir.x)
         const local=vec2(dot(diff,dir),dot(diff,side)).div(size)
         const ellipse=length(local.add(vec2(.052,0)).mul(vec2(1.84,3.97)))
         const contact=float(1).sub(smoothstep(.68,1.39,ellipse))
         shade.assign(max(shade,contact))
         const aa=float(1).sub(smoothstep(.018,.132,width.div(size)))
         If(aa.greaterThan(.002),()=>{
           const scale=size.mul(.634).add(.366)
           for(let k=0;k<RINGS;k++){
             const pulse=history.element(i.mul(int(RINGS)).add(int(k))).toVar()
             const age=pulse.z
             const v=xz.sub(pulse.xy)
             const radius=age.mul(.929).add(.139).mul(scale)
             const d=length(v).max(.0001)
             const w=d.sub(radius).div(scale)
             const edge=float(1).sub(smoothstep(.03,.223,abs(w)))
             const fade=smoothstep(0,.126,age).mul(float(1).sub(smoothstep(.41,1,age)))
             const phase=w.mul(31.4).add(sin(clock.mul(1.63).add(v.x.mul(4))).mul(.18))
             const strength=sin(phase).mul(.033).mul(edge).mul(fade).mul(pulse.w)
             slope.addAssign(v.div(d).mul(strength).mul(aa).mul(scale))
           }
         })
       })
     })
   })
   return vec3(slope.clamp(-.062,.062),shade)
 })()
}

export function swans(){
 const model=new ReedFamily()
 const hulls=model.all.map(()=>new T.Vector4(0,0,0,0))
 const rings=Array.from({length:RINGS*6},()=>new T.Vector4(0,0,1,0))
 const limits=new T.Vector4(0,0,-1,-1)
 const sources=model.all.map(rippleSource)
 const waves=rippleField(hulls,rings,limits)
 function update(dt,camera,shown){
   let loX=1e5,loZ=1e5,hiX=-1e5,hiZ=-1e5
   let active=false
   const d=Number.isFinite(dt)?Math.min(.125,Math.max(0,dt)):0
   let seen=0
   for(const item of shown){
     const birds=item.userData.birds
     if(!birds?.length||!item.visible)continue
     if(!active){
       model.frame(d,camera.position)
       active=true
     }
     const u=model.acc/STEP,t=model.clock+model.acc
     for(const bird of birds){
       const i=bird.userData.number,q=model.all[i],h=hulls[i]
       seen|=1<<i
       pose(bird,q,u,t,h)
       const source=sources[i]
       disturb(q,source,h,rings,d,t,u)
       loX=Math.min(loX,h.x);hiX=Math.max(hiX,h.x)
       loZ=Math.min(loZ,h.y);hiZ=Math.max(hiZ,h.y)
     }
   }
   for(let i=0;i<hulls.length;i++){
     if(seen&(1<<i))continue
     const h=hulls[i]
     if(h.z===0&&h.w===0)continue
     h.set(0,0,0,0)
     sources[i].age.fill(LIFE)
     for(let j=0;j<RINGS;j++)rings[i*RINGS+j].set(0,0,1,0)
   }
   // Invalid bounds while unloaded prevent any fragment activity.
   limits.set(loX-4,loZ-4,hiX+4,hiZ+4)
 }
 return {update,waves,model}
}
