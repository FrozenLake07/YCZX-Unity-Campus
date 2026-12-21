// Exercise the same viewport and input module used in the release without
// launching a renderer. Values are CSS pixels from the Android WebView.
import assert from 'node:assert/strict'

const events=new EventTarget(), classes=new Set(), style=new Map()
const root={
  classList:{add:key=>classes.add(key),toggle:(key,active)=>active?classes.add(key):classes.delete(key)},
  style:{setProperty:(key,value)=>style.set(key,value)}
}
Object.assign(globalThis,{
  document:Object.assign(new EventTarget(),{documentElement:root}),
  window:globalThis,innerWidth:411,innerHeight:819,visualViewport:{scale:1,height:819},
  addEventListener:events.addEventListener.bind(events),dispatchEvent:events.dispatchEvent.bind(events),
  PointerEvent:Event,matchMedia:()=>({matches:true})
})
const {view,viewport,turnScreen,gesture,padFrame}=await import('../src/device.js')
function size(w,h,visible=h){
  innerWidth=w;innerHeight=h;visualViewport.height=visible
  viewport()
}
size(411,819)
assert.deepEqual(view,{width:411,height:819,turned:false})
turnScreen()
assert.deepEqual(view,{width:819,height:411,turned:true})
const pad=new EventTarget(),canvas=new EventTarget(),hits=[]
pad.getBoundingClientRect=()=>({left:17,top:33,right:121,bottom:137,width:104,height:104})
assert.deepEqual(padFrame(pad),{left:33,top:290,width:104,height:104})
const record=(id,x,y)=>hits.push([id,x,y])
const observe=el=>gesture(el,record,record,id=>hits.push([id]))
const send=(el,name,id,x,y)=>el.dispatchEvent(Object.assign(new Event(name),{
  pointerType:'touch',pointerId:id,clientX:x,clientY:y,
  changedTouches:[{identifier:id,clientX:x,clientY:y}]
}))
observe(pad);observe(canvas)
send(pad,'pointerdown',1,69,85)
send(canvas,'pointerdown',2,250,550)
send(pad,'pointerdown',3,67,83)
send(events,'pointermove',1,99,85)
send(events,'pointermove',2,250,603)
assert.deepEqual(hits,[[1,85,342],[2,550,161],[1,85,312],[2,603,161]])
// A physical turn cancels both fingers. A soft keyboard alone must not
// un-rotate the page in a host which keeps its portrait width.
document.activeElement={type:'search'}
size(411,819,507)
assert(view.turned)
assert.equal(style.get('--view-width'),'507px')
size(411,277)
assert(view.turned)
assert.deepEqual(hits.slice(4),[[1],[2]])
size(914,316,79)
assert.deepEqual(view,{width:914,height:316,turned:false})
assert(classes.has('ime-strip')&&classes.has('wide'))
assert.equal(style.get('--view-height'),'79px')
send(events,'pointermove',1,120,85)
assert.equal(hits.length,6)
document.activeElement=null
size(914,316)
turnScreen()
assert(!view.turned&&!classes.has('keyboard'))
size(411,819)
assert(!view.turned&&!classes.has('wide'))
// Older hosts which report TouchEvents should map the same axes.
window.PointerEvent=undefined
const legacy=new EventTarget()
observe(legacy)
turnScreen()
send(legacy,'touchstart',7,69,85)
send(legacy,'touchmove',7,99,85)
send(legacy,'touchcancel',7,99,85)
assert.deepEqual(hits.slice(-3),[[7,85,342],[7,85,312],[7]])
turnScreen()
assert(!view.turned)
console.log('PASS portrait, native/locked landscape, dual input, IME handover and legacy touch')
