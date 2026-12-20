// One compact, generated chart for each LuMing broadleaf family. No external texture.
import {DataTexture,LinearFilter,LinearMipmapLinearFilter,RGBAFormat} from 'three/webgpu'
import {texture,select} from 'three/tsl'
import {leafMask} from './blade_shape.mjs'

const textures=new Map()
export function leafTexture(slot){
  if(textures.has(slot))return textures.get(slot)
  const {data,size}=leafMask(slot)
  const t=new DataTexture(data,size,size,RGBAFormat)
  t.magFilter=LinearFilter
  t.minFilter=LinearMipmapLinearFilter
  t.generateMipmaps=true
  t.needsUpdate=true
  t.name='LuMing leaf '+slot
  textures.set(slot,t)
  return t
}

export function finishBlade(material,slot,face,base){
  const shaped=face.z.greaterThan(.5).and(face.w.round().equal(3))
  const blade=texture(leafTexture(slot),face.xy)
  material.opacityNode=select(shaped,blade.a,1)
  material.alphaTest=.405
  return select(shaped,base.mul(blade.rgb.mul(1.5)),base)
}
