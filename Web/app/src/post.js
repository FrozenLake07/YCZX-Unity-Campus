import * as T from 'three/webgpu'
import { smaa } from 'three/addons/tsl/display/SMAANode.js'
import { fxaa } from 'three/addons/tsl/display/FXAANode.js'
import { pass, vec4, vec3, float, mix, length, screenUV, smoothstep, uniform, max, mrt, output, normalView } from 'three/tsl'
import { ao } from 'three/addons/tsl/display/GTAONode.js'
import { denoise } from 'three/addons/tsl/display/DenoiseNode.js'

export function printView(renderer,scene,camera,mobile){
 if(mobile||!renderer.backend.isWebGPUBackend)return {render:()=>renderer.render(scene,camera)}
 const frame=pass(scene,camera)
 const mode=__QA__?new URLSearchParams(location.search).get('filter')||'fxaa':'fxaa'
 const beauty=frame.getTextureNode('output')
 const color=mode==='smaa'?smaa(beauty):mode==='fxaa'?fxaa(beauty):beauty
 const depth=frame.getTextureNode('depth')
 const occlusion=ao(depth,null,camera)
 occlusion.resolutionScale=.82
 occlusion.radius.value=.558
 occlusion.thickness.value=.366
 occlusion.samples.value=16
 occlusion.scale.value=1.62
 if(__QA__){
   const values=new URLSearchParams(location.search).get('ao')?.split(',').map(Number)
   if(values?.length===5){
     const [res,radius,thickness,samples,scale]=values
     occlusion.resolutionScale=res
     occlusion.radius.value=radius
     occlusion.thickness.value=thickness
     occlusion.samples.value=samples
     occlusion.scale.value=scale
   }
 }
 const field=occlusion.getTextureNode()
 const blur=denoise(field,depth,null,camera)
 blur.radius.value=3
 const fade=length(screenUV.sub(.5))
 const vignette=float(1).sub(smoothstep(.27,.77,fade).mul(.088))
 const sceneLight=color.rgb.mul(mix(.39,1,blur.r)).mul(vignette)
 const pipeline=new T.RenderPipeline(renderer)
 pipeline.outputNode=vec4(sceneLight,1)
 if(__QA__){
   if(mode==='field')pipeline.outputNode=vec4(vec3(blur.r),1)
   if(mode==='raw')pipeline.outputNode=vec4(vec3(field.r),1)
   if(mode==='none')pipeline.outputNode=vec4(beauty.rgb.mul(vignette),1)
 }
 return {render:()=>pipeline.render(),occlusion,blur,frame}
}
