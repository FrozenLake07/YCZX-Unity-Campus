import { icon } from './icons.js'
const groups=[
 ['精选',[48,24,0,1,3,57,60,27,23,35,54,53]],
 ['教学楼',[57,58,59,16,6,7,8,5,12,13,17,45,46,47,14,15,21,22,69]],
 ['公共空间',[3,18,36,37,38,39,40,41,42,43,44,19,20,4,23,60,61,62,63,64,65,30,56,11,31]],
 ['湖畔与花园',[0,1,28,67,25,26,27,29,66,68,24]],
 ['运动场',[9,10,32,33,34,35]],
 ['校门与街道',[48,49,50,51,52,53,54,55,2,70,71]]
]
const cities=[
 [48,'南门'],[1,'宣德亭'],[0,'鹿鸣湖'],[3,'行政楼'],[57,'教学楼 A'],[8,'教学楼 B'],[60,'图文中心'],
 [27,'紫藤长廊'],[35,'田径场'],[9,'羽毛球馆'],[30,'艺术中心'],[56,'食堂'],[54,'西门'],[21,'实验楼']
]
const aliases={
 48:'大门 校门 入口 南大门',57:'高一17班 绿桌 A402 教学楼A',58:'高一15班',59:'高三15班 教学楼B',60:'D27 图书馆 研修 弧形桌',
 9:'羽馆 羽球',35:'体育馆 操场 跑道',3:'主楼',0:'湖边',27:'花廊',53:'校外 人行道 墙外',51:'围墙 校外',2:'西门'
}
function coords(x,z){return 'left:'+((x+174)/5)+'%;top:'+((z+80)/3.8)+'%'}
function normal(name){return name.replace(/[\s()（）·]/gu,'').toLowerCase()}
export function guide(ui,holder){
 const {index,player}=ui
 const places=index.landmarks
 holder.innerHTML='<header class="panelhead"><h2>校园导览</h2><button class="bare" aria-label="关闭导览" data-action="close">'+icon('close')+'</button></header>'+
   '<div class="directory"><div class="mapbox"><div class="atlas"><img src="./campus.svg" alt="校园平面图，北朝上">'+
    cities.map(([i,name])=>'<button class="mark" data-place="'+i+'" style="'+coords(places[i].position[0],places[i].position[2])+'"><i></i><span>'+name+'</span></button>').join('')+
   '<i class="you" aria-label="当前位置"></i><span class="north">N</span></div></div>'+
   '<div class="places"><label class="lookup">'+icon('find',19)+'<input placeholder="搜索 '+places.length+' 个地点" aria-label="搜索地点" type="search" autocomplete="off"></label>'+
   '<div class="filters">'+groups.map(([label],i)=>'<button data-group="'+i+'">'+label+'</button>').join('')+'<button data-group="all">全部</button></div>'+
   '<div class="choices"></div></div></div>'
 const markers=holder.querySelectorAll('.mark'),field=holder.querySelector('input')
 const choices=holder.querySelector('.choices'),tabs=holder.querySelectorAll('[data-group]')
 let group='0'
 const locate=()=>{
   const [x,,z]=player.feet, me=holder.querySelector('.you')
   me.style.cssText=coords(x,z)+';transform:translate(-50%,-50%) rotate('+player.yaw+'deg)'
   me.hidden=x< -174||x>326||z< -80||z>300
 }
 function filter(){
   const query=normal(field.value)
   const list=query?places.filter(d=>normal(d.label+(aliases[d.id]||'')).includes(query)).map(d=>d.id):
      group==='all'?places.map(d=>d.id):groups[Number(group)][1]
   for(const b of tabs)b.setAttribute('aria-pressed',!query&&b.dataset.group===group)
   choices.innerHTML=list.map(n=>{
     const d=places[n]
     const metres=Math.round(Math.hypot(d.position[0]-player.feet[0],d.position[2]-player.feet[2]))
     return '<button class="choice" data-place="'+n+'">'+icon('pin',17)+'<span>'+d.label+'</span><small>'+metres+' m</small>'+icon('forward',16)+'</button>'
   }).join('')||'<div class="none">没有匹配的地点</div>'
   choices.scrollTop=0
 }
 const active=id=>{for(const m of markers)m.classList.toggle('hot',m.dataset.place===id)}
 for(const el of [choices,holder.querySelector('.atlas')]){
   el.addEventListener('pointerover',e=>active(e.target.closest('[data-place]')?.dataset.place))
   el.addEventListener('pointerleave',()=>active(''))
   el.addEventListener('focusin',e=>active(e.target.closest('[data-place]')?.dataset.place))
 }
 holder.addEventListener('click',e=>{
   const button=e.target.closest('button')
   if(button?.dataset.place!==undefined){
     const id=Number(button.dataset.place)
     ui.panel(null)
     ui.jump(id)
   }else if(button?.dataset.group!==undefined){
     group=button.dataset.group
     field.value=''
     filter()
   }
 })
 field.addEventListener('input',filter)
 field.addEventListener('keydown',e=>{
   if(e.isComposing||e.keyCode===229)return
   if(e.key==='Enter')choices.querySelector('button')?.click()
   else if(e.key==='Escape'){e.preventDefault();ui.panel(null)}
 })
 return ()=>{field.value='';locate();active('');filter()}
}
