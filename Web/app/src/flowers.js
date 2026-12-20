// Botanical draws use the original organ coordinates, not the projection for
// paving. Leave the wall/floor lighting and its interior lookups out of these
// densely overlapping fragments. All colour operations after decode are linear.
import {MeshLambertNodeMaterial,DoubleSide} from 'three/webgpu'
import {attribute,abs,atan,cameraPosition,dot,float,fract,fwidth,max,mix,normalWorld,positionWorld,
        select,sin,smoothstep,texture,vec2,vec3} from 'three/tsl'
const paper=attribute('survey','vec4')
const paint=attribute('pigment','vec4').rgb.pow(2.2)
const tag=paper.w.round(),p=positionWorld
const width=max(fwidth(paper.x),fwidth(paper.y))
const fine=float(1).sub(smoothstep(.014,.067,width))
function line(x,spread,r){
 const a=spread.clamp(.0001,.52)
 const dst=abs(fract(x.add(.5)).sub(.5))
 return float(1).sub(smoothstep(float(r).sub(a),a.add(r),dst)).mul(float(1).sub(smoothstep(.28,.46,spread)))
}
function orchard(maps,env){
 const cherry=tag.equal(197)
 const leaves=tag.equal(198).or(tag.equal(200))
 const flower=cherry.or(tag.equal(34)).or(tag.equal(195))
 const blade=leaves.or(tag.equal(187)).or(tag.equal(183))
 const stem=tag.equal(199).or(tag.equal(193))
 const u=select(leaves.or(cherry),paper.x,paper.y)
 const v=select(leaves.or(cherry),paper.y,paper.x).mul(2).sub(1)
 const phase=u.sub(abs(v).mul(.241)).add(v.mul(v).mul(.052)).mul(8).add(paper.z.mul(.00203))
 const side=line(phase,width.mul(7),.024)
 const centre=float(1).sub(smoothstep(.009,width.mul(1.91).add(.029),abs(v)))
 const sinew=side.mul(.31).add(centre.mul(.74)).mul(fine)
 const fan=v.div(u.mul(1.76).add(.135)).mul(7.2).add(paper.z.mul(.01541))
    .add(sin(u.mul(22).add(paper.z.mul(.067))).mul(.082))
 const petal=line(fan,width.mul(7.3),.035).add(line(fan.mul(2.12).add(u.mul(.67)),width.mul(17),.021).mul(.49))
    .mul(fine).mul(smoothstep(.05,.32,u))
 const veinTint=vec3(.49,.62,.164)
 let b=select(cherry,paint.mul(vec3(1).sub(vec3(.037,.114,.069).mul(petal))),paint)
 b=select(blade,mix(paint,veinTint,sinew.mul(.52)),b)
 const late=env.seasons.equal(2)
 const ochre=vec3(.479,.152,.029).mul(paint.g.mul(1.18).add(.62))
 b=select(late.and(leaves.or(tag.equal(187))),mix(b,ochre,.69),b)
 const grain=texture(maps.bark,vec2(p.z.add(p.x).mul(1.31),p.y.mul(1.67))).g
 b=select(stem,paint.mul(grain.mul(3.1).add(.596)),b)
 const strength=select(stem,.027,select(cherry,.45,select(flower,.334,.224)))
 return {b,stem,flower,strength}
}
function nelumbo(){
 const n=paper.z.round()
 const pad=n.lessThan(16),flower=n.greaterThanEqual(16).and(n.lessThan(25))
 const xy=paper.xy.mul(2).sub(1),r=xy.length().max(.026)
 const angle=atan(xy.y,xy.x.add(1e-7))
 const rays=select(n.lessThan(8),20,16)
 const spoke=angle.mul(.15915494).mul(rays)
 const span=width.mul(rays).mul(.337).div(r)
 const vein=line(spoke,span,.022).mul(smoothstep(.048,.213,r))
 const weave=line(spoke.mul(3).add(r.mul(3.93)),span.mul(3),.035).mul(.129)
 const tint=vein.mul(.29).add(weave).add(float(1).sub(smoothstep(.025,.143,r)).mul(.39))
 const padTint=mix(paint,vec3(.593,.634,.199),tint)
 const stripe=line(xy.x.mul(5.5).add(xy.x.mul(xy.y).mul(1.3)),width.mul(11),.04)
 const rose=paint.mul(vec3(1).sub(stripe.mul(vec3(.023,.093,.037)).mul(fine)))
 const b=select(pad,padTint,select(flower,rose,paint))
 return {b,stem:n.greaterThanEqual(25),flower,strength:select(flower,.456,.214)}
}
export function flowerMaterial(maps,env,d){
 const m=new MeshLambertNodeMaterial({side:DoubleSide})
 const {b,stem,flower,strength}=d.kind==='lotus'?nelumbo():orchard(maps,env)
 const n=normalWorld
 const back=dot(n,env.sunDir).negate().saturate()
 const angle=dot(p.sub(cameraPosition).normalize(),env.sunDir).saturate()
 const veil=float(1).sub(env.air.cloud.mul(.86))
 const transmit=back.mul(.68).add(angle.mul(angle).mul(.38)).mul(veil)
 const glow=mix(vec3(1.09,1.07,.766),vec3(1.056,.984,1.01),select(flower,1,0))
 const snow=env.air.snow.mul(smoothstep(.14,.97,n.y)).mul(select(stem,.33,.481))
 const wet=float(1).sub(env.air.wet.mul(.119))
 m.colorNode=mix(b.mul(wet).mul(.944),vec3(.728,.766,.819),snow)
 m.emissiveNode=b.mul(glow).mul(strength).mul(transmit.add(.536)).mul(env.outdoor)
 return m
}
