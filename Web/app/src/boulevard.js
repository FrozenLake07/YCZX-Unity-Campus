import {attribute,abs,select,smoothstep,sign,vec2,vec3,positionLocal,varying,mix,texture,sin,cos,positionGeometry} from 'three/tsl'
import {westRow,bend} from '../../webdata/avenue.mjs'

// Use the original world matrix, independent of compacted instance id or LOD.
// The fourth coordinate carries the shift in metres. A low fork at the
// lakeside and the roots near street lamps use the same depth & colour path.
export function site(out,slot,m,base){
 const x=m[base+12],y=m[base+13],z=m[base+14]
 const street=westRow(x,z)
 const bank=Math.abs(x-27.559)<.003&&Math.abs(z-217.034)<.003
 out[slot]=x
 out[slot+1]=z
 out[slot+2]=street?(z<155?1:-1):bank?2:0
 out[slot+3]=bank?y:bend(x,z)
}
export const stand=attribute('treeSite','vec4')
export const inAvenue=abs(stand.z).equal(1)
export function silhouette(m){
 const p=positionLocal
 const short=stand.x.lessThan(-79)
 const a=select(inAvenue,stand.w,0)
 const aim=p.z.sub(stand.y).mul(sign(a))
 const gate=smoothstep(6.2,select(short,8.14,9.15),p.y)
 const z=gate.mul(smoothstep(1.4,select(short,5.1,6.3),aim)).mul(a)
 const h=p.y.sub(stand.w)
 const fork=smoothstep(0,1.4,h).mul(smoothstep(1.4,3.05,h).oneMinus()).mul(-.51)
 const y=select(stand.z.equal(2),fork,0)
 m.positionNode=p.add(vec3(0,y,z))
}

// Grove.cginc works in Unity coordinates. Project the colours on the actual
// limbs, irrespective of texture page, view angle, season transition or LOD.
const height=attribute('pigment','vec4').w
const seed=sin(stand.x.mul(1.879).add(stand.y.mul(3.372))).mul(.5).add(.5)
function october(paint,p,variation){
 const inside=smoothstep(56,76,stand.x.negate())
 const wave=sin(stand.x.mul(.54).sub(stand.y.mul(.28)))
 const south=stand.z.lessThan(0)
 const blocks=mix(select(south,.865,.291),select(south,.478,.644),inside)
 const patch=sin(p.x.mul(1.23).add(p.y.mul(1.97)).add(seed.mul(3.1))).mul(sin(p.z.mul(-2.1).sub(p.y.mul(1.11))))
 const limb=sin(p.x.mul(.67).sub(p.y.mul(.87)).add(seed.mul(3.75))).mul(cos(p.z.mul(-.98).add(p.y.mul(.65))))
 const phase=blocks.add(mix(.124,.152,inside).mul(wave)).add(patch.mul(.31)).add(limb.mul(.138))
           .add(variation.sub(.5).mul(.33)).add(height.sub(.5).mul(.18))
 let leaf=mix(vec3(.048,.131,.024),vec3(.153,.209,.051),smoothstep(.01,.32,phase))
 leaf=mix(leaf,vec3(.548,.349,.053),smoothstep(.29,.52,phase))
 leaf=mix(leaf,vec3(.425,.137,.054),smoothstep(.53,.79,phase))
 leaf=mix(leaf,vec3(.309,.062,.048),smoothstep(.69,1.,phase))
 return mix(paint,leaf.mul(variation.mul(.302).add(.819).add(seed.mul(.083))),.879)
}

export function leafCover(base,env,slot){
 const p=positionLocal
 const edge=smoothstep(.36,.968,height)
 const variation=sin(p.x.mul(2.9).add(p.z.mul(3.53)).sub(p.y.mul(3.11))).mul(.313).add(seed.mul(.374)).add(.313)
 const reach=p.xz.sub(stand.xy).length()
 const top=edge.mul(.751).add(smoothstep(1.2,4.86,reach).mul(.249))
 const shell=mix(vec3(.453,.487,.701),vec3(1.106,1.054,.976),top)
 const dye=variation.mul(.302).add(.824)
 let paint=base
 if(slot===3){
   const autumn=env.seasons.equal(2).and(inAvenue)
   const tones=mix(base,vec3(.056,.109,.024),.216)
   const lime=mix(tones.mul(vec3(.791,.861,.936)),tones.mul(vec3(1.17,1.107,.951)),seed)
   // Young south-facing tips are yellow-green, while older northern
   // leaves and the underside are blue-green in the same D25 exposure.
   const south=stand.z.lessThan(0)
   const exposed=smoothstep(6.45,13.7,p.y).mul(.64).add(top.mul(.36))
   const chlorophyll=mix(lime,vec3(.071,.106,.047),.261)
   const tint=mix(vec3(.652,.774,1.146),vec3(1.279,1.20,.839),select(south,.95,.155))
   const sunlit=mix(vec3(.26,.297,.489),tint,exposed.mul(exposed).mul(.67).add(exposed.mul(.33)))
   const summer=select(inAvenue.and(env.seasons.lessThan(2)),chlorophyll.mul(sunlit),base)
   paint=select(autumn,october(base,p,variation),summer)
 }
 return varying(paint.mul(shell).mul(dye))
}
export function branches(map,pigment,uv,tag){
 const p=positionGeometry
 const grain=texture(map,uv).rgb
 const cross=texture(map,vec2(p.x.add(p.z).mul(1.33),p.y.mul(.741))).rgb
 const shade=varying(mix(.81,1.,smoothstep(.10,.75,height)).mul(seed.mul(.26).add(.873)))
 const bark=grain.mul(4.68).add(cross.mul(1.88)).add(vec3(.337,.351,.389))
 const wash=grain.mul(.634).add(cross.mul(.531)).add(vec3(.801,.826,.868))
 // Soft crown occlusion on the thin upper branches. A dark canopy
 // should not contain sunlit pale sticks on its shaded underside.
 const crown=varying(select(inAvenue,smoothstep(3.83,6.82,positionLocal.y).mul(.663).oneMinus(),1))
 const finish=select(tag.equal(1),wash,select(tag.equal(3),vec3(1),bark.mul(shade).mul(crown)))
 return pigment.mul(finish)
}
