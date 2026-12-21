import { decode, studyUV } from '../../webdata/decode.mjs'
import { blocks } from './blocks.js'
import { prepare } from './surface.js'

export async function readGeometry({payload,season,compact,snorm}){
  const draws=await decode(payload,{season})
  for(const d of draws)if(d.layer!==7){
    prepare(d,studyUV)
    if(compact)blocks(d)
    if(snorm&&d.layer!==5&&d.layer!==6&&d.kind!=='swan'&&d.normal){
      // Use normalized shorts in WebGL after all CPU surface calculations.
      // WebGPU keeps floats to meet the alignment of a 3-component attribute.
      const a=d.normal,v=new Int16Array(a.length)
      for(let i=0;i<a.length;i++)v[i]=Math.round(Math.max(-1,Math.min(1,a[i]))*32767)
      d.normal=v
    }
  }
  return draws
}
