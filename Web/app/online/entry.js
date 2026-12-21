// Keep this entry independent of WebGL, ES modules, workers and the 3D download.
// Only a published Pages build receives the integrity manifest.
(function (config) {
 'use strict'
 var $=function(id){return document.getElementById(id)}
 var ua=navigator.userAgent, qq=/\bQQ\/|QQTheme\//i.test(ua), wx=/MicroMessenger\//i.test(ua)
 var inside=qq||wx, iphone=/(iPhone|iPad|iPod)/.test(ua)
 var browser=iphone?'Safari':/Android/i.test(ua)?'系统浏览器或 Chrome':'系统浏览器'
 var host=qq?'QQ':wx?'微信':'当前浏览器'
 var path=location.protocol+'//'+location.host+location.pathname.replace(/index\.html$/i,'')
 var requested=location.search
 function number(key,max,otherwise){
   var matched=new RegExp('(?:^|[?&])'+key+'=(\\d+)(?:&|$)').exec(requested)
   return matched&&Number(matched[1])<=max?Number(matched[1]):otherwise
 }
 var compat=number('compat',1,0), helpOnly=number('help',1,0), preview=number('preview',1,0)
 var scene={place:number('place',71,48),season:number('season',3,0),weather:number('weather',4,0),light:number('light',3,1)}
 var loading=true,started=false,failed=false,remember=null,shown=false,meta=$('support')
 var last=Date.now(),step=-1,where='',stageTimer
 var details=$('requirements'),field=$('address'),note=$('copy-note')
 function link(extra){
   var bits=[]
   if(scene.place!==48)bits.push('place='+scene.place)
   if(scene.season)bits.push('season='+scene.season)
   if(scene.weather)bits.push('weather='+scene.weather)
   if(scene.light!==1)bits.push('light='+scene.light)
   if(extra)bits.push(extra)
   return path+(bits.length?'?'+bits.join('&'):'')
 }
 function setNote(value){
   $('entry-note').hidden=!value
   $('entry-note').textContent=value
 }
 function sync(){
   $('normal-link').href=link('')
   $('recommend').href=link('compat=1')
   $('preview-link').href=link('preview=1')
   $('entry-preview').href=link('preview=1')
   field.value=link(compat?'compat=1':'')
 }
 function select(){
   field.hidden=false
   field.focus()
   field.select()
   field.setSelectionRange(0,field.value.length)
 }
 function copied(){
   field.hidden=true
   note.textContent='已复制，可粘贴到'+browser+'打开'
   $('copy-link').textContent='再次复制'
 }
 function manual(){
   var success=false
   try{select();success=document.execCommand('copy')}catch(e){}
   if(success)copied()
   else{
     field.hidden=false
     note.textContent='请长按上方网址，选择复制'
   }
 }
 $('copy-link').onclick=function(){
   try{
     if(navigator.clipboard&&navigator.clipboard.writeText){
       navigator.clipboard.writeText(field.value).then(copied,manual)
     }else manual()
   }catch(e){manual()}
 }
 field.onclick=select
 $('directions').textContent=inside?
   '点'+host+'右上角「···」，选择「在浏览器打开」。若没有这个选项，复制链接后粘贴到'+browser+'。':
   '如果当前窗口操作不灵敏，请复制链接，改用最新版'+browser+'打开。'
 if(inside)setNote('正在'+host+'中打开。滑动不顺时可切换流畅模式。')
 if(compat)setNote('流畅模式已开启 · 适合手机和内置浏览器')
 function show(status,message,cls){
   if(!shown)remember=document.activeElement
   if($('hud'))$('hud').setAttribute('inert','')
   sync()
   meta.hidden=false
   meta.setAttribute('data-state',cls)
   field.hidden=true
   note.textContent=''
   $('copy-link').textContent='复制漫游链接'
   $('support-title').textContent=status
   $('support-message').textContent=message
   $('support-close').hidden=failed||!!helpOnly
   $('preview-link').hidden=!!preview&&!failed
   details.open=!!helpOnly
   if(failed&&cls==='error'&&message.indexOf('WebGL')!==-1&&!window.WebGL2RenderingContext){
     $('recommend').hidden=true
   }
   if(compat&&!helpOnly){
     $('recommend').textContent=failed?'重试流畅模式':'重新打开流畅模式'
   }
   meta.scrollTop=0
   shown=true
   if(!loading)config.open=true
   if(!failed&&!helpOnly)$('support-close').focus()
 }
 function close(){
   if(failed||helpOnly)return
   meta.hidden=true;shown=false;config.open=false
   if($('hud'))$('hud').removeAttribute('inert')
   if(remember&&remember.focus)remember.focus()
 }
 $('support-close').onclick=close
 config.help=function(place){
   if(place&&typeof place.place==='number')scene=place
   var info=compat?'当前使用流畅模式。仍有卡顿时，请在系统浏览器打开，或先看校园图册。':
     '画面卡顿或摇杆反应慢时，可以试试流畅模式。它会降低绘制分辨率，保留完整校园导览、四季和天气。'
   show(inside?host+' 内打开指南':'漫游打开方式',info,'help')
 }
 $('entry-help').onclick=$('cards-help').onclick=function(){config.help()}
 config.fail=function(error){
   if(failed)return
   failed=true;loading=false
   clearInterval(stageTimer)
   var msg=String(error&&error.message||error||'')
   var title='校园暂时没能打开',tip='请检查网络后重新进入。也可以复制链接，换用系统浏览器，或先看校园图册。'
   if(/WebGL|WebGPU|图形设备/i.test(msg)){
     title='当前窗口无法显示三维校园'
     tip='请用支持 WebGL 2 或 WebGPU 的浏览器打开。若刚切回'+host+'，可以重新进入，或者先浏览图册。'
   }else if(/WebP|脚本|模块|syntax|内核|canvas|texture|shader/i.test(msg)){
     title='浏览器暂时无法加载漫游'
     tip='请更新'+browser+'，再打开网页链接。也可以试试不需要 3D 加速的校园图册。'
   }else if(navigator.onLine===false){
     title='网络已断开'
     tip='请在联网后重新打开。网页按位置读取校园数据，途中也需要网络。'
   }
   $('loader').hidden=false
   $('stage').textContent=title
   $('fault').textContent=tip
   $('retry').hidden=false
   $('normal-link').textContent=compat?'改用标准模式':'重新进入标准模式'
   show(title,tip,'error')
 }
 config.start=function(){started=true;last=Date.now()}
 config.at=function(place,season,light,weather){
   scene={place:place,season:season,weather:weather,light:light}
   sync()
 }
 config.progress=function(text,progress){
   if(failed)return
   var now=Math.floor(progress*100)
   if(text!==where||step!==now){last=Date.now();step=now;where=text}
   if(!loading){loading=true;step=-1}
   if(now>=96)setNote('正在生成画面，首次进入可能需要多等几秒')
 }
 config.ready=function(){
   loading=false
   if(shown){
     config.open=true
     if($('hud'))$('hud').setAttribute('inert','')
   }
   setNote('')
 }
 config.compat=!!compat
 config.switchMode=function(){
   location.assign(link(compat?'':'compat=1'))
 }
 config.open=false
 window.lmEntry=config
 sync()
 if(helpOnly){$('loader').hidden=true;config.help();return}
 var display
 if(preview){
   var shots=[[48,0,1,'南门'],[27,0,1,'紫藤长廊'],[28,1,1,'鹿鸣湖东岸'],[57,0,1,'高一（17）班'],
     [60,1,1,'图书馆阅览区'],[35,1,1,'田径场'],[2,2,1,'西门梧桐路'],[1,1,2,'宣德亭']]
   var pos=0,photo=$('campus-image'),gesture
   for(var i=0;i<shots.length;i++)if(scene.place===shots[i][0])pos=i
   display=function(dir){
     pos=(pos+dir+shots.length)%shots.length
     var shot=shots[pos]
     scene={place:shot[0],season:shot[1],light:shot[2],weather:0}
     $('card-title').textContent=shot[3]
     $('card-count').textContent='0'+(pos+1)+' / 0'+shots.length
     photo.alt=shot[3]+' · 三维漫游截图'
     $('image-failed').hidden=true
     photo.src='./views/'+shot[0]+'.webp'
     $('visit').href=link(inside?'compat=1':'')
   }
   photo.onerror=function(){$('image-failed').hidden=false}
   $('previous').onclick=function(){display(-1)}
   $('next').onclick=function(){display(1)}
   photo.addEventListener('touchstart',function(e){gesture=e.touches[0]})
   photo.addEventListener('touchend',function(e){
     if(!gesture||!e.changedTouches.length)return
     var end=e.changedTouches[0],dx=end.clientX-gesture.clientX
     if(Math.abs(dx)>34&&Math.abs(dx)>Math.abs(end.clientY-gesture.clientY))display(dx<0?1:-1)
     gesture=null
   })
   $('postcards').hidden=false
   $('loader').hidden=true
   display(0)
 }
 document.addEventListener('keydown',function(e){
   if(shown){if(e.key==='Escape'){e.stopImmediatePropagation();close()}return}
   if(preview&&(e.key==='ArrowLeft'||e.key==='ArrowRight'))display(e.key==='ArrowLeft'?-1:1)
 },true)
 if(preview)return
 var script=document.createElement('script')
 if(!('noModule' in script)||!window.fetch||!window.Promise||!window.URL){
   config.fail('浏览器内核');return
 }
 if((!navigator.gpu||compat)&&!window.WebGL2RenderingContext){
   config.fail('WebGL 2');return
 }
 stageTimer=setInterval(function(){
   if(failed||!loading||document.hidden)return
   var idle=Date.now()-last
   if(idle>11500)setNote('加载时间较长，可继续等待或点「打开帮助」')
   if(!started&&idle>48000)config.fail('脚本加载超时')
 },1800)
 document.addEventListener('visibilitychange',function(){last=Date.now()})
 script.type='module'
 script.src=config.main
 script.onerror=function(){config.fail('漫游入口加载失败')}
 script.onload=function(){if(!started)config.fail('脚本未能运行')}
 document.head.appendChild(script)
})(/* CONFIG */)
