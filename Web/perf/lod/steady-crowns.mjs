// Optional replacement for splitCanopy(). The fifth argument is the already loaded
// campus index. No network or per-tree model download is needed for matching.
// The three vertical sheets never disappear just because a horizontal cap becomes visible.
import {treeKey,visibleCards} from '../../webdata/schedule.mjs'
import {crownGeometry} from '../../webdata/crowns.mjs'

const profiles={
"c26f07a69f386ce5c735":[-1.78348,-0.07513,-1.58371,1.84123,4.29591,1.8812,3.62471,3.69163,3.83797,3.72285,3.54077,3.52385,3.4649,3.46452,3.61502,3.79035,3.77025,3.62679],
"7fd9280dd3211b56506d":[-1.53755,-0.07513,-1.86366,1.8203,4.06931,1.9845,3.35785,3.21853,3.36087,3.6864,3.84665,3.88007,3.84816,3.6798,3.66077,3.78401,3.81858,3.66613],
"29a62714c95f61d94936":[-1.7661,-0.07513,-1.21141,1.93553,3.64369,2.29529,3.70163,3.58798,3.28641,3.16506,3.27717,3.3687,3.5067,3.68034,3.92452,3.9864,3.96631,3.86336],
"b6b59ccab8ed15c801e1":[-1.67812,-0.07513,-1.96687,1.78265,3.9124,1.30225,3.46077,3.39367,3.27928,3.19016,3.32591,3.24166,3.26912,3.41567,3.3598,3.34642,3.5753,3.57306],
"2a89d487eca0b0a11181":[-1.94121,-0.07513,-1.42278,2.52771,3.73921,2.8936,4.46892,4.31346,3.97819,3.72948,3.95979,4.07007,4.31638,4.47299,4.58504,4.65639,4.70708,4.64162],
"c614fddc8b81c2005a7f":[-3.14827,-0.15025,-3.2916,3.84877,7.78848,2.52753,6.99704,6.62383,6.07871,6.05449,5.77739,5.82579,5.81912,5.89972,6.72251,7.23611,7.40682,7.20857],
"d66fcc37334d2878d301":[-5.01202,-0.2,-7.03979,5.76775,12.50746,4.45671,10.77977,10.58338,10.90586,10.72944,10.62467,11.26087,11.49651,11.03446,10.63261,10.37505,10.98382,11.25671],
"885ea0b6bfe75f3f2d05":[-5.63824,-0.2,-6.56847,6.25507,11.27951,4.94556,11.89331,12.25259,11.99338,11.54308,10.911,11.16961,11.51402,11.28145,11.20758,11.9512,11.88255,11.49395],
"e86d920f0ab84de62965":[-2.90323,-0.15025,-2.98875,4.31004,7.99081,3.13968,7.21327,7.22042,7.09878,6.8832,6.64552,6.13412,6.12843,6.66751,6.84104,6.83037,6.64694,6.76327],
"1191fba084f059cef318":[-3.16614,-0.15025,-3.36285,3.30341,8.33757,3.03743,6.46954,6.20718,6.41911,6.67116,6.61798,6.33853,6.40028,6.57519,6.63229,6.80639,6.79926,6.7194],
"bdc0c39295f8fa6a5832":[-5.86729,-0.2,-7.0715,6.29999,11.08101,4.53697,12.16728,12.32402,11.64944,11.28361,11.03149,11.36643,11.60847,11.49315,11.49752,12.21415,12.22986,12.01911],
"e908f23fa165628ff2d6":[-5.7455,-0.2,-7.3251,5.72504,11.51247,3.75647,11.47054,11.60065,11.374,10.65123,10.03813,10.90437,11.08157,10.9649,10.5591,11.14167,11.35957,11.42885],
"ceac10f5c27b446cdec6":[-5.83517,-0.2,-6.90125,5.17741,11.87849,4.89771,11.01259,11.49169,11.76772,11.422,11.75742,12.13563,11.79895,11.79901,11.31087,11.40021,11.54361,11.18263],
"1a6654b90cbbfefb6636":[-5.31757,-0.2,-6.96413,6.91714,11.60376,4.38759,12.23471,12.45258,12.03838,11.3476,10.40968,10.85221,11.35172,11.46563,11.06674,11.61759,12.00854,12.02097],
"3d6512e28364f667a2ff":[-4.25099,-0.2,-7.15309,3.76628,12.38605,3.63297,8.01727,8.5091,8.99523,9.19899,10.01177,10.52981,10.78606,10.81476,10.24542,9.68531,8.80059,8.29429],
"bae5df2081e6044a0468":[-6.24036,-0.2,-7.49171,4.89351,12.14886,4.80222,11.13387,11.31822,11.49377,11.86488,12.39629,12.63162,12.29393,11.9714,11.82827,12.43054,12.42758,11.61838],
"ae2e0d91d2819b38aa8d":[-2.01007,-0.07513,-1.91069,1.60333,4.30878,2.0368,3.6134,3.95705,4.14337,4.04734,3.73537,3.74921,3.94749,3.9557,3.9692,4.03182,3.89977,3.65533],
"752039ce02306ed214cb":[-1.30515,-0.0242,-1.41785,1.60342,4.5601,2.87224,2.90857,2.7528,2.94379,3.04866,3.64974,4.01463,4.29008,4.41708,4.36327,4.14824,3.65588,3.16568],
"9b843a32ad3be9c798c4":[-2.47569,-0.13464,-2.62872,2.55266,9.02444,2.89162,5.02835,4.68502,5.09544,5.24353,5.1323,5.31496,5.52034,5.48232,5.37495,5.24558,4.91509,5.03002],
"514566f2c1ab53469b7f":[-1.97035,-0.18893,-1.77049,2.08644,6.98485,2.0851,4.05679,4.06261,4.11433,3.91962,3.73514,3.84897,3.85559,3.75908,4.01201,4.11516,4.0001,3.85221]
}
// end-profiles

// Occupied fractions of the LuMing side and top atlases at the shader's 0.31 cutoff.
// Side and top UVs are scaled within their own regions, with V pointing up.
const side=[[.194,.806,.020,.979],[.086,.909,.018,.979],[.253,.747,.021,.978],
            [.020,.979,.034,.965],[.076,.923,.020,.979],[.240,.758,.021,.975]]
const overhead=[[.294,.752,.042,.717],[.207,.828,.255,.896],[.312,.682,.276,.700],
                [.148,.882,.230,.939],[.215,.846,.273,.812],[.307,.692,.307,.663]]
const rootY=[.0224,.0258,.0395,.0418,.0291,.0464]
const cache=new WeakMap(),mapped=new WeakMap()
const clamp=(x,a,b)=>Math.max(a,Math.min(b,x))

function mapRoots(index){
  if(!index)return null
  if(mapped.has(index))return mapped.get(index)
  const table=new Map()
  for(const e of index.files){
    if(e.kind!=='tree'||e.lod!==2||!e.centers||!e.roots)continue
    const profile=profiles[e.url.split('/').pop().split('.')[0]]
    if(!profile)continue
    for(let i=0;i<e.instances;i++){
      const id=treeKey(e.roots[2*i],e.roots[2*i+1])
      table.set(id,{b:profile,c:e.centers,j:4*i})
    }
  }
  mapped.set(index,table)
  return table
}

function match(t,row){
  if(!row)return null
  // The first panel follows local +X. A transformed bounding-box centre
  // thus determines the two horizontal scales. Use the known sphere radius
  // for the axis whose original centre is close to zero.
  const {b,c,j}=row
  const x=c[j]-t.x,z=c[j+2]-t.z
  const sy=2*(c[j+1]-t.base)/(b[1]+b[4])
  const h=sy*(b[4]-b[1])
  const dx=b[3]-b[0],dz=b[5]-b[2]
  const ax=b[0]+b[3],az=b[2]+b[5]
  const cos=t.ax,sin=t.az
  const angle=2*Math.abs(cos*sin)
  const radius=2*(c[j+3]-.04)
  const solve=v=>Math.sqrt(Math.max(0,radius*radius-h*h-(1-angle*angle)*v*v))-angle*v
  let sx,sz
  if(Math.abs(ax)>Math.abs(az)){
    sx=2*(x*cos+z*sin)/ax
    sz=solve(sx*dx)/dz
  }else{
    sz=2*(z*cos-x*sin)/az
    sx=solve(sz*dz)/dx
  }
  if(!(sx>.02&&sz>.02&&sy>.02&&sx<8&&sz<8&&sy<8))return null
  const width=(u,v)=>{
    const A=sx*(u*cos+v*sin),B=sz*(v*cos-u*sin)
    const phi=(Math.atan2(B,A)*12/Math.PI+12)%12
    const k=Math.floor(phi),q=phi-k
    return Math.hypot(A,B)*(b[6+k]*(1-q)+b[6+(k+1)%12]*q)
  }
  return {width,height:b[4]*sy,sx,sz,dx:dx*sx,dz:dz*sz,cx:ax*.5*sx,cz:az*.5*sz}
}

function bounds(draw){
  const q=draw.position,b=[Infinity,Infinity,Infinity,-Infinity,-Infinity,-Infinity]
  for(let i=0;i<q.length;i+=3)for(let k=0;k<3;k++){
    b[k]=Math.min(b[k],q[i+k]);b[k+3]=Math.max(b[k+3],q[i+k])
  }
  draw.local=draw.bounds=b
}

function build(draw,index){
  const roots=mapRoots(index)
  const top=crownGeometry(draw)
  const groups=new Map()
  const p=draw.position,c=draw.rgba,uv=draw.uv
  for(let i=0,j=0;i<c.length;i+=4,j+=3){
    const x=uv[i+2],z=uv[i+3],id=treeKey(x,z)
    let t=groups.get(id)
    if(!t){
      t={x,z,id,species:c[i+3]%32,lo:Infinity,hi:-Infinity,sheet:[],stem:[]}
      groups.set(id,t)
    }
    if(c[i+3]>=32)t.stem.push(j)
    else{
      t.sheet.push(j)
      t.lo=Math.min(t.lo,p[j+1]);t.hi=Math.max(t.hi,p[j+1])
    }
  }
  for(const t of groups.values()){
    const k=t.species,j=t.sheet[1]
    const span=t.hi-t.lo
    if(!side[k]||!(span>0))continue
    const dx=p[j]-t.x,dz=p[j+2]-t.z
    const mag=Math.hypot(dx,dz)
    t.ax=dx/mag;t.az=dz/mag
    // Five raised beds lie above 0.55 m. Derive the original local root
    // instead of classifying a vertex from its absolute world elevation.
    t.base=t.lo+span*rootY[k]
    if(t.stem.length&&Math.abs(p[t.stem[0]+1]-t.base)<.003)t.base=p[t.stem[0]+1]
    const shape=match(t,roots?.get(t.id))
    const [x0,x1,v0,v1]=side[k]
    const height=shape?.height??span*(v1-v0)/.996
    t.center=t.base+.63*height
    t.cap=t.base+.685*height
    t.shape=shape
    if(shape)for(const j of t.sheet){
      const x=p[j]-t.x,z=p[j+2]-t.z
      const len=Math.hypot(x,z)
      if(len>.0001){
        const width=shape.width(x/len,z/len)
        // Three crossed side panels undershoot the support width between axes.
        const scale=clamp(width*1.04/(span*(x1-x0)/.996),.52,1.78)
        p[j]=t.x+x*scale;p[j+2]=t.z+z*scale
      }
      const v=.002+.996*(p[j+1]-t.lo)/span
      p[j+1]=t.base+height*(v-v0)/(v1-v0)
    }
    // The mesh provides two eight-point rings. Tolerate either raw worker
    // positions or the old 0.14 radius compression. Never adjust a model root.
    if(t.stem.length===16)for(let n=0;n<16;n++){
      const j=t.stem[n],base=t.stem[n%8]
      const x=p[j]-t.x,z=p[j+2]-t.z
      const old=Math.hypot(x,z)
      let radius=Math.hypot(p[base]-t.x,p[base+2]-t.z)
      if(radius<span*.006)radius/=.14
      const scale=radius*(n<8?1:.29)/Math.max(.00001,old)
      p[j]=t.x+x*scale;p[j+2]=t.z+z*scale
      // Extend only the stem foot. Some terrain samples lie 47 mm below
      // the planting pivot. The crown and authored root coordinates stay fixed.
      p[j+1]=n<8?t.base-.05:t.cap
    }
  }
  for(let i=0;i<top.uv.length;i+=16){
    const id=treeKey(top.uv[i+2],top.uv[i+3]),t=groups.get(id)
    if(!t?.shape)continue
    const [x0,x1,z0,z1]=overhead[t.species]
    const {dx,dz,cx,cz}=t.shape
    for(let corner=0;corner<4;corner++){
      const j=i/4*3+corner*3
      const u=corner===0||corner===3?.003:.997
      const v=corner<2?.002:.998
      const X=cx+(u-(x0+x1)*.5)*dx/(x1-x0)
      const Z=cz-(v-(z0+z1)*.5)*dz/(z1-z0)
      top.position[j]=t.x+t.ax*X-t.az*Z
      top.position[j+1]=t.cap
      top.position[j+2]=t.z+t.az*X+t.ax*Z
    }
  }
  bounds(draw);bounds(top)
  const fit={top,trees:[...groups.values()].map(({x,z,id,center})=>({x,z,id,center}))}
  cache.set(draw,fit)
  return fit
}

export function splitCanopy(draw,camera,roots=new Set(),previous=null,index=null,threshold=.71){
  const pos=camera.x==null?camera:[camera.x,camera.y,camera.z]
  const {top,trees}=cache.get(draw)??build(draw,index)
  const overhead=new Set(),hidden=new Set()
  for(const t of trees){
    if(roots.has(t.id)){ hidden.add(t.id);continue }
    const rise=Math.max(0,pos[1]-t.center)
    const dot=rise/Math.max(.001,Math.hypot(pos[0]-t.x,rise,pos[2]-t.z))
    if(dot>threshold-(previous?.has(t.id)?.08:0))overhead.add(t.id)
    else hidden.add(t.id)
  }
  return {top,sideIndex:visibleCards(draw,roots),topIndex:visibleCards(top,hidden),overhead}
}
