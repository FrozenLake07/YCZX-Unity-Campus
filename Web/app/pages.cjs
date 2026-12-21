// Make a static public site from the verified, photo-free release.
// Usage from Web/  npm run pages -- <public LuMing directory> <new output directory>
'use strict'
const assert=require('node:assert/strict')
const fs=require('node:fs')
const path=require('node:path')
const zlib=require('node:zlib')
const crypto=require('node:crypto')
const esbuild=require('esbuild')
const {arrival,skyLevel,deskLevel}=require('./online/arrival.mjs')
assert(process.argv[2]&&process.argv[3],'Expected the public LuMing directory and a separate site output directory')
const src=path.resolve(process.argv[2]),dest=path.resolve(process.argv[3])
const online=path.join(__dirname,'online')
assert(dest!==src&&!dest.startsWith(src+path.sep))
const sha=buf=>crypto.createHash('sha256').update(buf).digest('hex')
const read=(folder,k)=>fs.readFileSync(path.join(folder,k))
const indexFile='data/index.dat'
const application='云游盐中'
assert.equal(sha(read(src,'checksums.sha256')),'55f287f6c95d7c563be1978f99ee01c15e21601dd3d75ac37885b8dd912175f7',
  'Expected the original public v17.6.1 archive with the approved asset manifest')
const publicScript='119ab9965ef4d823befb9068711d4ab90437c45ec687cf21091c2a3e0e82725a'
const shipped=read(src,'checksums.sha256').toString().trim().split(/\r?\n/).map(line=>{
  const [sum,file]=line.split('  ')
  assert.match(sum,/^[\da-f]{64}$/)
  assert(file&&!path.isAbsolute(file)&&!file.includes('..')&&!file.includes('\\'))
  return [file,sum]
})
const expected=new Map(shipped)
assert.equal(expected.size,shipped.length)
assert.equal(expected.get('site/main.js'),publicScript,'Unexpected input edition')
assert(!shipped.some(([k])=>k.startsWith('site/art/p-')||/(\.mp4|\.mov|\.webm|\.mkv|\.zip|\.jpeg|\.jpg|\.blend)$/i.test(k)))
const consumed=new Set(), shippedFiles=new Map()
function input(k) {
  const bytes=read(src,k)
  assert.equal(sha(bytes),expected.get(k),k)
  consumed.add(k)
  return bytes
}
function asset(k){return input('site/'+k)}
function write(k,data){
  assert(/^[A-Za-z0-9_./-]+$/.test(k)&&!k.startsWith('/')&&!k.includes('..')&&!shippedFiles.has(k))
  assert(!/\.(?:gz|exe|cmd|ps1|bat|mjs|cjs|map|mp4|webm|zip|env|mov|pdb|pem|jpe?g)$/i.test(k))
  const file=path.join(dest,k)
  assert(file.startsWith(dest+path.sep))
  if(!Buffer.isBuffer(data))data=Buffer.from(data)
  assert(data.length<25*1024**2)
  fs.mkdirSync(path.dirname(file),{recursive:true})
  if(!fs.existsSync(file)||!fs.readFileSync(file).equals(data))fs.writeFileSync(file,data)
  shippedFiles.set(k,sha(data))
}
function checkDirectory(dir){
  assert(!fs.lstatSync(dir).isSymbolicLink())
  const entries=[]
  for(const k of fs.readdirSync(dir,{withFileTypes:true})){
    assert(!k.isSymbolicLink())
    const file=path.join(dir,k.name)
    if(k.isDirectory()) {
      assert(['icons','views','art','data','data/maps','data/tiles','licenses','licenses/LICENSES'].includes(path.relative(dest,file).replaceAll('\\','/')))
      entries.push(...checkDirectory(file))
    }else{
      assert(k.isFile())
      entries.push(path.relative(dest,file).replaceAll('\\','/'))
    }
  }
  return entries
}
function assemble(){
  const db=JSON.parse(zlib.gunzipSync(asset('data/index.json.gz')))
  assert.equal(db.landmarks.length,72)
  assert.equal(db.files.length,4106)
  const packed=new Set()
  for(const [k,ids] of db.packs){
    assert.match(k,/^art\/area-[a-f0-9]{24}\.bin$/)
    const data=asset(k)
    assert.equal(k,'art/area-'+sha(data).slice(0,24)+'.bin')
    let offset=0
    for(const i of ids) {
      assert(!packed.has(i))
      const f=db.files[i]
      const block=data.subarray(offset,offset+f.bytes)
      assert.equal(f.url,'tiles/'+sha(block).slice(0,20)+'.bin.gz')
      assert.equal(block.length,f.bytes)
      packed.add(i)
      offset+=f.bytes
    }
    assert.equal(offset,data.length)
    write(k,data)
  }
  // No dependence on a particular host's treatment of double suffixes
  // or transparent content decoding. The built-in decoder recognizes gzip.
  for(const [i,f] of db.files.entries()){
    const old=f.url
    assert.match(old,/^tiles\/[a-f0-9]{20}\.bin\.gz$/)
    f.url=old.replace(/\.bin\.gz$/,'.dat')
    if(packed.has(i))continue
    const bytes=asset('data/'+old)
    assert.equal(bytes.length,f.bytes)
    assert.equal(old,'tiles/'+sha(bytes).slice(0,20)+'.bin.gz')
    write('data/'+f.url,bytes)
  }
  // Strip source-only normals/roughness pointers to textures never shipped or requested.
  const maps=new Set()
  for(const [group,items] of Object.entries(db.textures))for(const [key,meta] of Object.entries(items)){
    if(group!=='atlas'&&!/^(leaf|leafSmall|bark|barkN|leafN)$/.test(key)){
      delete items[key]; continue
    }
    assert.match(meta.url,/^maps\/[a-f0-9]{20}\.webp$/)
    const k='data/'+meta.url
    if(maps.has(k))continue
    const bytes=asset(k)
    assert.equal(meta.bytes,bytes.length)
    assert.equal(meta.url,'maps/'+sha(bytes).slice(0,20)+'.webp')
    maps.add(k);write(k,bytes)
  }
  const entryPacks=arrival(db,key=>read(dest,key),write)
  const json=JSON.stringify(db)
  assert(!json.includes('.gz')&&!json.includes('art/p-'))
  write(indexFile,zlib.gzipSync(json,{level:9}))
  for(const name of 'glass256.bin glass512.bin lake.bin shelter.bin Atrium1.bin Atrium2.bin badge.webp Campus1.bin Campus2.bin canopy.wav foot.wav ground-mobile.webp ground.webp School.bin LMReading.bin Library.bin gallery.webp gallery-mobile.webp print.webp rushes.wav hemisphere.bin surface512.bin surface1024.bin'.split(' '))write('art/'+name,asset('art/'+name))
  const desks='art/School-mobile.bin'
  write(desks,deskLevel(read(dest,'art/School.bin')))
  const sky='art/hemisphere-mobile.bin'
  write(sky,skyLevel(read(dest,'art/hemisphere.bin')))
  for(const f of ['emblem.svg','campus.svg'])write(f,asset(f))
  for(const f of ['index.html','style.css','main.js','decode.js'])asset(f) // Verify and replace only the web client.
  for(const f of ['LICENSE','LICENSING.md','LICENSES/CC0-1.0.txt','Three-LICENSE.txt'])write('licenses/'+f,input('版权/'+f))
  write('licenses/fflate-LICENSE.txt',read(__dirname,'fflate-LICENSE.txt'))
  for(const f of ['apple-touch-icon.png','icons/icon-192.png','icons/icon-512.png','icons/maskable-512.png','manifest.json'])write(f,read(online,f))
  for(const id of [1,2,27,28,35,48,57,60]){
    const name='views/'+id+'.webp'
    write(name,read(online,name))
  }
  assert.deepEqual([...expected.keys()].filter(f=>f.startsWith('site/')&&!consumed.has(f)),[])
  const {outputFiles}=esbuild.buildSync({
    entryPoints:['src/main.js','src/decode.js'],absWorkingDir:__dirname,
    bundle:true,write:false,outdir:'build',format:'esm',minify:true,legalComments:'inline',
    target:['es2020'],charset:'utf8',define:{__QA__:'false',__ALBUM__:'null'}
  })
  for(const file of outputFiles){
    const key=path.basename(file.path)
    const js=file.text.replaceAll('鹿鸣四季',application).replace('LuMing 17.6',application+' 17.6.1')
      .replace('请检查本地服务后重试','请检查网络后重试').replace('data/index.json.gz',indexFile)
    assert(!/data\/index\.json\.gz|本地服务|art\/p-|p-[a-f0-9]{24}\.webp|window\.tour=/.test(js),key)
    if(key==='main.js')assert(js.includes('./'+indexFile)&&js.includes('./decode.js'))
    if(key==='decode.js')assert(!/\b(?:import\.meta|export\s*\{)/.test(js))
    write(key,js)
  }
  function versioned(key){
    assert(shippedFiles.has(key),key)
    return './'+key+'?v='+shippedFiles.get(key).slice(0,16)
  }
  const index=versioned(indexFile)
  const {atlas,garden,...groups}=db.textures
  const warm=[indexFile,...entryPacks,sky,...'surface512.bin glass256.bin Campus2.bin Atrium2.bin lake.bin shelter.bin ground-mobile.webp badge.webp'.split(' ').map(name=>'art/'+name),
    ...[atlas.treesSmall,atlas.crownsSmall,garden.bark,garden.leafSmall,...Object.values(groups).map(g=>g.leafSmall).filter(Boolean)].map(f=>'data/'+f.url)]
  const assets=Object.fromEntries(warm.map(k=>{
    assert(shippedFiles.has(k),k)
    return [k===indexFile?index.slice(2):k,shippedFiles.get(k)]
  }))
  const config={index,worker:versioned('decode.js'),main:versioned('main.js'),sky,desks,assets,version:sha(JSON.stringify(assets)).slice(0,16)}
  const css=read(__dirname,'src/style.css').toString()
  write('style.css',css)
  const styles=css+'\n'+read(online,'entry.css')
  const startup=read(online,'entry.js').toString().replace('/* CONFIG */',()=>JSON.stringify(config))
  assert(!/<\/script>/i.test(startup)&&!/<\/style>/i.test(styles))
  const html=read(online,'index.html').toString().replace('/* STYLES */',()=>styles).replace('/* STARTUP */',()=>startup)
  assert(html.includes(config.main)&&html.includes(styles))
  write('index.html',html)
  write('.nojekyll','')
  return {landmarks:db.landmarks.length,areas:db.packs.length,packed:packed.size,loose:db.files.length-packed.size,maps:maps.size,arrival:entryPacks.length,cacheVersion:config.version}
}
async function run(){
  if(fs.existsSync(dest)){
    const old=checkDirectory(dest)
    assert(!old.length||old.includes('.nojekyll')&&old.includes('index.html')&&read(dest,'index.html').includes('lmEntry'),
      'Use a fresh empty output directory')
  }
  const summary=assemble()
  const files=checkDirectory(dest).sort()
  assert.deepEqual(files,[...shippedFiles.keys()].sort())
  let bytes=0,largest=0
  const digest=crypto.createHash('sha256')
  for(const k of files) {
    const b=read(dest,k)
    assert.equal(sha(b),shippedFiles.get(k),k)
    if(/\.(?:html|css|js|md|json|svg|txt)$/.test(k)){
      const raw=b.toString()
      assert(!/(?:gh[pousr]_[a-zA-Z0-9]{32,}|github_pat_|bearer\s+[A-Za-z0-9._-]{22,}|BEGIN [A-Z\s]*PRIVATE KEY|[CEF]:[\\/]Users|p-[a-f0-9]{24}\.webp|localhost|127\.0\.0\.1|鹿鸣四季|<video\b|\.mp4\b)/i.test(raw),k)
    }
    digest.update(sha(b)+'  '+k+'\n')
    bytes+=b.length
    largest=Math.max(largest,b.length)
  }
  console.log({dest,files:files.length,bytes,largest,...summary,digest:digest.digest('hex')})
}
run().catch(e=>{console.error(e);process.exitCode=1})
