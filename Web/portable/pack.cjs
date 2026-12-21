'use strict'
const fs=require('node:fs'),path=require('node:path'),zlib=require('node:zlib'),assert=require('node:assert/strict'),crypto=require('node:crypto')
const esbuild=require('esbuild')
const [source,output,mode]=process.argv.slice(2)
const lite=mode==='lite'
if(process.argv.includes('--with-album'))throw Error('Use the released public package')
const site=path.resolve(source),web=path.resolve(__dirname,'../app')
let decoder
const fromSite=k=>fs.readFileSync(path.join(site,k))
const data=k=>k==='decode.js'?decoder:fromSite(k)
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
   case 'decoders.js':
    js=swap(js,"new URL(globalThis.lmEntry?.worker||'./decode.js',import.meta.url)","globalThis.LuMingFiles.url('decode.js')")
    break
   case 'interface.js':
    js=swap(js,'src="emblem.svg"','src="'+logo+'"').replaceAll('鹿鸣四季','云游盐中')
    if(lite)js=swap(js,"'<h3>画面精度</h3>'+cluster('quality',modes)+","'<h3>画面精度 · 轻量版</h3>'+")
    break
   case 'guide.js':js=swap(js,'./campus.svg',atlas);break
   case 'main.js':
    if(lite){
     js=swap(js,"const mobile=compact||compatible","const mobile=true")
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
const baseline=esbuild.buildSync({...opts,entryPoints:['src/main.js','src/decode.js'],outdir:'build'})
decoder=Buffer.from(baseline.outputFiles.find(f=>path.basename(f.path)==='decode.js').contents)
// The release supplies assets. Always embed the decoder from the same source
// tree as the front end, including when the input is the original 17.6.1 ZIP.
const hashOf=key=>crypto.createHash('sha256').update(fromSite(key)).digest('hex')
const original=hashOf('main.js')==='119ab9965ef4d823befb9068711d4ab90437c45ec687cf21091c2a3e0e82725a'
if(original){
 assert.equal(hashOf('data/index.json.gz'),'08ac57dc0239e88372a5d6fad1aff6f632aa8b52d917a324af2b323e6fd5faf2')
 assert.equal(hashOf('decode.js'),'aff4a9ea46f4ffd1b23573ffca32423e0c7b1d70c3ef89c1987795b2987a55b1')
}else for(const f of baseline.outputFiles)assert(fromSite(path.basename(f.path)).equals(Buffer.from(f.contents)),'Matching bundle/version required')
const size=k=>k==='decode.js'?decoder.length:fs.statSync(path.join(site,k)).size
const total=[...keep].reduce((n,k)=>n+size(k),0)
const license=['LICENSE','Three-LICENSE.txt','LICENSES/CC0-1.0.txt','LICENSING.md'].map(f=>fs.readFileSync(path.resolve(site,'..','版权',f),'utf8')).concat(fs.readFileSync(path.join(web,'fflate-LICENSE.txt'),'utf8')).join('\n\n')
async function build(){
 const mod=(await esbuild.build({...opts,entryPoints:[entry],plugins:[adapt]})).outputFiles[0].text
 assert(!mod.includes('import.meta.url')&&!mod.includes('art/p-')&&!mod.match(/<\/script/i))
 const header=fs.readFileSync(path.join(web,'src/index.html'),'utf8').split('<script type="module"')[0]
  .replaceAll('./emblem.svg',logo).replaceAll('鹿鸣四季','云游盐中')
  .replace('<link rel="stylesheet" href="./style.css">',()=>'<style>'+fs.readFileSync(path.join(web,'src/style.css'),'utf8')+'</style>')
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
