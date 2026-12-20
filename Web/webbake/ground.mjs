// LuMing ground data is already in WebGPU image order (row 0 = south).
import { ClampToEdgeWrapping, LinearFilter, NoColorSpace, TextureLoader } from 'three/webgpu'
import { abs, clamp, float, floor, fract, int, ivec2, max, mix, normalWorldGeometry,
  positionWorld, smoothstep, step, texture, textureLoad, vec2, vec3 } from 'three/tsl'

export async function loadGround(mobile = false, base = './art/') {
  const url = base + (mobile ? 'ground-mobile.png' : 'ground.png')
  const map = await new TextureLoader().loadAsync(url)
  const n = mobile ? 2048 : 4096
  if (map.image.width !== n || map.image.height !== n) {
    map.dispose()
    throw new Error('Invalid ground atlas dimensions: ' + url)
  }
  map.name = url
  map.colorSpace = NoColorSpace
  map.flipY = map.premultiplyAlpha = map.generateMipmaps = false
  map.minFilter = map.magFilter = LinearFilter
  map.wrapS = map.wrapT = ClampToEdgeWrapping
  map.needsUpdate = true
  return map
}

// Returns unweighted contact and skylight visibility, plus the coverage to
// use when blending them with a neutral contact term and the 3D sky probe.
// allow = a float or float node, 0 for water, foliage, glass, movable items.
export function groundField(map, allow = 1, strict = true, p = positionWorld, up = normalWorldGeometry) {
  if (!map || allow === 0) return vec3(1, 1, 0)
  const n = map.image.width
  const uv = vec2(p.x.add(176), float(312).sub(p.z)).div(512)
  const inside = step(0, uv).mul(step(uv, vec2(1)))
  const gate = inside.x.mul(inside.y).mul(smoothstep(.57, .9, up.y)).mul(allow)
  const match = b => float(1).sub(smoothstep(.055, .137, abs(p.y.sub(b.mul(8).sub(2)))))
  if (!strict) {
    // Cheap single bilinear lookup. Only use on broad continuous surfaces.
    const sample = texture(map, uv).level(0)
    const rgb = sample.rgb.div(max(sample.a, .001))
    return vec3(rgb.rg, gate.mul(smoothstep(.4, .92, sample.a)).mul(match(rgb.b)))
  }
  // Test height BEFORE bilinear reduction. A weighted blend of a 4 m deck
  // and 0 m paving must never look like a valid 2 m stair or windowsill.
  const q = uv.mul(n).sub(.5)
  const origin = floor(q)
  const f = fract(q)
  const inv = vec2(1).sub(f)
  function tap(x, z, weight) {
    const coord = ivec2(clamp(origin.add(vec2(x, z)), vec2(0), vec2(n - 1)))
    const s = textureLoad(map, coord, int(0))
    return vec3(s.rg, 1).mul(s.a.mul(match(s.b)).mul(weight))
  }
  const sum = tap(0, 0, inv.x.mul(inv.y)).add(tap(1, 0, f.x.mul(inv.y)))
    .add(tap(0, 1, inv.x.mul(f.y))).add(tap(1, 1, f.x.mul(f.y)))
  return vec3(sum.xy.div(max(sum.z, .001)), gate.mul(smoothstep(.03, .78, sum.z)))
}

// Replace only the ground's coarse skylight channel. Avoid darkening it twice.
export function groundLighting(map, skyProbe, allow = 1, strict = true) {
  const data = groundField(map, allow, strict)
  return {
    sky: mix(skyProbe, data.y, data.z),
    ao: mix(float(1), data.x, data.z.mul(.68)),
    mask: data.z
  }
}

