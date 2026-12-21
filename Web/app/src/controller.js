import * as T from 'three/webgpu'
import { player } from '../../webdata/collision.mjs'
import { Yaws, Pitch } from './bearings.js'

const rad=Math.PI/180, clamp=T.MathUtils.clamp
const moves=['KeyW','KeyA','KeyS','KeyD','KeyQ','KeyE','ShiftLeft','ShiftRight','ArrowUp','ArrowDown','ArrowLeft','ArrowRight','Space','ControlLeft']
export class Visitor{
  keys=new Set()
  fov=74
  customFov=false
  get standardFov(){
    const shape=this.camera.aspect
    return shape<.85?96:shape<1.28?82:74
  }
  field(degrees,manual=true,instant=false){
    this.customFov=manual
    this.fov=clamp(Math.round(manual?degrees:this.standardFov),32,105)
    if(instant)this.sync(0,true)
    this.actions.lens?.(this.fov)
    clearTimeout(this.saveLens)
    this.saveLens=setTimeout(()=>{
      try{
        const name='luming.view.'+(this.camera.aspect<.85?'portrait':'wide')
        if(manual)localStorage.setItem(name,this.fov)
        else localStorage.removeItem(name)
      }catch{}
    },160)
  }
  adapt(){
    clearTimeout(this.saveLens)
    let value=0
    try{value=Number(localStorage.getItem('luming.view.'+(this.camera.aspect<.85?'portrait':'wide')))}catch{}
    this.customFov=value>=32&&value<=105
    this.fov=this.customFov?value:this.standardFov
    this.sync(0,true)
    this.actions.lens?.(this.fov)
  }
  yaw=0
  pitch=0
  flying=false
  blocked=false
  elevation=0
  stamina=0
  feet=[0,0,0]
  walk=[0,0,0]
  velocity=new T.Vector2()
  pointer=new T.Vector2()
  touch=new T.Vector2()
  rise=0
  pad=null
  drag=null
  pending=true
  travelled=0
  constructor(camera,canvas,index,stream,actions){
    Object.assign(this,{camera,canvas,index,stream,actions})
    camera.rotation.order='YXZ'
    this.adapt()
    const held=e=>e.target.closest?.('input,select,textarea,[contenteditable]')
    addEventListener('keydown',e=>{
      if(e.code==='Escape'&&actions.hotkey(e.code,e))return
      if(e.ctrlKey||e.metaKey||e.altKey||held(e))return
      if(actions.canMove()&&['Equal','Minus','Digit0','NumpadAdd','NumpadSubtract','Numpad0'].includes(e.code)){
        e.preventDefault()
        const reset=e.code.endsWith('0')
        this.field(this.fov+(['Equal','NumpadAdd'].includes(e.code)?-3:3),!reset)
        return
      }
      if(!e.repeat&&actions.hotkey(e.code,e))return
      if(!actions.canMove()||!moves.includes(e.code))return
      if(e.target.tagName==='BUTTON'&&e.code==='Space')return
      e.preventDefault()
      this.keys.add(e.code)
    })
    addEventListener('keyup',e=>this.keys.delete(e.code))
    addEventListener('blur',()=>this.resetInput())
    document.addEventListener('visibilitychange',()=>this.resetInput())
    document.addEventListener('pointerlockchange',()=>this.resetInput())
    document.addEventListener('mousemove',e=>{
      if(document.pointerLockElement===canvas&&actions.canMove())this.look(e.movementX,e.movementY,.125)
    })
    canvas.addEventListener('pointerdown',e=>{
      if(!actions.canMove()||document.pointerLockElement||this.drag||e.button!==0)return
      canvas.focus({preventScroll:true})
      this.drag={id:e.pointerId,x:e.clientX,y:e.clientY}
      canvas.setPointerCapture(e.pointerId)
      canvas.classList.add('dragging')
    })
    canvas.addEventListener('pointermove',e=>{
      const tap=this.drag
      if(tap?.id!==e.pointerId||!actions.canMove())return
      this.look(e.clientX-tap.x,e.clientY-tap.y,e.pointerType==='touch'?.21:.169)
      tap.x=e.clientX;tap.y=e.clientY
    })
    canvas.addEventListener('lostpointercapture',e=>{
      if(e.pointerId===this.drag?.id){this.drag=null;canvas.classList.remove('dragging')}
    })
    canvas.addEventListener('dblclick',e=>{
      if(e.pointerType!=='touch'&&actions.canMove()&&!document.pointerLockElement)this.lock()
    })
    canvas.addEventListener('wheel',e=>{
      if(!actions.canMove()||e.ctrlKey||e.metaKey)return
      e.preventDefault()
      this.field(this.fov+Math.sign(e.deltaY)*3)
    },{passive:false})
    canvas.addEventListener('contextmenu',e=>e.preventDefault())

  }
  joystick(pad){
    if(!pad)return
    const steer=e=>{
      if(e.pointerId!==this.pad)return
      const frame=pad.getBoundingClientRect(),r=frame.width*.32
      this.touch.set((e.clientX-frame.left-frame.width/2)/r,(frame.top+frame.height/2-e.clientY)/r).clampLength(0,1)
      pad.firstElementChild.style.transform='translate('+this.touch.x*r+'px,'+(-this.touch.y*r)+'px)'
    }
    pad.addEventListener('pointerdown',e=>{
      if(!this.actions.canMove())return
      pad.setPointerCapture(e.pointerId);this.pad=e.pointerId;steer(e)
    })
    pad.addEventListener('pointermove',steer)
    pad.addEventListener('lostpointercapture',()=>{this.pad=null;this.touch.set(0,0);pad.firstElementChild.style.transform=''})
  }
  async lock(){
    try{await this.canvas.requestPointerLock()}catch{this.actions.notice('可以按住画面拖动视角')}
  }
  resetInput(){
    this.keys.clear();this.velocity.set(0,0);this.touch.set(0,0);this.rise=0
    this.drag=null;this.pad=null;this.canvas.classList.remove('dragging')
  }
  look(dx,dy,s){
    this.yaw+=dx*s*clamp(this.fov/74,.47,1.2)
    this.pitch=clamp(this.pitch+dy*s*clamp(this.fov/74,.47,1.2),-88,88)
  }
  teleport(place,arrival){
    const dest=this.index.landmarks[place]
    this.resetInput()
    this.id=dest.id
    this.yaw=arrival?.yaw??Yaws[place];this.pitch=arrival?.pitch??Pitch[place]
    this.feet=(arrival?.position??dest.position).slice()
    this.walk=this.feet.slice()
    if(!this.customFov)this.fov=this.standardFov
    this.flying=false
    this.pending=true
    this.sync(0,true)
    this.stream.dirty=true
  }
  flight(on=!this.flying){
    if(this.flying===on)return
    this.resetInput()
    if(on){this.walk=this.feet.slice()}
    else{
      const ground=this.stream.world.floor(this.feet,{rise:.315,drop:12})
      if(!ground||!this.stream.world.move([this.feet[0],ground.y,this.feet[2]],[0,0,0]).grounded)this.feet=this.walk.slice()
      else this.feet[1]=ground.y
      this.pending=true
    }
    this.flying=on
    this.sync(0,true)
    this.stream.dirty=true
  }
  tick(dt){
    const {stream,keys,velocity,feet}=this
    const down=(...codes)=>codes.some(c=>keys.has(c))?1:0
    if(this.pending&&stream.plan?.collisionReady){
      const floor=stream.world.floor(feet)
      if(floor&&!this.flying)feet[1]=floor.y
      this.pending=false
      this.sync(0,true)
    }
    const sprint=down('ShiftLeft','ShiftRight')
    const pace=this.flying?(sprint?27:8.2):(sprint?4.65:2.03)
    const x=down('KeyD','ArrowRight')-down('KeyA','ArrowLeft')+this.touch.x
    const y=down('KeyW','ArrowUp')-down('KeyS','ArrowDown')+this.touch.y
    const motion=this.pointer.set(x,y).clampLength(0,1).multiplyScalar(pace)
    velocity.lerp(motion,1-Math.exp(-dt*17))
    if(velocity.lengthSq()<.0004)velocity.set(0,0)
    const angle=this.yaw*rad
    const a=Math.cos(angle),b=Math.sin(angle)
    const dx=(a*velocity.x+b*velocity.y)*dt,dz=(b*velocity.x-a*velocity.y)*dt
    const last=feet.slice()
    if(this.flying){
      const height=down('KeyE','Space')-down('KeyQ','ControlLeft')+this.rise
      feet[0]=clamp(feet[0]+dx,-235,385)
      feet[1]=clamp(feet[1]+height*pace*dt,-.45,148)
      feet[2]=clamp(feet[2]+dz,-146,373)
    }else if(stream.plan?.collisionReady&&(dx||dz)){
      const hit=stream.world.move(feet,[dx,0,dz])
      this.blocked=hit.blocked
      this.feet=hit.position
    }
    this.step=Math.hypot(last[0]-this.feet[0],last[2]-this.feet[2])
    this.travelled+=this.step
    this.sync(dt,false)
  }
  sync(dt,immediate){
    const {camera:c,feet}=this
    const y=feet[1]+player.eye
    const t=immediate||this.flying?1:1-Math.exp(-dt*16)
    c.position.set(feet[0],T.MathUtils.lerp(c.position.y,y,t),feet[2])
    c.rotation.set(-this.pitch*rad,-this.yaw*rad,0,'YXZ')
    const fov=this.fov
    const target=Math.abs(c.fov-fov)>.008&&!immediate?T.MathUtils.lerp(c.fov,fov,1-Math.exp(-dt*14)):fov
    // Keep the corners of a wide lens inside the eye's clearance sphere,
    // even on an ultrawide display and while walking up against a jamb.
    const span=Math.tan(target*rad*.5)
    const near=Math.min(.072,(player.height-player.eye-.012)/Math.hypot(1,span,span*c.aspect))
    if(c.fov!==target||c.near!==near||immediate){
      c.near=near
      c.fov=target
      c.updateProjectionMatrix()
      this.stream.dirty=true
    }
  }
}
