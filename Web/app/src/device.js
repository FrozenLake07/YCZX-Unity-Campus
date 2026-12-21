// QQ and other embedded views can report a mouse as their primary pointer.
export const touch=!!(navigator.maxTouchPoints>0||matchMedia('(pointer:coarse), (any-pointer:coarse)').matches||
  ('ontouchstart' in window&&/\b(Android|iPad|iPhone|Mobile)\b/i.test(navigator.userAgent)))
if(touch)document.documentElement.classList.add('touch')
export const embedded=/\b(?:QQ\/|MicroMessenger\/|QQTheme\/)/i.test(navigator.userAgent)
export const compact=touch||innerWidth<780||embedded

export const view={width:0,height:0,turned:false}
let lockedWidth=0
// Rotate only the app when the host keeps a portrait viewport. The first
// native landscape resize takes over, so the two rotations never stack.
export function turnScreen(){
  if(!touch||(!lockedWidth&&innerWidth>=innerHeight))return
  lockedWidth=lockedWidth?0:innerWidth
  viewport()
}

export function viewport(){
  if(innerWidth<1||innerHeight<1)return
  const v=window.visualViewport
  const visible=v?.height&&v.scale===1?Math.round(v.height):innerHeight
  const offset=Math.max(0,Math.round(v?.offsetTop&&v.scale===1?v.offsetTop:0))
  const searching=touch&&document.activeElement?.type==='search'
  const keyboard=searching||(touch&&visible<innerHeight*.77)
  // An IME can shrink the layout height without rotating the phone.
  // A true orientation change also changes the width, even mid-search.
  if(innerWidth>=innerHeight&&(!keyboard||Math.abs(innerWidth-lockedWidth)>12))lockedWidth=0
  const manual=!!lockedWidth
  const width=manual?innerHeight:innerWidth, height=manual?innerWidth:innerHeight
  const w=manual?visible:width, h=manual?height:visible
  const changed=view.width!==width||view.height!==height||view.turned!==manual
  Object.assign(view,{width,height,turned:manual})
  const {style,classList}=document.documentElement
  style.setProperty('--view-height',h+'px')
  style.setProperty('--view-width',w+'px')
  style.setProperty('--view-top',(manual?0:offset)+'px')
  style.setProperty('--view-left',(manual?offset:0)+'px')
  style.setProperty('--stage-width',width+'px')
  style.setProperty('--stage-height',height+'px')
  const wide=manual||(width>height&&(touch||height<=565))
  classList.toggle('turned',manual)
  classList.toggle('wide',wide)
  classList.toggle('small-wide',wide&&w<665)
  classList.toggle('short-wide',wide&&h<310)
  classList.toggle('mini-wide',wide&&w<540)
  classList.toggle('keyboard',keyboard)
  classList.toggle('ime-strip',keyboard&&h<165)
  if(changed)dispatchEvent(new Event('luminglayout'))
}

// DOM hit testing already honours the transform. Convert client positions
// (including legacy TouchEvents) and the pad bounds to the same frame.
export function padFrame(el){
  const r=el.getBoundingClientRect()
  return view.turned?{left:r.top,top:view.height-r.right,width:r.height,height:r.width}:r
}

// Each physical touch owns only the control it started on. Mouse/tablet
// drags still finish outside a control if pointer capture is unavailable.
export function gesture(el,onStart,onMove,end){
  const start=(id,x,y,kind)=>view.turned?onStart(id,y,view.height-x,kind):onStart(id,x,y,kind)
  const move=(id,x,y,kind)=>view.turned?onMove(id,y,view.height-x,kind):onMove(id,x,y,kind)
  let owner=null
  const begin=(id,x,y,kind)=>{
    if(owner!==null||start(id,x,y,kind)===false)return false
    owner=id
    return true
  }
  const stop=id=>{
    if(id!==owner)return
    owner=null
    end(id)
  }
  const reset=()=>{if(owner!==null)stop(owner)}
  addEventListener('luminglayout',reset)
  addEventListener('blur',reset)
  document.addEventListener('visibilitychange',reset)
  addEventListener('pagehide',reset)
  if(window.PointerEvent){
    el.addEventListener('pointerdown',e=>{
      if((e.pointerType!=='touch'&&e.button!==0)||!begin(e.pointerId,e.clientX,e.clientY,e.pointerType))return
      try{el.setPointerCapture(e.pointerId)}catch{}
    })
    addEventListener('pointermove',e=>{
      if(owner===e.pointerId)move(owner,e.clientX,e.clientY,e.pointerType)
    })
    for(const name of ['pointerup','pointercancel'])addEventListener(name,e=>stop(e.pointerId),true)
    el.addEventListener('lostpointercapture',e=>stop(e.pointerId))
  }else{
    for(const name of ['touchstart','touchmove','touchend','touchcancel']){
      el.addEventListener(name,e=>{
        for(const pt of Array.from(e.changedTouches)){
          const id=pt.identifier
          if(name==='touchstart')begin(id,pt.clientX,pt.clientY,'touch')
          else if(id!==owner)continue
          else if(name==='touchmove')move(id,pt.clientX,pt.clientY,'touch')
          else stop(id)
        }
        if(e.cancelable)e.preventDefault()
      },{passive:false})
    }
    el.addEventListener('mousedown',e=>{if(e.button===0)begin(-1,e.clientX,e.clientY,'mouse')})
    addEventListener('mousemove',e=>{if(owner===-1)move(-1,e.clientX,e.clientY,'mouse')})
    addEventListener('mouseup',()=>stop(-1))
  }
  return reset
}
