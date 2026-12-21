// QQ and other embedded views can report a mouse as their primary pointer.
export const touch=!!(navigator.maxTouchPoints>0||matchMedia('(pointer:coarse), (any-pointer:coarse)').matches||
  ('ontouchstart' in window&&/\b(Android|iPad|iPhone|Mobile)\b/i.test(navigator.userAgent)))
if(touch)document.documentElement.classList.add('touch')
export const embedded=/\b(?:QQ\/|MicroMessenger\/|QQTheme\/)/i.test(navigator.userAgent)
export const compact=touch||innerWidth<780||embedded

export function viewport(){
  const v=window.visualViewport
  const height=Math.max(1,Math.round(v?.height&&v.scale===1?v.height:innerHeight))
  const offset=Math.max(0,Math.round(v?.offsetTop&&v.scale===1?v.offsetTop:0))
  const style=document.documentElement.style
  style.setProperty('--view-height',height+'px')
  style.setProperty('--view-top',offset+'px')
  const searching=touch&&document.activeElement?.type==='search'
  const keyboard=searching||(touch&&height<innerHeight*.77)
  document.documentElement.classList.toggle('keyboard',keyboard)
  document.documentElement.classList.toggle('ime-strip',keyboard&&height<165)
}

// Each physical touch owns only the control it started on. Mouse/tablet
// drags still finish outside a control if pointer capture is unavailable.
export function gesture(el,start,move,end){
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
