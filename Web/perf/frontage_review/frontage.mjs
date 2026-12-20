// LuMing 17.6. Frontage finishes for Three r187 and WebGPU.
// Inputs are the existing linear tints / array samples in architecture().
// The only additional fetch uses a scalar from the existing meadow layer.
// Channel amplitudes were checked against the Web build after sRGB decoding.
import { Fn, If, abs, clamp, dot, float, floor, fract, fwidth, int, max, min,
  mix, normalize, sign, smoothstep, step, texture, vec2, vec3, vec4,
  positionWorld, normalWorldGeometry, normalView, cameraViewMatrix, faceDirection
} from 'three/tsl'

const p = positionWorld
const n = normalWorldGeometry
const plan = vec2(p.x, p.z.negate())                 // Unity XZ, metres
const sideX = abs(n.x).greaterThan(abs(n.z))
const vertical = vec2(select(sideX, plan.y, plan.x), p.y)
const metric = select(abs(n.y).greaterThan(.707), plan, vertical)
const within = (x, lo, hi) => x.greaterThan(lo).and(x.lessThan(hi))
const one = float(1)
const fade = (lo, hi, d) => one.sub(smoothstep(lo, hi, d))
// Use a native scalar mix for cheap, finite operands. TSL select() currently
// lowers to duplicate control-flow blocks when reused across output nodes.
function select(when, yes, no) { return mix(no,yes,float(when)) }
const footprint = q => max(fwidth(q), vec2(.0001))
const max2 = v => max(v.x,v.y)
const randomCell = id => {
  const a = fract(id.xyx.mul(vec3(.1031,.1371,.1417)))
  const h = a.add(dot(a,a.yzx.add(33.33)))
  return fract(h.xxy.add(h.yxx).mul(h.zyx))
}

// Filter a 2w metre seam across the physical pixel footprint. In particular,
// distant subpixel grout must not become half-black or retain a dark moire.
function joint(d, half, px, pitch) {
  const f = px.mul(.55)
  const edge = d.abs().sub(half)
  const occupied = f.sub(edge).div(f.mul(2)).saturate()
  const coverage = min(occupied, vec2(half).div(f))
  return mix(coverage, vec2(half).mul(2).div(pitch), smoothstep(vec2(.4),vec2(.98),px.div(pitch)))
}

// The five short relief courses are actual geometry on a flat guide strip.
// Match the panel spacing to boundary176.roads(), including the studded ends.
function panel(value, start, end) {
  const length = end - start
  const pitch = (length-1.28)/Math.round((length-1.28)/.32)
  const along = value.sub(start)
  const d = along.sub(.64).mul(.32/pitch).add(.64)
  return select(along.lessThan(.64), along, select(along.greaterThan(length-.64), value.sub(end), d))
}
function lanePoint(west) {
  const s = select(p.x.lessThan(0), panel(p.x,-164.0515,-14),panel(p.x,14,317.665))
  const w = select(plan.y.lessThan(-163),panel(plan.y,-292.5,-163),panel(plan.y,-145.5,69))
  const turn = select(p.x.lessThan(-165.84), p.x.add(166.16), p.x.add(165.84).mul(.32*6/1.7885))
  const corner = plan.y.add(294.84).mul(.32*7/2.34)
  return select(west,vec2(select(plan.y.lessThan(-292.5),corner,w),p.x.add(166.16)),
    vec2(select(p.x.lessThan(-164.0515),turn,s),plan.y.add(295.16)))
}

function courses(tag) {
  const wall = tag.equal(226).or(tag.equal(227))
  const pier = tag.equal(227)
  const guide = tag.equal(230)
  const west = p.x.lessThan(-164.04).and(plan.y.greaterThan(-294.84))
  const walk = select(west,plan.yx,plan)
  // Derive before shifting odd courses or quantising a slab address.
  const px = footprint(select(wall,vertical,walk))
  const pitch = select(wall,select(pier,vec2(.0733,.257),vec2(.231,.106)),
    select(guide,vec2(.32),vec2(.108,.216)))
  const a = walk.add(vec2(.024,.053))
  const bond = a.add(vec2(0,fract(floor(a.x.div(.108)).mul(.5)).mul(.216)))
  const q = select(wall,vertical.add(vec2(.048,.065)),select(guide,lanePoint(west),bond))
  const tile = q.div(pitch)
  const d = fract(tile.add(.5)).sub(.5).mul(pitch)
  const width = select(wall,vec2(.0013,.0014),select(guide,vec2(.00165),vec2(.00175)))
  const band = joint(d,width,px,pitch)
  const lip = joint(d,width.add(.0027),px,pitch).sub(band)
  const slope = sign(d).mul(lip).mul(vec2(.013).div(px).saturate())
  return { wall,guide,west,px,shade:max2(band),lip:max2(lip),slope,tile }
}

// This normal uses the original geometric normal everywhere except a few
// millimetres either side of the tile joints. It has no texture fetch.
function cutNormal(k, cut) {
  const { wall,west,slope } = cut
  const walk = k.equal(229).or(k.equal(230))
  const g = select(west,slope.yx,slope)
  const upright = select(sideX,vec3(0,slope.y,slope.x.negate()),vec3(slope.x,slope.y,0))
  const flat = vec3(g.x,0,g.y.negate())
  const grad = select(wall, upright.mul(.24), select(walk, flat.mul(.205), vec3(0)))
  const v = cameraViewMatrix.mul(vec4(grad,0)).xyz
  return normalize(normalView.sub(v.mul(faceDirection)))
}

function leafTone(q, px) {
  const seed = randomCell(floor(q))
  const st = fract(q).sub(.5).add(seed.xy.sub(.5).mul(.079))
  const rot = seed.xy.sub(.5)
  const axis = normalize(rot.add(vec2(select(rot.x.lessThan(0),-.083,.083),0)))
  const ov = vec2(dot(st,axis),dot(st,vec2(axis.y.negate(),axis.x))).mul(vec2(2.24,seed.y.mul(1.26).add(3.22)))
  const aa = clamp(px.mul(2.5),.085,.49)
  const ellipse = fade(float(.631).sub(aa),aa.add(.947),dot(ov,ov)).mul(fade(.405,.498,max2(abs(st))))
  const midrib = fade(.032,px.mul(1.63).add(.069),abs(ov.y))
  const blade = seed.z.mul(.48).add(1.096).sub(abs(ov.y).mul(.28)).add(midrib.mul(.17))
  return mix(one,mix(float(.499),blade,ellipse),fade(.235,.917,px))
}

export function frontage({maps,tag,pigment,base,cover,roughness}) {
  const k = tag
  const cut = courses(k)
  const ax = abs(p.x)
  const gate = within(plan.y,-292.519,-282.245).and(within(ax,8.58,37.19)).and(within(p.y,-.37,.633))
  const strip = within(plan.y,-290.987,-289.247).and(ax.greaterThan(37.3)).and(within(p.y,-.513,.321))
  const hedge = gate.or(strip).and(k.equal(12).or(k.equal(208)))
  const side = plan.y.add(290.12)
  const apron = vec2(ax,plan.y.add(292.443)).add(vec2(.866,1.027).mul(p.y.sub(.35)))
  const edge = vec2(p.x.add(side.mul(.096)),side.add(p.y.sub(.062).mul(clamp(side.mul(-2.28),-1,1))))
  const wrap = select(gate,apron,edge)
  const uv = select(hedge,wrap.mul(vec2(.651,.731)),metric.mul(vec2(.549,.613))).add(.342)
  const micro = texture(maps.bank,uv).depth(int(8)).rgb
  const east = k.equal(0).and(within(p.x,321.2,341)).and(within(p.y,-.494,-.490))
    .and(n.y.greaterThan(.77)).and(within(pigment.x,.128,.139))
  const paints = k.equal(41).or(k.equal(231))
  const brick = k.equal(229).or(k.equal(230))
  const path = brick.or(k.equal(231))
  const paving = k.equal(2).or(k.equal(211)).or(east).or(k.equal(41))
  const wall = cut.wall
  const stone = k.equal(210)
  const soil = k.equal(35).and(within(p.x,-169.2,-164)).and(p.y.lessThan(-.31))
  const target = Fn(() => {
    // Keep implicit derivatives and texture reads outside material-dependent
    // branches. The ordinary building path has no computed brick / leaf hash.
    const result = vec4(base,roughness).toVar()
    const tint = pigment.toVar()
    const raw = cover.g.toVar()
    const grain = clamp(dot(micro.rg,vec2(.24,.76)).sub(.245),-.192,.306).toVar()
    const px = cut.px.toVar()
    const leafQ = wrap.mul(select(gate,vec2(19.62,22.07),vec2(16.32,19.04)))
    const leafPx = max2(footprint(leafQ)).toVar()
    If(wall.or(path), () => {
      const fadeBlock = fade(.042,.177,max2(px))
      const variation = randomCell(floor(cut.tile)).x.sub(.5).mul(fadeBlock)
      const field = variation.mul(select(wall,.067,select(cut.guide,.059,.186)))
      const dust = fade(-.331,.26,p.y.add(grain.mul(.11)))
      const edgeDust = select(within(p.x,-169.1,-164.5),fade(.012,.47,p.x.negate().sub(164.61)),0)
      const bed = cut.shade
      const sheen = select(wall,bed.mul(.193).add(dust.mul(.083)).add(.386),
        bed.mul(.138).add(grain.mul(.087)).add(select(cut.guide,.628,.714)))
      const factor = field.add(grain.mul(select(wall,.242,.387))).add(.985)
        .mul(one.sub(bed.mul(select(wall,.441,.454))).add(cut.lip.mul(.098)))
      const bond = select(wall,vec3(1).sub(vec3(.16,.145,.173).mul(dust)),
        select(cut.guide,vec3(.735,.746,.769),vec3(1.029,1.003,.967)).mul(one.sub(edgeDust.mul(.185))))
      const body = tint.mul(bond).mul(factor)
      const chip = smoothstep(.117,.229,grain.add(bed.mul(.084)))
      const wear = mix(float(.137),chip,fade(.004,.021,max2(px)))
      const parking = mix(tint.mul(.894),vec3(.282,.267,.244),wear).mul(factor)
      result.assign(select(k.equal(231),vec4(parking,.67),vec4(body,sheen)))
    }).ElseIf(stone.or(soil), () => {
      // The name-wall granite differs from the round piers. Guide ribs
      // already exist in the mesh and need no second procedural stripe.
      const nameWall = within(plan.y,-282.366,-281.615).and(within(ax,8.21,32.55)).and(p.y.lessThan(3.36))
      const rib = p.y.lessThan(-.35).and(tint.x.greaterThan(.642))
      const finish = select(soil,vec3(1.13,1.177,1.21),select(nameWall,vec3(.71,.816,.929),vec3(1)))
      const chip = grain.mul(select(soil,1.56,.856)).add(raw.sub(.057).mul(.382)).add(.988)
      const display=stone.and(abs(p.y.sub(3.818)).lessThan(.002)).and(n.y.greaterThan(.98))
        .and(within(plan.x,14.8,36.03)).and(within(plan.y,-59.36,-42.82))
        .and(plan.x.sub(plan.y).lessThan(84.02)).and(plan.x.greaterThan(29.711).or(plan.y.lessThan(-50.782)))
      const body=vec4(tint.mul(finish).mul(chip),select(soil,.893,select(rib,.618,select(nameWall,.398,.479))).add(grain.mul(.155)))
      const honed=vec4(tint.mul(mix(float(1),chip,.129)),grain.mul(.042).add(.399))
      result.assign(select(display,honed,body))
    }).ElseIf(paving, () => {
      const westRun = within(p.x,-153,-16).and(abs(plan.y.add(155)).lessThan(5.994))
      const across = abs(plan.y.add(155))
      const tracks = fade(.061,.627,abs(abs(across.sub(1.72)).sub(.723)))
      const dust = smoothstep(5.48,6.,across)
      const wear = select(westRun,dust.mul(.116).sub(tracks.mul(.128)),0)
      const agg = select(east.or(k.equal(41)),0,clamp(raw.sub(.11),-.088,.174))
      const road = select(k.equal(41),vec3(.091,.098,.102),tint)
      const scale = select(east,.721,select(k.equal(211),.766,1.091))
      const textureTone = agg.mul(1.95).add(grain.mul(.642)).add(.998).mul(one.add(wear))
      const body = road.mul(vec3(1.061,1.016,.979)).mul(scale).mul(textureTone)
      const eroded = grain.mul(1.48).add(.06).saturate()
      const painted = mix(tint.mul(.905),body,eroded)
      result.assign(vec4(select(paints,painted,body),select(paints,.611,.781).sub(grain.mul(.17)).add(wear.mul(.69))))
    }).ElseIf(hedge, () => {
      const top = select(gate,smoothstep(-.184,.402,p.y),smoothstep(-.449,.115,p.y))
      const bed = k.equal(12)
      const sun = top.mul(.345).add(smoothstep(.01,.87,n.y).mul(.167)).add(.49)
      const tone = leafTone(leafQ,leafPx).mul(grain.mul(1.68).add(1)).mul(sun)
      const body = tint.mul(vec3(.71,.927,1.074)).mul(tone)
      const tips = tint.mul(top.mul(.394).add(.634)).mul(grain.mul(.305).add(1))
      result.assign(vec4(select(bed,body,tips),select(bed,.809,.669)))
    })
    return result
  })()
  return { base:target.rgb, roughness:target.a, normalNode:cutNormal(k,cut) }
}

