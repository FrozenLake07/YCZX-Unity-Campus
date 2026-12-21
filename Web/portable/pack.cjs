'use strict'
const fs=require('node:fs'),path=require('node:path'),zlib=require('node:zlib'),assert=require('node:assert/strict'),crypto=require('node:crypto')
const esbuild=require('esbuild')
const [source,output,mode]=process.argv.slice(2)
const lite=mode==='lite'
if(process.argv.includes('--with-album'))throw Error('Use the released public package')
const site=path.resolve(source),web=path.resolve(__dirname,'../app')
const data=k=>fs.readFileSync(path.join(site,k))
const uri=k=>'data:image/svg+xml;base64,'+data(k).toString('base64')
const logo=uri('emblem.svg'),atlas=uri('campus.svg')
const opts={absWorkingDir:web,bundle:true,format:'esm',minify:true,legalComments:'inline',target:['es2022'],charset:'utf8',nodePaths:[path.resolve(__dirname,'../node_modules')],define:{__QA__:'false',__ALBUM__:'null'},write:false}
const entry=path.join(web,'src','main.js')
function swap(s,from,to){assert(s.includes(from),from);return s.replace(from,()=>to)}
const adapt={name:'portable',setup(build){
 build.onLoad({filter:/\.(m?js)$/},args=>{
  if(!args.path.startsWith(path.join(web,'src')+path.sep))return
  let js=fs.readFileSync(args.path,'utf8').replaceAll('fetch(','globalThis.LuMingFiles.response(')
  switch(path.basename(args.path)){
   case 'stream.js':js=swap(js,"new URL('./decode.js',import.meta.url)","globalThis.LuMingFiles.url('decode.js')");js=swap(js,",{type:'module'})",")");js=swap(js,"w.onerror=e=>this.report(e.message||'分块工作线程无法启动')","w.onerror=e=>this.onFatal?.(new Error(e.message||'请在浏览器中重新打开离线文件'))");break
   case 'sections.js':js=swap(js,'if(!entry){worker.postMessage(request);return}',"if(!entry){const payload=await globalThis.LuMingFiles.bytes('data/'+request.url);worker.postMessage({...request,payload},[payload]);return}");break
   case 'textures.js':js=swap(js,'loadAsync(url)','loadAsync(globalThis.LuMingFiles.url(url))');break
   case 'interface.js':
    js=swap(js,'src="emblem.svg"','src="'+logo+'"').replaceAll('鹿鸣四季','云游盐中')
    if(lite)js=swap(js,"'<h3>画面精度</h3>'+cluster('quality',modes)+","'<h3>画面精度 · 轻量版</h3>'+")
    break
   case 'guide.js':js=swap(js,'./campus.svg',atlas);break
   case 'main.js':
    if(lite){
     js=swap(js,"const mobile=matchMedia('(pointer:coarse)').matches||innerWidth<780","const mobile=true")
     js=swap(js,"const quality=['small','balanced','full'].includes(requested)?requested:(mobile?'small':'balanced')","const quality='small'")
    }
  }
  return {contents:js,loader:'js'}
 })
}}
const index=JSON.parse(zlib.gunzipSync(data('data/index.json.gz')))
const keep=new Set(['decode.js','data/index.json.gz'])
// Never include personal mementos, local server, user data, or a script from the personal build.
const art='Atrium2.bin badge.webp Campus2.bin canopy.wav foot.wav gallery-mobile.webp glass256.bin ground-mobile.webp hemisphere.bin lake.bin Library.bin LMReading.bin print.webp rushes.wav School.bin shelter.bin surface512.bin'.split(' ')
if(!lite)art.push(...'Atrium1.bin Campus1.bin gallery.webp glass512.bin ground.webp surface1024.bin'.split(' '))
for(const a of art)keep.add('art/'+a)
const tx=index.textures
for(const t of [tx.atlas.treesSmall,tx.atlas.crownsSmall,tx.garden.bark,...['garden','pine','shrub0','shrub1','shrub2'].map(n=>tx[n].leafSmall)])keep.add('data/'+t.url)
if(!lite)for(const k of fs.readdirSync(path.join(site,'data/maps')))if(k.endsWith('.webp'))keep.add('data/maps/'+k)
const highest=new Map()
for(const e of index.files)highest.set(e.key,Math.max(e.lod,highest.get(e.key)??0))
const wants=e=>!lite||e.lod>=Math.min(highest.get(e.key),e.kind==='tree'?2:['botany','lotus'].includes(e.kind)?1:0)
const location=new Map()
for(const [file,ids] of index.packs){
 assert.match(file,/^art\/area-[0-9a-f]{24}\.bin$/)
 let total=0
 for(const i of ids){
  const e=index.files[i]
  assert(e&&!location.has(e.url))
  if(wants(e))keep.add(file)
  total+=e.bytes
  location.set(e.url,file)
 }
 assert.equal(total,fs.statSync(path.join(site,file)).size)
}
for(const e of index.files)if(wants(e)&&!location.has(e.url))keep.add('data/'+e.url)
for(const k of keep)assert(/^(decode\.js|art\/[\w.-]+|data\/(maps\/|tiles\/)?[\w.-]+)$/.test(k)&&!k.startsWith('art/p-'),k)
const size=k=>fs.statSync(path.join(site,k)).size
const total=[...keep].reduce((n,k)=>n+size(k),0)
const license=['LICENSE','Three-LICENSE.txt','LICENSES/CC0-1.0.txt','LICENSING.md'].map(f=>fs.readFileSync(path.resolve(site,'..','版权',f),'utf8')).join('\n\n')
async function build(){
 const baseline=esbuild.buildSync({...opts,entryPoints:['src/main.js','src/decode.js'],outdir:'build'})
 for(const f of baseline.outputFiles)assert(data(path.basename(f.path)).equals(Buffer.from(f.contents)),'Matching bundle/version required')
 const mod=(await esbuild.build({...opts,entryPoints:[entry],plugins:[adapt]})).outputFiles[0].text
 assert(!mod.includes('import.meta.url')&&!mod.includes('art/p-')&&!mod.match(/<\/script/i))
 const header=data('index.html').toString().split('<script type="module"')[0]
  .replaceAll('./emblem.svg',logo).replaceAll('鹿鸣四季','云游盐中')
  .replace('<link rel="stylesheet" href="./style.css">',()=>'<style>'+data('style.css').toString()+'</style>')
  .replace('正在读取校园地图','请用浏览器打开此文件。若手机只显示预览，请使用在线版。')
 fs.mkdirSync(path.dirname(output),{recursive:true})
 const file=fs.openSync(output,'w')
 const write=s=>{const buf=Buffer.from(s);let offset=0;while(offset<buf.length)offset+=fs.writeSync(file,buf,offset,buf.length-offset)}
 try{
  write(header+'<script>'+fs.readFileSync(path.join(__dirname,'inline.js'),'utf8')+'</script>\n')
  let sofar=0
  for(const k of keep){
   const bytes=data(k),type=({'js':'text/javascript','webp':'image/webp','wav':'audio/wav'})[k.split('.').pop()]||'application/octet-stream'
   sofar+=bytes.length
   for(let start=0;start<bytes.length;start+=786432){
    const end=Math.min(bytes.length,start+786432)
    write('<script type="application/octet-stream">'+bytes.toString('base64',start,end)+'</script><script>LuMingFiles.take("'+(end===bytes.length?k:'')+'","'+type+'",'+Math.floor(100*sofar/total)+')</script>\n')
   }
  }
  write('<script type="module">LuMingFiles.check('+keep.size+','+total+');\n'+mod+'\n</script>\n')
  write('<template id="credits"><pre>'+license.replaceAll('&','&amp;').replaceAll('<','&lt;')+'</pre></template></body></html>\n')
 }finally{fs.closeSync(file)}
 const hash=crypto.createHash('sha256')
 for await(const block of fs.createReadStream(output))hash.update(block)
 console.log(JSON.stringify({mode,resources:keep.size,locations:index.landmarks.length,groups:highest.size,blocks:index.files.filter(wants).length,bytes:fs.statSync(output).size,sha256:hash.digest('hex')}))
}
build().catch(e=>{console.error(e.stack);process.exitCode=1})
