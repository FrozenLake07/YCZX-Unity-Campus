// Walking and ground queries for layer 7. Positions are feet in Three.js metres.
// A sparse grid is built only for loaded parcels. It is independent of Three.js.
export const player = Object.freeze({
  radius:.236, height:1.765, eye:1.613, step:.315, slope:51, skin:.024
})

function xyz(p) {
  const v = p?.x == null ? p : [p.x,p.y,p.z]
  if (!v || !Number.isFinite(v[0]+v[1]+v[2])) throw new TypeError("Invalid three-vector")
  return v
}

// 1.6 m horizontally, 2 m vertically. Rooms on different floors stay separate.
const ix = x => Math.floor(x / 1.6), iy = y => Math.floor(y / 2)
const key = (x,y,z) => (x * 8192 + z) * 512 + y
const overlaps = (b,x0,y0,z0,x1,y1,z1) =>
  b[0] <= x1 && b[1] <= y1 && b[2] <= z1 && b[3] >= x0 && b[4] >= y0 && b[5] >= z0

class Parcel {
  constructor(id, draw) {
    if (draw.layer !== 7 || draw.matrices) throw new TypeError("Expected uninstanced collision triangles")
    this.id = id
    this.bounds = draw.bounds
    const p = this.p = draw.position, t = this.t = draw.index
    const cells = this.cells = new Map(), broad = []
    const n = t.length/3
    this.generation = 0
    this.seen = new Uint32Array(n)
    for (let i = 0; i < t.length; i+=3) {
      const a=3*t[i], b=3*t[i+1], c=3*t[i+2]
      const x0=ix(Math.min(p[a],p[b],p[c])), x1=ix(Math.max(p[a],p[b],p[c]))
      const y0=iy(Math.min(p[a+1],p[b+1],p[c+1])), y1=iy(Math.max(p[a+1],p[b+1],p[c+1]))
      const z0=ix(Math.min(p[a+2],p[b+2],p[c+2])), z1=ix(Math.max(p[a+2],p[b+2],p[c+2]))
      if ((x1-x0+1)*(z1-z0+1)*(y1-y0+1) > 120) {
        broad.push(i)
        continue
      }
      for (let x = x0; x <= x1; ++x) for (let z = z0; z <= z1; ++z) {
        for (let y = y0; y <= y1; ++y) {
          const k = key(x,y,z)
          const cell = cells.get(k)
          if (cell) cell.push(i)
          else cells.set(k,[i])
        }
      }
    }
    const Index = t.length <= 65535 ? Uint16Array : Uint32Array
    for (const [k, cell] of cells) cells.set(k,new Index(cell))
    this.broad = new Index(broad)
  }

  query(q) {
    const {x0,y0,z0,x1,y1,z1} = q
    if (!overlaps(this.bounds,x0,y0,z0,x1,y1,z1)) return
    if (++this.generation >= 0xffffffff) {
      this.generation = 1
      this.seen.fill(0)
    }
    this.candidates(q, this.broad)
    for (let x=ix(x0); x<=ix(x1); ++x) for (let z=ix(z0); z<=ix(z1); ++z) {
      for (let y=iy(y0); y<=iy(y1); ++y) {
        const cell = this.cells.get(key(x,y,z))
        if (cell) this.candidates(q,cell)
      }
    }
  }

  candidates(q, list) {
    const {p,t,seen,generation} = this
    for (let j=0; j<list.length; ++j) {
      const i=list[j]
      if (seen[i/3] === generation) continue
      seen[i/3]=generation
      const a=t[i]*3,b=t[i+1]*3,c=t[i+2]*3
      if (Math.min(p[a],p[b],p[c])>q.x1 || Math.max(p[a],p[b],p[c])<q.x0 ||
          Math.min(p[a+1],p[b+1],p[c+1])>q.y1 || Math.max(p[a+1],p[b+1],p[c+1])<q.y0 ||
          Math.min(p[a+2],p[b+2],p[c+2])>q.z1 || Math.max(p[a+2],p[b+2],p[c+2])<q.z0) continue
      q.mesh[q.n]=this
      q.face[q.n++]=i
    }
  }
}

function trace(q,x,z,lo,hi,minY,ceiling=false,twoSided=false) {
  let y = ceiling ? Infinity : -Infinity, best = -1, nx,ny,nz
  for (let j=0; j<q.n; ++j) {
    const {t,p}=q.mesh[j], i=q.face[j]
    const a=t[i]*3,b=t[i+1]*3,c=t[i+2]*3
    const ux=p[b]-p[a],uz=p[b+2]-p[a+2],vx=p[c]-p[a],vz=p[c+2]-p[a+2]
    const det=ux*vz-uz*vx
    if (Math.abs(det)<1e-11 || (!twoSided && (ceiling ? det<=0 : det>=0))) continue
    const dx=x-p[a], dz=z-p[a+2]
    const s=(dx*vz-dz*vx)/det, v=(ux*dz-uz*dx)/det
    if (s < -1e-5 || v < -1e-5 || s+v>1.00001) continue
    const uy=p[b+1]-p[a+1],vy=p[c+1]-p[a+1]
    const h=p[a+1]+s*uy+v*vy
    if (h < lo-.0001 || h > hi+.0001 || (ceiling ? h>=y : h<=y)) continue
    const dxn=uy*vz-uz*vy, dzn=ux*vy-uy*vx
    let inv=1/Math.sqrt(dxn*dxn+det*det+dzn*dzn)
    if (Math.abs(det)*inv<minY) continue
    if (ceiling ? det<0 : det>0) inv=-inv
    y=h
    best=j
    nx=dxn*inv; ny=-det*inv; nz=dzn*inv
  }
  return best<0 ? null : {y,normal:[nx,ny,nz],id:q.mesh[best].id,triangle:q.face[best]/3}
}

// Clip a triangle to the vertical body interval before testing its horizontal
// footprint. This keeps low stair treads walkable and blocks diagonal railings.
function clip(poly,n,output,y,above) {
  let m=0
  for (let i=0, prev=n-3; i<n; prev=i,i+=3) {
    const ok=above ? poly[i+1]>=y : poly[i+1]<=y
    if (ok !== (above ? poly[prev+1]>=y : poly[prev+1]<=y)) {
      const d=(y-poly[prev+1])/(poly[i+1]-poly[prev+1])
      output[m++]=poly[prev]+d*(poly[i]-poly[prev])
      output[m++]=y
      output[m++]=poly[prev+2]+d*(poly[i+2]-poly[prev+2])
    }
    if (ok) {
      output[m++]=poly[i]
      output[m++]=poly[i+1]
      output[m++]=poly[i+2]
    }
  }
  return m
}

function resolve(q,state,oldX,oldZ,r,lo,hi) {
  let x=state[0],z=state[2]
  const poly=q.poly,temp=q.temp
  for (let pass=0; pass<4; ++pass) {
    // Resolve the closest surface first. A diagonal or a thin jamb
    // can arrive earlier than the flat front in the spatial index.
    // Applying those in storage order would push the capsule sideways
    // when walking squarely into a shared mullion.
    let depth=1e-9,pushX=0,pushZ=0
    for (let j=0;j<q.n;++j) {
      const {t,p}=q.mesh[j], face=q.face[j]
      const a=t[face]*3,b=t[face+1]*3,c=t[face+2]*3
      if (Math.max(p[a+1],p[b+1],p[c+1])<=lo || Math.min(p[a+1],p[b+1],p[c+1])>=hi ||
          Math.max(p[a],p[b],p[c])<=x-r || Math.min(p[a],p[b],p[c])>=x+r ||
          Math.max(p[a+2],p[b+2],p[c+2])<=z-r || Math.min(p[a+2],p[b+2],p[c+2])>=z+r) continue
      for (let k=0;k<3;++k) {
        poly[k]=p[a+k];poly[k+3]=p[b+k];poly[k+6]=p[c+k]
      }
      const n=clip(temp,clip(poly,9,temp,lo,true),poly,hi,false)
      if (n<6) continue
      let pos=false,neg=false,best=Infinity,dx=0,dz=0
      for (let i=0,prev=n-3;i<n;prev=i,i+=3) {
        const ax=poly[prev], az=poly[prev+2]
        const u=poly[i]-ax, v=poly[i+2]-az, norm=u*u+v*v
        if (norm < 1e-13) continue
        const px=x-ax,pz=z-az,signed=u*pz-v*px
        if (signed>1e-10) pos=true
        if (signed< -1e-10) neg=true
        const d=Math.max(0,Math.min(1,(px*u+pz*v)/norm))
        const sx=px-u*d,sz=pz-v*d,dd=sx*sx+sz*sz
        if (dd<best) {best=dd;dx=sx;dz=sz}
      }
      const inside=pos!==neg
      if (best>=r*r && !inside) continue
      if (inside && best>r*r || best<1e-13) {
        // Starting inside a solid patch (e.g. after a teleport) is not a
        // reason to push several metres to the far side of its polygon.
        x=oldX; z=oldZ
        pushX=pushZ=0
        break
      }
      const distance=Math.sqrt(best)
      const gap=inside?r+distance:r-distance
      if (gap>depth) {
        depth=gap
        const scale=(inside?-gap:gap)/distance
        pushX=dx*scale
        pushZ=dz*scale
      }
    }
    if (!pushX && !pushZ) break
    x+=pushX
    z+=pushZ
    if ((x-oldX)**2+(z-oldZ)**2 > r*r) {x=oldX;z=oldZ;break}
  }
  state[0]=x;state[2]=z
}

export class CampusCollision {
  constructor(settings={}) {
    this.player={...player,...settings}
    const c=this.player
    this.minY=Math.cos(c.slope*Math.PI/180)
    this.radius=c.radius-c.skin
    if (!(this.radius>.01 && c.height>c.step+this.radius)) throw new Error("Invalid player dimensions")
    this.tiles=new Map()
    this.query={n:0,mesh:[],face:[],poly:new Float64Array(18),temp:new Float64Array(18),valid:false}
  }

  add(id, draws) {
    if (!this.tiles.has(id)) {
      const meshes=Array.isArray(draws)?draws:[draws]
      this.tiles.set(id,meshes.map(draw=>new Parcel(id,draw)))
      this.query.valid=false
    }
    return this
  }

  remove(id) {
    if (this.tiles.delete(id)) {
      this.query.mesh.length=0
      this.query.valid=false
    }
  }

  clear() {
    this.tiles.clear()
    this.query.mesh.length=this.query.face.length=0
    this.query.valid=false
  }

  // Supply plan.collision and a Map<url,Draw[]> or a synchronous look-up.
  // Loading work is external. Incomplete plans can hold the last valid pose.
  sync(entries, lookup) {
    const ids=new Set()
    for (const e of entries) {
      const id=e.url
      ids.add(id)
      if (this.tiles.has(id)) continue
      const value=typeof lookup==="function" ? lookup(id) : lookup.get(id)
      if (value) this.add(id,value)
    }
    for (const id of this.tiles.keys()) if (!ids.has(id)) this.remove(id)
    return this.tiles.size===ids.size
  }

  nearby(x,z,r,lo,hi) {
    const q=this.query
    if (q.valid && x-r>=q.x0 && x+r<=q.x1 && z-r>=q.z0 && z+r<=q.z1 &&
        lo>=q.y0 && hi<=q.y1) return q
    q.x0=x-r-.24; q.x1=x+r+.24; q.y0=lo-.14; q.y1=hi+.14; q.z0=z-r-.24; q.z1=z+r+.24
    q.n=0
    for (const list of this.tiles.values()) for (const tile of list) tile.query(q)
    q.mesh.length=q.n
    q.valid=true
    return q
  }

  floor(position,{rise=this.player.step,drop=1.5,twoSided=false}={}) {
    const [x,y,z]=xyz(position)
    if (rise<0 || drop<0 || !Number.isFinite(rise+drop)) throw new RangeError("Invalid floor range")
    return trace(this.nearby(x,z,0,y-drop,y+rise),x,z,y-drop,y+rise,this.minY,false,twoSided)
  }

  // Delta is an actual displacement in metres, NOT a velocity. Callers that
  // want gravity or jumping can integrate vertical velocity into delta.y.
  move(position,delta,{preventFall=true,snapDown=.41}={}) {
    const from=xyz(position), v=xyz(delta)
    const c=this.player,r=this.radius
    const steps=Math.max(1,Math.ceil(Math.max(Math.hypot(v[0],v[2]),Math.abs(v[1]))/(r*.44)))
    if (steps>4096) throw new RangeError("Use a new spawn for long teleports")
    const dx=v[0]/steps,dy=v[1]/steps,dz=v[2]/steps
    const out=[from[0],from[1],from[2]]
    let blocked=false,hit=null,grounded=false,ceiling=false,stepped=false
    for (let s=0;s<steps;++s) {
      const [x,y,z]=out
      const q=this.nearby(x,z,2*r,y-Math.max(snapDown,.15),y+c.height+.5)
      out[0]+=dx;out[2]+=dz
      if (dx || dz) resolve(q,out,x,z,r,y+c.step+.001,y+c.height-c.skin)
      if (Math.abs(out[0]-x-dx)+Math.abs(out[2]-z-dz)>1e-5) blocked=true
      const previous=trace(q,x,z,y-.07,y+.07,this.minY)
      const canStep=previous!==null && dy<=0
      const rise=canStep ? c.step+.001 : .003
      const lower=y+(canStep ? -snapDown : Math.min(0,dy)-.008)
      hit=dy<=0?trace(q,out[0],out[2],lower,y+rise,this.minY):null
      if (preventFall && canStep && hit===null) {
        out[0]=x;out[2]=z;hit=previous;blocked=true
      }
      grounded=hit!==null
      let next=grounded ? hit.y : y+dy
      if (next>y) {
        const stop=trace(q,out[0],out[2],y+c.height-c.skin,next+c.height,0,true,true)
        if (stop) {
          if (grounded) {out[0]=x;out[2]=z;next=y;hit=previous;blocked=true}
          else {next=Math.max(y,stop.y-c.height);ceiling=true}
        } else if (grounded && next-y>.025) stepped=true
      }
      out[1]=next
    }
    return {position:out,grounded,blocked,stepped,ceiling,floor:hit,
            delta:[out[0]-from[0],out[1]-from[1],out[2]-from[2]]}
  }
}
