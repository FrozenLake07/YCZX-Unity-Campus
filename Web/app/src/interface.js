import { touch as matchTouch, gesture, viewport, turnScreen, view } from './device.js'
import { skies } from './climate.js'
import { Ambience } from './audio.js'
import { icon } from './icons.js'
import { guide } from './guide.js'
import { qualities as quality, rememberQuality } from './quality.js'

const $=id=>document.getElementById(id)
const seasons=['春','夏','秋','冬'], leaves=['pink','leaf','fall','snow']
const times=['清晨','日间','黄昏','暮色']
const modes=['轻量','均衡','精细']
const button=(id,label,glyph,c='circle')=>'<button class="'+c+'" data-action="'+id+'" aria-label="'+label+'" title="'+label+'">'+icon(glyph)+'</button>'
function header(title){
 return '<header class="panelhead"><h2>'+title+'</h2>'+button('close','关闭','close','bare')+'</header>'
}
const cluster=(key,labels,icons)=>'<div class="cluster '+key+'">'+labels.map((name,i)=>
 '<button data-pick="'+key+'" data-value="'+i+'" aria-pressed="false">'+(icons?icon(icons[i],21):'')+name+'</button>').join('')+'</div>'

function controls(){
 const lines=matchTouch?[
   ['左侧摇杆','移动'],['拖动画面','转动视角'],['轻触脚印','切换步行与飞行'],['飞行时按住箭头','上升或下降'],['横屏','旋转手机或轻触横屏按钮']
 ]:[
   ['W A S D','前后左右移动'],['Shift','加速'],['按住拖动','转动视角'],['双击画面','鼠标自由环视'],['滚轮 / − / +','调整视野'],['0','恢复默认视野'],
   ['F','切换步行与飞行'],['Q / E','飞行时下降或上升'],['M','打开校园导览'],['H','隐藏或恢复界面'],['P','保存无界面照片'],['Esc','退出环视或关闭面板']
 ]
 return '<dl>'+lines.map(([a,b])=>'<div><dt>'+a+'</dt><dd>'+b+'</dd></div>').join('')+'</dl>'
}
export class Interface{
 audio=new Ambience()
 panelName=null
 timer=0
 take=false
 hidden=false
 moved=false
 constructor(index,state){Object.assign(this,{index,state})}
 setup(context){
   Object.assign(this,context)
   const host=this.hud=document.createElement('div')
   host.id='hud'
   document.body.append(host)
   host.innerHTML='<div class="brand"><img src="emblem.svg" width="48" height="48" alt=""><div><b>云游盐中</b><small>江苏省盐城中学</small></div></div>'+
    '<div class="tools glass">'+button('sound','开启环境音','mute')+button('photo','保存照片 P','photo')+button('options','漫游设置与操作','gear')+button('full','全屏','expand')+'</div>'+
    (matchTouch?'<button data-action="turn" class="turn glass">'+icon('rotate',19)+'<span>横屏</span></button>':'')+
    '<div class="dock glass">'+
       '<button class="guide" data-action="map" title="校园导览 M">'+icon('map')+'<span>校园导览</span></button>'+
       '<button data-action="climate" id="climate" title="季节、天气与光线"></button>'+
       '<i class="divide"></i>'+
       '<button data-action="fly" id="fly" title="切换飞行 F"></button>'+
    '</div>'+
    '<button class="location" data-action="map" title="在导览中选择地点">'+icon('pin',17)+'<span id="here"></span></button>'+
    '<div id="nudge"></div>'+
    '<div class="compass" aria-label="方向"><span>N</span><svg width="26" height="26" viewBox="0 0 26 26"><path fill="#ff946f" d="M13 1 8 13h10Z"/><path fill="#fff" d="m13 25 5-12H8Z"/></svg></div>'+
    '<div id="stick"><i></i></div>'+
    '<div id="height" hidden>'+button('ascend','上升','up','glass circle')+button('descend','下降','down','glass circle')+'</div>'+
    '<div id="scrim" hidden></div>'+
    '<section id="map-panel" class="pane" role="dialog" aria-label="校园导览" hidden></section>'+
    '<section id="climate-panel" class="pane" role="dialog" aria-label="季节、天气与光线" hidden>'+header('季节、天气与光线')+
      '<h3>季节</h3>'+cluster('season',seasons,leaves)+
      '<h3>时段</h3>'+cluster('time',times)+
      '<h3>天气</h3>'+cluster('weather',skies,['sun','cloud','haze','rain','snow'])+'</section>'+
    '<section id="options-panel" class="pane" role="dialog" aria-label="漫游设置与操作" hidden>'+header('漫游设置')+
      (globalThis.lmEntry?'<button class="mode-link" data-action="switchMode">'+(globalThis.lmEntry.compat?'用标准模式重新进入':'用流畅模式重新进入')+'</button>':'')+
      '<h3>画面精度</h3>'+cluster('quality',modes)+
      '<div class="field-label"><label for="fov">垂直视野</label><output id="degrees" for="fov"></output><button data-action="defaultView">恢复默认</button></div>'+
      '<input id="fov" type="range" min="32" max="105" step="1" aria-label="垂直视野">'+
      '<div class="field-label"><label for="volume">环境音量</label><output id="loudness" for="volume"></output></div>'+
      '<input id="volume" type="range" min="0" max="100" step="1" value="68" aria-label="环境音量">'+
      '<h3>操作方式</h3>'+controls()+
      (globalThis.lmEntry?'<button class="help-link" data-action="help">运行要求与分享链接</button>':'')+
      '<div class="caption">'+this.state.backend+' · 云游盐中 17.6.2</div></section>'
   this.lens(this.player.fov)
   $('fov').addEventListener('input',event=>this.player.field(event.target.valueAsNumber,true,true))
   const decibels=$('volume')
   decibels.value=Math.round(this.audio.volume*100)
   $('loudness').textContent=decibels.value+'%'
   decibels.addEventListener('input',()=>{
     this.audio.setVolume(decibels.valueAsNumber/100)
     $('loudness').textContent=decibels.value+'%'
   })
   if(matchTouch){
     const turn=host.querySelector('[data-action=turn]')
     const orientation=()=>{
       turn.hidden=!view.turned&&view.width>=view.height
       turn.title=view.turned?'恢复竖屏':'切换到横屏'
       turn.setAttribute('aria-label',turn.title)
       turn.querySelector('span').textContent=view.turned?'竖屏':'横屏'
     }
     addEventListener('luminglayout',orientation)
     orientation()
   }
   this.player.joystick($('stick'))
   const info=document.createElement('div')
   info.id='notice';info.setAttribute('role','status');info.hidden=true;document.body.append(info)
   host.addEventListener('click',e=>{
     const b=e.target.closest('button')
     if(e.target.id==='scrim')this.panel(null)
     if(!b)return
     const {action,pick,value}=b.dataset
     if(action)this.act(action)
     if(pick){
       const v=Number(value)
       if(pick==='quality'){
         this.world.quality=quality[v];this.world.dirty=true
         rememberQuality(this.world.quality)
         this.env.sun.shadow.needsUpdate=true
       }else this.weather(pick==='time'?v:this.state.time,pick==='season'?v:this.state.season,pick==='weather'?v:this.state.weather)
       this.refresh()
     }
   })
   document.addEventListener('fullscreenchange',()=>{
     const fullscreen=!!document.fullscreenElement
     const b=host.querySelector('[data-action=full]')
     b.innerHTML=icon(fullscreen?'compact':'expand')
     b.title=fullscreen?'退出全屏':'全屏';b.setAttribute('aria-label',b.title)
   })
   if(!document.fullscreenEnabled)host.querySelector('[data-action=full]').hidden=true
   for(const b of host.querySelectorAll('#height button')){
     const direction=b.dataset.action==='ascend'?1:-1
     gesture(b,()=>{
       if(!this.canMove()||!this.player.flying)return false
       this.player.rise=direction
     },()=>{},()=>{if(this.player.rise===direction)this.player.rise=0})
   }
   document.addEventListener('pointerlockchange',()=>{this.hud.classList.toggle('locked',!!document.pointerLockElement)})
   this.refresh()
 }
 lens(degrees){
   if(!this.hud)return
   $('fov').value=degrees
   $('fov').setAttribute('aria-valuetext',degrees+' 度')
   $('degrees').textContent=degrees+'°'
 }
 refresh(){
   this.lens(this.player.fov)
   const {time,season,weather}=this.state
   const values={time,season,weather,quality:quality.indexOf(this.world.quality)}
   for(const b of this.hud.querySelectorAll('[data-pick]'))b.setAttribute('aria-pressed',Number(b.dataset.value)===values[b.dataset.pick])
   $('climate').innerHTML='<i class="s'+season+'">'+icon(leaves[season],20)+'</i><span>'+seasons[season]+' · '+times[time]+' · '+skies[weather]+'</span>'+icon('up',14)
   const fly=this.player.flying
   $('fly').innerHTML=icon(fly?'fly':'walk')+'<span>'+(fly?'飞行':'步行')+'</span>'
   $('fly').title=fly?'切换步行 F':'切换飞行 F'
   $('fly').setAttribute('aria-pressed',fly)
   $('height').hidden=!fly
   const sounded=this.audio.active
   const b=this.hud.querySelector('[data-action=sound]')
   b.innerHTML=icon(sounded?'listen':'mute')
   b.title=sounded?'关闭环境音':'开启环境音'
   b.setAttribute('aria-label',b.title)
   b.setAttribute('aria-pressed',sounded)
 }
 panel(name){
   if(name===this.panelName)name=null
   this.player.resetInput()
   if(document.pointerLockElement)document.exitPointerLock()
   if(this.panelName)$(this.panelName+'-panel').hidden=true
   $('scrim').hidden=!name
   $('scrim').classList.toggle('clear',name==='climate')
   this.panelName=name
   this.hud.classList.toggle('opened',!!name)
   this.state.stopped=!!name&&name!=='climate'
   this.audio.paused=this.state.stopped
   this.audio.sync()
   if(name){
     $('notice').hidden=true
     if(name==='map'){
       this.list??=guide(this,$('map-panel'))
       this.list()
     }
     const pane=$(name+'-panel')
     pane.hidden=false;pane.querySelector('button')?.focus({preventScroll:true})
   }else $('campus').focus({preventScroll:true})
   viewport()
 }
 async act(action){
   if(!this.state.ready)return
   if(['map','climate','options'].includes(action))this.panel(action)
   else if(action==='switchMode')globalThis.lmEntry?.switchMode()
   else if(action==='help'){
     const {time,season,weather}=this.state
     globalThis.lmEntry?.help({place:this.place,season,weather,light:time})
   }
   else if(action==='turn'){
     turnScreen()
   }
   else if(action==='close')this.panel(null)
   else if(action==='defaultView')this.player.field(null,false,true)
   else if(action==='photo'){
     this.take=true;this.panel(null)
   }else if(action==='full'){
     try{if(document.fullscreenElement)await document.exitFullscreen()
     else await document.documentElement.requestFullscreen()}
     catch{this.notice('浏览器暂时无法切换全屏')}
   }else if(action==='sound'){
     try{await this.audio.toggle();this.refresh()}
     catch{this.notice('浏览器暂时无法播放环境音')}
   }else if(action==='fly'){
     this.player.flight();this.refresh()
     this.notice(this.player.flying?(matchTouch?'按住箭头升降':'E 上升　Q 下降　Shift 加速'):'已切换为步行')
   }
 }
 hotkey(code,e){
   if(!this.state.ready||globalThis.lmEntry?.open)return false
   if(code==='Escape'){
     if(this.panelName)this.panel(null)
     else if(this.hud.hidden)this.hud.hidden=false
     return true
   }
   if(code==='KeyM'){this.hud.hidden=false;this.panel('map');return true}
   if(code==='Slash'){this.hud.hidden=false;this.panel('options');return true}
   if(this.panelName)return false
   if(code==='KeyH'){this.hud.hidden=!this.hud.hidden;return true}
   if(code==='KeyF'){this.act('fly');return true}
   if(code==='KeyP'){this.act('photo');return true}
   return false
 }
 canMove(){return this.state.ready&&!this.panelName&&!this.album?.active&&!globalThis.lmEntry?.open}
 notice(s){
   const el=$('notice')
   if(!el)return
   el.hidden=false;el.textContent=s
   clearTimeout(this.timer);this.timer=setTimeout(()=>el.hidden=true,2700)
 }
 location(place){
   this.place=place
   $('here').textContent=this.index.landmarks[place].label
   this.stand=this.player.feet.slice()
   this.refresh()
 }
 arrived(){
   if(!this.greeted){
     this.greeted=true
     $('nudge').innerHTML=matchTouch?'左侧摇杆移动　拖动画面环视':'<span>W A S D</span> 移动　'+icon('pointer',18)+'拖动环视'
   }
 }
 tick(dt){
   const q=this.player
   this.audio.tick(q,this.env.air)
   if(this.take){
     this.take=false
     const file='云游盐中-'+$('here').textContent+'-'+seasons[this.state.season]+'-'+new Date().toISOString().slice(0,19).replace(/:/g,'-')+'.png'
     $('campus').toBlob(blob=>{
       if(!blob){this.notice('暂时无法保存照片');return}
       const link=document.createElement('a')
       link.download=file;link.href=URL.createObjectURL(blob);link.click()
       setTimeout(()=>URL.revokeObjectURL(link.href),30000);this.notice('已生成无界面照片')
     })
   }
   if(!this.moved&&q.travelled>1.1){this.moved=true;$('nudge').classList.add('out')}
   if(this.angle!==q.yaw){
     this.angle=q.yaw
     this.hud.querySelector('.compass svg').style.transform='rotate('+(-q.yaw)+'deg)'
   }
   if(this.stand&&Math.hypot(...q.feet.map((v,i)=>v-this.stand[i]))>4){
     this.stand=q.feet.slice()
     let best=Infinity,target=null
     for(const d of this.index.landmarks){
       const delta=Math.hypot(q.feet[0]-d.position[0],3.75*(q.feet[1]-d.position[1]),q.feet[2]-d.position[2])
       if(delta<best){best=delta;target=d}
     }
     if(best<22&&this.place!==target.id){
       this.place=target.id
       const {season,time,weather}=this.state
       globalThis.lmEntry?.at(this.place,season,time,weather)
     }
     $('here').textContent=q.flying&&q.feet[1]>29?'校园上空':best>50?'校园漫游':best>13?target.label+'附近':target.label
   }
 }
}
