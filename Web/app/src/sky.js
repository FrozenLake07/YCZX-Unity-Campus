import * as T from 'three/webgpu'
import { climate } from './climate.js'
import { uniform, texture, equirectUV, float, vec2, vec3, positionWorld, cameraPosition,
         normalize, dot, mix, max, min, smoothstep, pow, clamp } from 'three/tsl'

const settings=[
 // Direction towards the sun, direct, diffuse, sky, bounce, fog.
 [[  .82,.32,.43],3.04,1.34,0xffdfb1,0xc5daff,0xd7bbb2,0xf5dec8,.0069,.62],
 [[  .51,.90,.54],2.53,2.14,0xfff2da,0xd5e5ff,0xe1d4c8,0xd6e3f1,.00405,1],
 [[ -.84,.31,.3],3.06,1.25,0xffcd99,0xc8d9ff,0xdcb9a1,0xffe2d4,.00645,.57],
 [[ -.82,.13,.5],.36,.71,0xffbf94,0xa5b8df,0x8887aa,0x7b869f,.0078,.14]
]
export function environment(renderer,scene,maps,mobile,efficient=false){
 const weather=climate(maps.shelter)
 const sun=new T.DirectionalLight()
 const sky=new T.HemisphereLight()
 const outdoor=uniform(1),sunDir=uniform(new T.Vector3()),warmth=uniform(new T.Color()),horizon=uniform(new T.Color()),artificial=uniform(1)
 const seasons=uniform(0),clock=uniform(0)
 scene.add(sun,sun.target,sky)
 scene.fog=new T.FogExp2(0xdce8f1,.005)
 const box=mobile?34:55
 sun.castShadow=true
 const s=sun.shadow
 s.mapSize.setScalar(mobile?1024:2048)
 Object.assign(s.camera,{near:1,far:197,left:-box,right:box,top:box,bottom:-box})
 s.camera.updateProjectionMatrix()
 s.normalBias=.041
 s.bias=-.00016
 s.radius=1.3
 renderer.shadowMap.enabled=true
 renderer.shadowMap.type=T.PCFShadowMap
 s.autoUpdate=false
 const domeMaterial=new T.MeshBasicNodeMaterial({side:T.BackSide,depthWrite:false,fog:false})
 const heading=normalize(positionWorld.sub(cameraPosition))
 const sample=texture(maps.sky,equirectUV(vec3(heading.x,heading.y.max(.018),heading.z)).mul(vec2(1,2)).sub(vec2(0,1))).rgb
 const falloff=smoothstep(-.08,.82,heading.y)
 const air=mix(vec3(.951,1.049,1.155),vec3(.185,.453,.871),falloff)
 const colour=mix(sample.mul(vec3(.951,1.,1.08)).mul(1.014),air,.383).mul(outdoor)
 const scatter=pow(max(dot(heading,sunDir),0),7)
 const tint=mix(horizon,mix(colour,min(colour.mul(warmth).mul(1.2),vec3(6)),float(1).sub(outdoor)),smoothstep(-.04,.36,heading.y))
 const cover=weather.cloud, airMass=weather.haze
 const cloudColour=dot(sample.min(vec3(2.8)),vec3(.225,.688,.087))
 const veiled=mix(vec3(.351,.414,.52),vec3(.931,.94,.967),
     smoothstep(.26,1.46,cloudColour)).mul(outdoor)
 const cloudy=mix(horizon,veiled,smoothstep(-.07,.433,heading.y))
 const sunFlare=warmth.mul(scatter).mul(.27).add(warmth.mul(pow(max(dot(heading,sunDir),0),1900)).mul(5))
 domeMaterial.colorNode=mix(mix(tint,cloudy,cover),horizon,airMass.mul(.72))
   .add(sunFlare.mul(float(1).sub(cover).pow(2.84)))
 const dome=new T.Mesh(new T.SphereGeometry(575,40,22),domeMaterial)
 dome.frustumCulled=false
 dome.renderOrder=100
 scene.add(dome)
 let lightKey='',stateKey='',airDensity=.004
 const focus=new T.Vector3(),lastPos=new T.Vector3(1e4,1e4,1e4)
 const neutral=new T.Color(0xdce1e6),cool=new T.Color(0xacbacd), mist=new T.Color(0xe8e8e3)
 const reflected=new T.Color(0xb8bcc3)
 let time=1,season=0
 function change(light,leaves,skyMode=weather.mode){
   time=light;season=leaves
   sunDir.value.fromArray(settings[time][0]).normalize()
   seasons.value=season
   weather.selectSky(skyMode)
   lightKey=time+':'+season
 }
 function relate(camera,dt){
   weather.step(dt,camera.position)
   const [,beam,fill,sunColor,skyColor,bounce,haze,density,illum]=settings[time]
   const veil=weather.cloud.value,mass=weather.haze.value
   const snow=weather.snow.value,wet=weather.rain.value
   sun.intensity=beam*(season===3?.94:1)*(1-.949*veil)
   warmth.value.setHex(sunColor).lerp(neutral,veil*.699)
   sun.color.copy(warmth.value)
   outdoor.value=illum*(1-.337*veil+.18*snow-.081*wet)
   artificial.value=(time===3?2.1:1)+.239*veil+.068*wet
   sky.intensity=fill*(1+.116*veil-.22*wet+.13*snow)
   sky.color.setHex(skyColor).lerp(neutral,veil*.685)
   sky.groundColor.setHex(bounce).lerp(reflected,veil*.642)
   horizon.value.setHex(haze).lerp(cool,.72*veil).lerp(mist,.62*mass+.13*snow)
   if(time===3)horizon.value.multiplyScalar(.44)
   horizon.value.multiplyScalar(1-.228*wet)
   scene.fog.color.copy(horizon.value)
   airDensity=density*(season===3?1.12:1)*.87+veil*.00183+mass*.0185+wet*.0022
   renderer.toneMappingExposure=(time===3?1.08:.99)*(1+veil*.042)
 }
 function update(camera,compositionChanged=false,dt=0){
   relate(camera,dt)
   dome.position.copy(camera.position)
   // Retain contrast along the shaded west avenue. A continuous envelope
   // avoids a snap at the gate. Mist, snow and rain retain their full range.
   const ease=T.MathUtils.smoothstep
   const grove=ease(camera.position.x,-149,-108)*(1-ease(camera.position.x,1,28))*
     (1-ease(Math.abs(camera.position.z-154.92),6,17))*(1-ease(camera.position.y,6,21))
   scene.fog.density=airDensity*(1-.43*ease(camera.position.y,18,126))*(1-.48*grove*(1-weather.haze.value)*(1-weather.rain.value)*(1-weather.snow.value))
   // A small camera pan must not replace the directional light's shadow
   // window, especially when looking across a sunlit window from inside.
   focus.copy(camera.position)
   focus.y=Math.max(3,Math.min(focus.y,19))
   if(focus.distanceToSquared(lastPos)>4||stateKey!==lightKey||compositionChanged){
     if(focus.distanceToSquared(lastPos)>4||stateKey!==lightKey){
       lastPos.copy(focus)
       // Move the shadow window in whole light-space texels. Sliding
       // fractions of pixels make grout, railings and leaves crawl.
       const right=new T.Vector3().crossVectors(sun.up,sunDir.value).normalize()
       const top=new T.Vector3().crossVectors(sunDir.value,right).normalize()
       const texel=box*2/s.mapSize.x
       for(const axis of [right,top,sunDir.value]){
         const v=focus.dot(axis)
         focus.addScaledVector(axis,Math.round(v/texel)*texel-v)
       }
       sun.target.position.copy(focus)
       sun.position.copy(focus).addScaledVector(sunDir.value,103)
       sun.target.updateMatrixWorld()
       sun.updateMatrixWorld()
       stateKey=lightKey
     }
     s.needsUpdate=true
   }
 }
 const turf=uniform(new T.Vector4(0,0,0,10))
 return {turf,lodTime:uniform(0),coverage:renderer.backend.isWebGPUBackend&&renderer.samples>1&&(!__QA__||!location.search.includes("plain=1")),air:weather,sun,sky,seasons,sunDir,artificial,outdoor,horizon,warmth,clock,change,update}
}
