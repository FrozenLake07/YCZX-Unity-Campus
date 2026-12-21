// LuMing mesh transport, version 1. No renderer or DOM dependency.
// All geometry has already been reflected into the usual Three.js world.
const f32 = new Float32Array(1), f32bytes = new Uint8Array(f32.buffer)
const little = new Uint8Array(new Uint16Array([1]).buffer)[0] === 1
const clamp = x => x < 0 ? 0 : x > 1 ? 1 : x
const mix = (a, b, x) => a + (b - a) * x
function smooth(a, b, x) {
  const u = clamp((x - a) / (b - a))
  return u * u * (3 - 2 * u)
}

const maple = [[120,47,45],[152,64,42],[98,61,37],[78,91,46]]
const willow = [[92,123,61],[81,130,66],[69,112,56],[118,144,74]]
const pads = [
  [116,163,50],[102,157,57],[74,131,63],[121,170,54],
  [154,189,70],[77,149,73],[68,121,53],[94,145,52],
  [85,138,59],[67,125,71],[96,147,69],[65,118,73],
  [46,101,62],[75,125,59],[89,144,71],[60,109,65]
]
const pods = {27:[131,94,29], 28:[255,218,102], 29:[252,182,21],
              31:[124,176,124], 34:[214,169,36]}
const card = [249,247,238], board = [46,81,67], sheet = [253,246,231]

// Local 17.6 chart from classroom176.py. Only these print materials use
// the atlas. Ceramic, metal, blinds and foliage keep their source pigments.
export function studyUV(draw) {
  const c=draw.rgba
  if (!c) return null
  let uv=null
  for (let i=0;i<c.length;i+=4) {
    const tag=c[i+3]
    if (!((tag>=204 && tag<=207)||(tag>=216 && tag<=218))) continue
    if (!uv) uv=new Float32Array(c.length/2)
    const width=tag===204 ? 1024 : tag===206 ? 2048 : 512
    const height=width===512 && tag!==207 ? 640 : 768
    const x=(tag===207 ? 2048 : 0)+c[i+2]*width
    const y=tag===204 ? 2560 : tag===206 || tag===207 ? 3328 : (tag===205 ? 3 : tag-216)*640
    uv[i/2]=(x+6+(width-12)*c[i]/255)/4096
    uv[i/2+1]=1-(y+6+(height-12)*(1-c[i+1]/255))/4096
  }
  return uv
}

// A neutral unlit fallback for packed shader charts. The untouched RGBA still
// contains the original parameters, including the material in byte four.
export function pigmentRGB(rgba, layer, season = 0) {
  if (rgba == null) return null
  const rgb = new Uint8Array((rgba.length / 4) * 3)
  for (let i = 0, j = 0; i < rgba.length; i += 4, j += 3) {
    const tag = rgba[i + 3]
    let r = rgba[i], g = rgba[i + 1], b = rgba[i + 2]
    if (tag >= 183 && (layer <= 4 || layer === 8 || (layer >= 21 && layer <= 25))) {
      const u = r / 255, v = g / 255, q = b / 255
      const side = Math.abs(v * 2 - 1)
      if (tag === 183 || tag === 187) {
        const tones = tag === 183 ? maple : willow
        ;[r, g, b] = tones[Math.round(3 * q)]
      } else if (tag === 185) {
        const id = b
        if (id < 16) {
          ;[r, g, b] = pads[id]
        } else if (id < 25) {
          const s = Math.abs(u * 2 - 1)
          const rose = clamp(id === 24 ? .308 + .71*v + .074*s
            : .045 + .68*Math.pow(v, 1.57) + .149*s)
          const white = .283 * (1 - s) * Math.sin(v * Math.PI)
          r = mix(mix(255, id === 24 ? 217 : 236, rose), 255, white)
          g = mix(mix(239, id === 24 ? 37 : 67, rose), 249, white)
          b = mix(mix(204, id === 24 ? 142 : 152, rose), 239, white)
        } else if (id === 25 || id === 35) {
          r = mix(126,206,v); g = mix(157,147,v); b = mix(58,143,v)
        } else if (id === 26) {
          r = mix(213,255,v); g = mix(146,222,v); b = mix(35,54,v)
        } else if (pods[id]) {
          ;[r, g, b] = pods[id]
        } else if (id === 32 || id === 33) {
          r = mix(152,102,v*.75); g = mix(177,147,v*.75); b = mix(67,50,v*.75)
        } else {
          r = mix(68, id === 30 ? 114 : 140, v)
          g = mix(101, id === 30 ? 152 : 163, v)
          b = mix(42, id === 30 ? 62 : 64, v)
        }
      } else if (tag === 197) {
        const pink = q > .375, hue = clamp(pink ? (q - .412) * 1.92 : q * 3.22)
        const dilute = .182 + .818 * smooth(.025, .572, u + .062 * side)
        const light = smooth(.67, .98, u) * (.155 + .056 * hue)
        r = mix(mix(pink ? 177 : 207, 255, dilute), 255, light)
        g = mix(mix(pink ? 63 : 138, pink ? 235-83*hue : 252-24*hue, dilute), 249, light)
        b = mix(mix(pink ? 93 : 123, pink ? 242-53*hue : 237-7*hue, dilute), 239, light)
      } else if (tag === 198 || tag === 200) {
        const t = clamp(.24 + q * .72 - .34 * side)
        const w = smooth(.847, .97, q) * .72, fall = season === 2 ? .63 : 0
        r = mix(mix(88 + 80*t, 157, w), 193, fall)
        g = mix(mix(124 + 64*t, 113, w), 113, fall)
        b = mix(mix(41 + 27*t, 63, w), 49, fall)
      } else if (tag === 190 || tag === 191 || (tag >= 216 && tag <= 218)) {
        ;[r,g,b] = card
      } else if (tag >= 204 && tag <= 207) {
        ;[r,g,b] = tag === 205 || tag === 207 ? sheet : board
      }
    }
    rgb[j] = Math.round(r); rgb[j+1] = Math.round(g); rgb[j+2] = Math.round(b)
  }
  return rgb
}

function bytesOf(source) {
  if (ArrayBuffer.isView(source)) {
    return new Uint8Array(source.buffer, source.byteOffset, source.byteLength)
  }
  if (source instanceof ArrayBuffer) return new Uint8Array(source)
  throw new TypeError("Expected an ArrayBuffer or typed byte view")
}

export async function unpack(source) {
  const b = bytesOf(source)
  // Also valid when a static server has applied Content-Encoding: gzip.
  if (b[0] !== 0x1f || b[1] !== 0x8b) return b
  if (typeof DecompressionStream === "function" && typeof Blob.prototype.stream === "function") {
    let decoder
    try { decoder = new DecompressionStream("gzip") } catch {}
    if (decoder) {
      const s = new Blob([b]).stream().pipeThrough(decoder)
      return new Uint8Array(await new Response(s).arrayBuffer())
    }
  }
  // Embedded browsers may expose WebGL 2 without the Compression Streams API.
  const { gunzipSync } = await import("three/addons/libs/fflate.module.js")
  return gunzipSync(b)
}

export async function decode(source, options) {
  return decodeRaw(await unpack(source), options)
}

export async function decodeIndex(source) {
  const data = JSON.parse(new TextDecoder().decode(await unpack(source)))
  if (data.version !== 1 || !Array.isArray(data.files)) throw new Error("Unknown LuMing index")
  return data
}

function expect(ok, message = "Corrupt LuMing mesh") {
  if (!ok) throw new Error(message)
}

function recordSize(r) {
  const {layer, nv, nf, nr, unit, origin, xyz, ix, uv, aux, painted} = r
  expect([layer,nv,nf,nr,unit,ix,uv,aux].every(Number.isSafeInteger))
  expect(nv > 0 && nv <= 3000000 && nf > 0 && nf <= 4000000 && nr >= 0 && nr <= 1200000)
  expect(ix >= 1 && ix <= 4 && uv >= 0 && uv <= 4 && aux >= 0 && aux <= 4)
  expect(unit === 32768 || unit === 65536)
  expect(origin.length === 3 && origin.every(Number.isSafeInteger))
  expect(xyz.length === 3 && xyz.every(w => Number.isInteger(w) && w > 0 && w <= 4))
  const uvFloats = uv === 4 && (layer === 26 || layer === 27) ? 1 : uv
  return nv * (xyz[0]+xyz[1]+xyz[2] + (r.color ? 4 : 0) + (layer === 7 ? 0 : 2) +
               4*(uvFloats+aux)) + nf*3*ix + nr*(painted ? 60 : 48)
}

export function decodeRaw(source, {rgb = true, season = 0} = {}) {
  const bytes = bytesOf(source)
  expect(bytes.byteLength >= 12 && bytes.byteLength <= 192 * 1024 * 1024)
  const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength)
  expect(view.getUint32(0, false) === 0x4c4d5731, "Unknown LuMing geometry magic")
  const header = view.getUint32(4, true), length = view.getUint32(8, true)
  let p = 12 + header
  expect(header <= 1 << 20 && p + length === bytes.length, "Incorrect payload size")
  const records = JSON.parse(new TextDecoder().decode(bytes.subarray(12, p)))
  expect(Array.isArray(records) && records.length > 0 && records.length <= 1024)
  expect(records.reduce((n, r) => n + recordSize(r), 0) === length, "Unexpected streams")

  function integer(out, n, width, offset, stride, base, scale, indexLimit = 0) {
    let acc = 0
    const mask = width === 4 ? -1 : (1 << (8 * width)) - 1
    for (let i = 0, j = offset; i < n; i++, j += stride) {
      let v = bytes[p+i]
      if (width > 1) v |= bytes[p+n+i] << 8
      if (width > 2) v |= bytes[p+2*n+i] << 16
      if (width > 3) v |= bytes[p+3*n+i] << 24
      acc = ((acc + v) & mask) >>> 0
      if (indexLimit && acc >= indexLimit) throw new Error("Out-of-bounds triangle index")
      out[j] = (base + acc) * scale
    }
    p += width * n
  }

  // The unshuffled stream is column-major, each channel has n entries.
  function floats(n, d, out = new Float32Array(n*d), stride = d, channels = null) {
    const count = n*d
    let k = 0
    for (let channel = 0; channel < d; channel++) {
      const offset = channels ? channels[channel] : channel
      for (let i = 0, j = offset; i < n; ++i, ++k, j += stride) {
        for (let w = 0; w < 4; ++w) f32bytes[little ? w : 3-w] = bytes[p+w*count+k]
        out[j] = f32[0]
      }
    }
    p += 4 * count
    return out
  }

  const result = []
  for (const r of records) {
    const {layer,kind,slot,nv,nf,nr,xyz,ix,origin,unit,bounds,local} = r
    const position = new Float32Array(nv*3)
    for (let j = 0; j < 3; j++) integer(position, nv, xyz[j], j, 3, origin[j], 1/unit)
    let rgba = null
    if (r.color) {
      rgba = new Uint8Array(nv*4)
      for (let j = 0; j < 4; j++) {
        for (let i = 0; i < nv; i++) rgba[i*4+j] = bytes[p++]
      }
    }
    let normal = null
    if (layer !== 7) {
      normal = new Float32Array(nv*3)
      for (let i = 0; i < nv; i++) {
        let x = view.getInt8(p+i)/127, y = view.getInt8(p+nv+i)/127
        const z = 1 - Math.abs(x) - Math.abs(y)
        if (z < 0) {
          const a = (1 - Math.abs(y)) * (x < 0 ? -1 : 1)
          y = (1 - Math.abs(x)) * (y < 0 ? -1 : 1)
          x = a
        }
        const inv = 1 / Math.sqrt(x*x + y*y + z*z)
        normal[3*i] = x*inv; normal[3*i+1] = y*inv; normal[3*i+2] = z*inv
      }
      p += 2*nv
    }
    let uv = null
    if (r.uv === 4 && (layer === 26 || layer === 27)) {
      uv = floats(nv, 1, new Float32Array(nv*4), 4, [3])
      for (let i = 0; i < nv; i++) {
        uv[4*i] = normal[3*i]; uv[4*i+1] = normal[3*i+1]; uv[4*i+2] = normal[3*i+2]
      }
    } else if (r.uv) {
      uv = floats(nv, r.uv)
    }
    const aux = r.aux ? floats(nv, r.aux) : null
    const index = nv <= 65536 ? new Uint16Array(nf*3) : new Uint32Array(nf*3)
    integer(index, nf*3, ix, 0, 1, 0, 1, nv)
    let matrices = null
    if (nr) {
      matrices = floats(nr, 12, new Float32Array(nr*16), 16,
                        [0,4,8,12,1,5,9,13,2,6,10,14])
      for (let j = 15; j < matrices.length; j += 16) matrices[j] = 1
    }
    const paint = r.painted ? floats(nr, 3) : null
    result.push({layer,kind,slot,position,normal,rgba,rgb:rgb ? pigmentRGB(rgba, layer, season) : null,
                 uv,uvDim:r.uv,aux,auxDim:r.aux,index,matrices,paint,bounds,local})
  }
  expect(p === bytes.byteLength, "Trailing LuMing stream data")
  return result
}
