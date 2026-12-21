// Stateless LuMing region selection. Every incoming coordinate and bound is
// already in Three.js metres. Camera positions may be arrays or Vector3 values.
import {westRow} from './avenue.mjs'
const prepared = new WeakMap()
const seasons = ["spring", "summer", "autumn", "winter"]
const cost = {
  collision:-500, base:0, lake:2, glass:5, class:3, chalk:7, board:5, room:8,
  furnish:9, sign:12, canopy:8, cards:15, shell:9, detail:13, botany:16,
  lotus:16, swan:16, micro:22, shrub:23, horizon:31, tree:29, vehicle:25, grass:36
}

function positionOf(p) {
  const v = p?.x == null ? p : [p.x, p.y, p.z]
  if (!v || !Number.isFinite(v[0]+v[1]+v[2])) throw new TypeError("Invalid camera point")
  return v
}

function groupsFor(index) {
  if (prepared.has(index)) return prepared.get(index)
  const groups = new Map()
  for (const e of index.files) {
    let g = groups.get(e.key)
    if (!g) groups.set(e.key, g = [])
    g.push(e)
  }
  const result = Array.from(groups.values(), g => g.sort((a, b) => a.lod - b.lod))
  prepared.set(index, result)
  return result
}

export function boundsDistance(b, p) {
  const x = Math.max(0, b[0]-p[0], p[0]-b[3])
  const y = Math.max(0, b[1]-p[1], p[1]-b[4])
  const z = Math.max(0, b[2]-p[2], p[2]-b[5])
  return Math.sqrt(x*x + y*y + z*z)
}

function viewTest(position, options) {
  const {frustum, direction, padding = 2.5, fov = 110} = options
  const planes = frustum?.planes || (Array.isArray(frustum) ? frustum : null)
  if (planes) {
    // Accept a THREE.Frustum or arrays of [nx, ny, nz, constant].
    const list = planes.map(p => p.normal ?
      [p.normal.x, p.normal.y, p.normal.z, p.constant] : p)
    return (x, y, z, r) => {
      for (const l of list) if (l[0]*x + l[1]*y + l[2]*z + l[3] < -r - padding) return false
      return true
    }
  }
  if (direction) {
    const v = positionOf(direction), norm = Math.hypot(...v) || 1
    const half = Math.max(.01, Math.min(89.9, .5*fov)) * Math.PI / 180
    const sin = Math.sin(half), cos = Math.cos(half)
    return (x, y, z, r) => {
      const a=x-position[0], b=y-position[1], c=z-position[2]
      const d = (a*v[0]+b*v[1]+c*v[2])/norm
      const size = r + padding
      return d >= -size && Math.sqrt(Math.max(0,a*a+b*b+c*c-d*d))*cos <= d*sin+size
    }
  }
  return null
}

function isVisible(b, e, test, callback) {
  if (callback && !callback(b,e)) return false
  if (!test) return true
  return test((b[0]+b[3])/2,(b[1]+b[4])/2,(b[2]+b[5])/2,
              .5 * Math.hypot(b[3]-b[0],b[4]-b[1],b[5]-b[2]))
}

function settings(options) {
  const {mobile = false, startup = false, quality = "balanced"} = options
  const ultra = !mobile && quality === "full" && !startup
  const mask = typeof options.season === "string" ? seasons.indexOf(options.season) : (options.season ?? 0)
  if (!Number.isInteger(mask) || mask < 0 || mask > 3) throw new RangeError("Unknown season")
  return {
    mask:1 << mask,
    scale:options.rangeScale ?? (mobile ? .66 : startup ? .85 : 1),
    tree:options.minTreeLOD ?? (startup || mobile ? 2 : ultra ? 0 : 1),
    botanical:options.minPlantLOD ?? (mobile && startup ? 2 : startup || mobile ? 1 : 0),
    bytes:options.maxBytes ?? (mobile ? (startup ? 4400000 : 7200000) :
                               startup ? 8900000 : ultra ? 48000000 : 19000000),
    triangles:options.maxTriangles ?? (mobile ? (startup ? 770000 : 1150000) :
                                       startup ? 1820000 : ultra ? 6400000 : 3250000),
    draws:options.maxDraws ?? (mobile ? 125 : startup ? 220 : ultra ? 420 : 315),
    grass:options.grassRange ?? (mobile ? 5 : startup ? 6 : 10)
  }
}

function desired(g, d, minLOD, scale) {
  const farthest = g[g.length-1]
  if (d > farthest.range * scale) return null
  for (const e of g) if (e.lod >= minLOD && d <= e.range*scale) return e
  return farthest
}

// A stable silhouette must not depend on the number of classroom seats,
// petals or twigs in the current direction. Structural packs are tiny but
// include horizontal surfaces such as bridges and parts of the lakeshore.
// Separate their resident set from the variable detail budget.
function foundation(kind) {
  return kind === 'base' || kind === 'lake' || kind === 'glass' ||
    kind === 'canopy' || kind === 'horizon' || kind === 'shell'
}
function rowsFor(index, point, options, cfg) {
  const rows = [], test = viewTest(point, options)
  const cb = typeof options.frustum === "function" ? options.frustum : null
  // Unity's flight mode increases the structural reach when the footpaths
  // are already beyond walking range directly beneath the camera.
  const rise = options.aerial === false ? 0 : Math.max(0,point[1]-36)
  function add(group, entry, d, ids) {
    const name = entry.kind
    const weight = name === "base" ? .016 : name === "canopy" ? .063 :
      name === "horizon" ? .014 : name === "shell" ? .16 : name === "glass" ? .11 :
      name === "collision" ? 1 : .48
    const fixed = !!options.foundation && (foundation(name) || name==='swan')
    // Show real trees at the visitor's feet and nearby ground before dressing
    // a wall fifty metres away. Keep complete furniture sets close together.
    const bias = !options.foundation?0:name==='tree'&&d<12?-15:
      name==='cards'?-6:name==='shrub'&&d<9?-7:
      name==='micro'&&d<6?-9:name==='lotus'&&d<8?-5:0
    const score = fixed ? -100+d*.06+(name==='shell'?8:0) : (cost[name] ?? 20)+d*weight+bias
    rows.push({group,entry,d,ids,score,fixed})
  }
  for (const group of groupsFor(index)) {
    const e = group[0], name = e.kind
    if (!(e.season & cfg.mask) || options.filter && !options.filter(e)) continue
    const distance = boundsDistance(e.bounds, point)
    if (e.layer === 7) {
      // Walking cannot depend on the direction of sight.
      if (options.collision !== false && distance <= (options.collisionRange ?? e.range)) {
        add(group, e, distance, null)
      }
      continue
    }
    if(options.foundation&&foundation(name)){
      const far=name==='shell'?(options.mobile?136:224):
        name==='canopy'?(options.mobile?285:412):name==='glass'?320:900
      if(distance>far+1.6*rise)continue
      // Gaze-independent within the shadow volume. While the loading
      // screen is open defer off-screen objects at the far end of campus.
      if(options.startup && distance>41 && !isVisible(e.bounds,e,test,cb))continue
      if(options.mobile&&name==='shell'&&distance>52&&!isVisible(e.bounds,e,test,cb))continue
      add(group,e,distance,null)
      continue
    }
    if(options.foundation && name==='swan'){
      if(distance<120)add(group,e,distance,Array.from({length:e.instances},(_,i)=>i))
      continue
    }
    const structural = e.layer === 0 || e.layer === 3 || e.layer === 4 || e.layer === 5
    const dist = structural ? Math.max(0,distance-1.85*rise) : distance
    const scale = name === "base" ? Math.max(.82, cfg.scale) : cfg.scale
    if (dist > group[group.length-1].range * scale) continue
    if (!isVisible(e.bounds, e, test, cb)) continue
    if (e.centers?.length) {
      const perLevel = new Map()
      const centers = e.centers
      for (let i = 0; i < e.instances; ++i) {
        const x=centers[i*4], y=centers[i*4+1], z=centers[i*4+2], r=centers[i*4+3]
        if (test && !test(x,y,z,r)) continue
        if (options.instanceFilter && !options.instanceFilter(e,x,y,z,r,i)) continue
        let d = Math.max(0, Math.hypot(point[0]-x, point[1]-y, point[2]-z) - r)
        if (e.roots) {
          d = Math.hypot(point[0]-e.roots[i*2], Math.max(0,Math.abs(point[1]-y)-r),
                         point[2]-e.roots[i*2+1])
        }
        const chosen = desired(group, d, name === "tree" ? cfg.tree : 0, scale)
        if (!chosen) continue
        let bucket = perLevel.get(chosen)
        if (!bucket) perLevel.set(chosen, bucket=[])
        bucket.push([i,d])
      }
      for (const [entry, nearby] of perLevel) {
        nearby.sort((a,b) => a[1] - b[1])
        add(group, entry, nearby[0][1], nearby.map(v=>v[0]))
      }
      continue
    }
    if (name === "grass" && dist > cfg.grass) continue
    const floor = name === "botany" || name === "lotus" ? cfg.botanical : 0
    const entry = desired(group, dist, floor, scale)
    if (entry) add(group, entry, structural ? Math.max(0,distance-rise) : dist, null)
  }
  return rows.sort((a,b) => a.score - b.score || a.d - b.d || a.entry.bytes - b.entry.bytes)
}

function grassAllowance(entry, cfg) {
  const b = entry.bounds
  const area = Math.max(1, (b[3]-b[0]) * (b[5]-b[2]))
  return Math.min(entry.instances, Math.ceil(entry.instances*Math.PI*cfg.grass**2*1.5/area)+4)
}

// A rotating eye does not move the visitor. Keep the complete, 360 degree
// neighbourhood resident; only the GPU frustum and shadow cameras choose
// visible primitives. Never use screen direction or the bytes of another
// building as an eviction policy. All distances are measured in metres.
function neighbourhood(index,p,options,cfg){
  const mobile=!!options.mobile, full=options.quality==="full"&&!mobile
  const previous=options.previous?.levels
  const levels=new Map(), rows=[], prime=new Map()
  let bytes=0,triangles=0,draws=0
  const rise=Math.max(0,p[1]-28)
  const ranges={
    base:1250,horizon:1800,glass:550,shell:(mobile?202:294)+rise*1.45,
    canopy:650,lake:650,swan:120,cards:mobile?108:156,
    detail:mobile?48:full?88:70,micro:mobile?15:full?30:23,
    sign:mobile?59:94,collision:options.collisionRange??14,vehicle:mobile?94:142,
    grass:cfg.grass,botany:mobile?38:55,lotus:mobile?36:55,
    tree:mobile?32:49,shrub:mobile?21:29,room:mobile?21:27,
    board:35,class:mobile?26:34,chalk:mobile?14:18,furnish:mobile?13:17
  }
  if(mobile&&options.compact){
    ranges.micro=10
    ranges.detail=38
    ranges.furnish=10
    ranges.tree=27
  }
  // Never split the seats and frames of a room, even at the edge of the
  // building. Ranges for the intermediate versions are independent of pitch.
  for(const group of groupsFor(index)){
    const e=group[0], name=e.kind, last=group[group.length-1]
    if(!(e.season&cfg.mask)|| (name==="collision"&&options.collision===false))continue
    const r=ranges[name]??last.range
    // Cover network latency for a jog or a low flight. A dense flower bed
    // can span many compressed tiles, all switching on the same boundary.
    const flowers=name==="botany"||name==="lotus"
    const pref=mobile&&options.compact&&name==='micro'?4:name==="tree"?9:name==="grass"?6:flowers?10:
      name==="collision"?9:name==="shell"?18:9
    const old=previous?.get(e.key)
    const band=Math.min(5,r*.125)
    const dist=boundsDistance(e.bounds,p)
    // Keep branches over the west avenue as geometry deep enough to see
    // between the whitewashed trunks. Other streets retain their budgets.
    const reach=name==='tree'&&e.slot===3?(mobile?66:106):r
    if(dist>reach+Math.max(pref,band))continue
    const limit=name==='tree'?(mobile?2:full?0:1):name==='lotus'||name==='botany'?(mobile?1:0):0
    const batches=new Map()
    const present=new Map()
    const add=(id,d)=>{
      // Adjacent concrete floors overlap the spheres used for classroom
      // furniture. Keep every room and promote the desk mesh on this floor.
      let minimum=limit
      if(options.compact&&mobile&&name==='class'&&group.length>1&&id>=0){
        const c=e.centers, j=id*4
        const vertical=Math.abs(p[1]-c[j+1]-1.17)
        const across=Math.abs(p[0]-c[j])
        const behind=Math.abs(p[2]-c[j+2])
        const grace=old?.get(id)===0?.5:0
        if(vertical>2.08+grace)minimum=2
        else if(across>5.05+grace||behind>5.5+grace)minimum=1
      }
      const before=old?.get(id)
      const limitM=reach!==r&&e.roots&&westRow(e.roots[id*2],e.roots[id*2+1])?reach:r
      if(d>limitM+(before!=null?band:0)){
        if(d<limitM+pref)prime.set(last.url,last)
        return
      }
      let entry=last
      for(let level=0;level<group.length-1;level++){
        const candidate=group[level]
        if(candidate.lod<minimum)continue
        const edge=candidate.range*(mobile?.78:1)
        const grace=before!=null&&before<=candidate.lod?Math.min(2.5,edge*.18):0
        const ahead=flowers?(candidate.lod===0?(mobile?4:5.4):8):mobile?4.5:6
        if(d<=edge+grace){
          entry=candidate
          // Walking out of an area needs the next coarser mesh just as much
          // as walking in needs the finer one. Coarse floral clusters are
          // cheap and often extend over the entire width of the path.
          const next=group[level+1]
          if(d>=edge+grace-ahead||flowers&&next.lod===2)prime.set(next.url,next)
          break
        }
        if(d<=edge+ahead)prime.set(candidate.url,candidate)
      }
      present.set(id,entry.lod)
      let batch=batches.get(entry)
      if(!batch)batches.set(entry,batch={group,entry,d,ids:id===-1?null:[],copies:0})
      if(id!==-1)batch.ids.push(id)
      batch.d=Math.min(batch.d,d)
      batch.copies++
    }
    if(e.centers?.length){
      for(let i=0;i<e.instances;i++){
        const v=e.centers,x=v[4*i],y=v[4*i+1],z=v[4*i+2],rad=v[4*i+3]
        const d=e.roots?
          Math.hypot(p[0]-e.roots[i*2],Math.max(0,Math.abs(p[1]-y)-rad),p[2]-e.roots[i*2+1]):
          Math.max(0,Math.hypot(p[0]-x,p[1]-y,p[2]-z)-rad)
        add(i,name==='swan'?dist:d)
      }
    }else add(-1,dist)
    if(!batches.size)continue
    levels.set(e.key,present)
    for(const row of batches.values()){
      const {entry}=row
      if(name==='grass')row.copies=grassAllowance(entry,cfg)
      row.score=name==='collision'?-1000:foundation(name)?-500+row.d*.01:
        (cost[name]??18)+row.d*1.08
      rows.push(row)
      if(name!=='collision'){
        draws++
        triangles+=row.copies*entry.triangles
      }
      bytes+=entry.bytes
    }
  }
  rows.sort((a,b)=>a.score-b.score)
  for(const row of rows)prime.delete(row.entry.url)
  return {result:rows,bytes,triangles,draws,levels,prime}
}

function choose(index, point, options, cfg) {
  if(options.continuous)return neighbourhood(index,point,options,cfg)
  let bytes = 0, triangles = 0, draws = 0, fixedBytes=0, fixedTris=0, fixedDraws=0
  const result = []
  for (const row of rowsFor(index, point, options, cfg)) {
    const e = row.entry
    if (e.layer === 7) {
      result.push(row)
      bytes += e.bytes
      continue
    }
    if(row.fixed){
      const copies=row.ids?.length??1
      result.push({...row,copies})
      fixedTris+=copies*e.triangles
      fixedBytes+=e.bytes
      fixedDraws++
      continue
    }
    if (draws >= cfg.draws) continue
    // If a dense set cannot fit, first try a coarser representation.
    for (const alt of row.group) {
      if (alt.lod < e.lod) continue
      const found = row.ids && row.group.length > 1 && result.find(r=>r.entry.url === alt.url)
      if (!found && bytes + alt.bytes > cfg.bytes) continue
      const count = row.ids?.length ?? (alt.kind === "grass" ? grassAllowance(alt,cfg) : 1)
      const copies = Math.min(count, Math.floor((cfg.triangles - triangles) / alt.triangles))
      if (copies <= 0) continue
      const ids = row.ids && row.ids.slice(0, copies)
      if (found) {
        found.ids.push(...ids)
        found.copies += copies
      } else {
        result.push({...row,entry:alt,ids,copies})
        bytes += alt.bytes
        ++draws
      }
      triangles += copies * alt.triangles
      break
    }
  }
  return {result,bytes:bytes+fixedBytes,triangles:triangles+fixedTris,draws:draws+fixedDraws}
}

// Returns the subset in fetch priority order, independent of network state.
export function selectFiles(index, position, options = {}) {
  return choose(index, positionOf(position), options, settings(options)).result.map(r=>r.entry)
}

// No cache mutation. loaded and pending are Set<url> or Map<url, anything>.
// With no loaded set, visible/instances represent a hypothetical warm cache.
export function schedule(index, position, options = {}) {
  const cfg = settings(options)
  const {result,bytes,triangles,draws,levels,prime} = choose(index, positionOf(position), options, cfg)
  const {loaded, pending, requestBytes = 3200000, maxRequests = 12} = options
  const visible = [], collision = [], request = [], wanted = []
  const instances = new Map(), limits = new Map(), resident = new Set()
  let transfer = 0, collisionReady = true
  for (const row of result) {
    const {group,entry,ids} = row
    wanted.push(entry)
    const hit = loaded?.has(entry.url)
    if (!hit && !pending?.has(entry.url) && (!options.canRequest || options.canRequest(entry.url)) && request.length < maxRequests &&
        (transfer + entry.bytes <= requestBytes || !request.length)) {
      request.push(entry)
      transfer += entry.bytes
    }
    if (entry.layer === 7) {
      if (hit || !loaded) collision.push(entry)
      else collisionReady = false
      continue
    }
    // Keep coarser petals or canopy until their replacement has arrived.
    // A distant card is held back only for IDs actually present in visible.
    const active = hit || !loaded ? entry :
      group.find(e => e.lod > entry.lod && loaded.has(e.url)) ||
      ((options.foundation||options.continuous) && group.find(e=>e.lod < entry.lod && loaded.has(e.url)))
    if (!active) continue
    if (!resident.has(active.url)) {
      visible.push(active)
      resident.add(active.url)
    }
    if (ids) {
      let list = instances.get(active.url)
      if (!list) instances.set(active.url, list=[])
      list.push(...ids)
    }
    // A density estimate must not discard clumps in the middle of a bed.
    // Continuous travel uses the exact radius filter on the decoded matrices.
    if (active.kind === "grass"&&!options.continuous) limits.set(active.url, row.copies)
  }
  const keep = new Set([...wanted.map(e=>e.url), ...resident])
  // A small look-ahead ring has lower priority than an incomplete view.
  // No waiting on this ring to start walking. Cached tiles in it are pinned.
  if(prime&&options.prefetch!==false)for(const entry of prime.values()){
    keep.add(entry.url)
    if(!loaded||loaded.has(entry.url)||pending?.has(entry.url))continue
    if(options.canRequest&&!options.canRequest(entry.url))continue
    if(request.length>=maxRequests||transfer+entry.bytes>requestBytes&&request.length)continue
    request.push(entry);transfer+=entry.bytes
  }
  return {wanted,request,visible,collision,instances,limits,keep,collisionReady,levels,
          bytes,triangles,draws,requestBytes:transfer,grassRange:cfg.grass}
}

// For grass, placements are intentionally stored in the compressed files
// rather than repeating 69,762 spheres in the catalogue. Also usable for
// arbitrary translated, rotated or scaled instances.
export function instanceSelection(draw, position, range, options = {}) {
  const matrices = draw.matrices
  if (!matrices) return []
  const p = positionOf(position), test = viewTest(p, options)
  const {limit = Infinity} = options
  const b = draw.local
  const cx=(b[0]+b[3])/2, cy=(b[1]+b[4])/2, cz=(b[2]+b[5])/2
  const r=.5 * Math.hypot(b[3]-b[0],b[4]-b[1],b[5]-b[2])
  const found = []
  for (let i = 0; i < matrices.length; i += 16) {
    const m = matrices
    const x = m[i]*cx + m[i+4]*cy + m[i+8]*cz + m[i+12]
    const y = m[i+1]*cx + m[i+5]*cy + m[i+9]*cz + m[i+13]
    const z = m[i+2]*cx + m[i+6]*cy + m[i+10]*cz + m[i+14]
    const d = Math.hypot(x-p[0],y-p[1],z-p[2])
    const rad = r*Math.sqrt(Math.max(m[i]**2+m[i+1]**2+m[i+2]**2,
      m[i+4]**2+m[i+5]**2+m[i+6]**2, m[i+8]**2+m[i+9]**2+m[i+10]**2))
    if (d <= range+rad && (!test || test(x,y,z,rad))) found.push([i/16,d])
  }
  found.sort((a,b) => a[1]-b[1])
  return found.slice(0, limit).map(a=>a[0])
}

export function treeKey(x, z) {
  return Math.round(x * 100) * 1000000 + Math.round(z * 100)
}

export const shrubOffset = 2000000000000

// Takes the result from schedule(), not all wanted/loaded meshes. This avoids
// deleting the far tree while its actual visible near copy is still in flight.
export function activeRoots(plan) {
  const roots = new Set()
  for (const e of plan.visible) {
    if (!e.roots) continue
    for (const i of plan.instances.get(e.url) || []) {
      roots.add((e.kind === "shrub" ? shrubOffset : 0) + treeKey(e.roots[2*i], e.roots[2*i+1]))
    }
  }
  return roots
}

const cardKeys = new WeakMap()
export function visibleCards(draw, roots) {
  const {index,uv,uvDim,aux,auxDim} = draw
  const shrub = draw.layer === 6 && auxDim === 2
  if (!roots.size || !shrub && (draw.layer !== 5 || uvDim !== 4)) return index
  let ids = cardKeys.get(draw)
  if (!ids) {
    ids = new Float64Array(index.length/3)
    for (let i = 0; i < ids.length; i++) {
      const a = index[3*i]
      if (shrub) {
        const valid = draw.rgba[4*a+3] === 8 || draw.rgba[4*a+3] === 9
        ids[i] = valid && (aux[2*a] !== 0 || aux[2*a+1] !== 0) ?
          shrubOffset + treeKey(aux[2*a], aux[2*a+1]) : NaN
      } else ids[i] = treeKey(uv[4*a+2], uv[4*a+3])
    }
    cardKeys.set(draw, ids)
  }
  let output = null, write = 0
  for (let face = 0; face < ids.length; face++) {
    const i=face*3
    if (roots.has(ids[face])) {
      if (!output) {
        output = new index.constructor(index.length)
        output.set(index.subarray(0,i))
        write = i
      }
    } else if (output) {
      output[write++] = index[i]; output[write++] = index[i+1]; output[write++] = index[i+2]
    }
  }
  return output ? output.subarray(0, write) : index
}
