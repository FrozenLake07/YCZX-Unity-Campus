// Source the versioned art and geometry only from a clean, extracted release.
const fs=require('node:fs'), path=require('node:path'), crypto=require('node:crypto')
const assert=require('node:assert/strict')
const root=path.resolve(process.argv[2]||'.')
const dest=path.join(__dirname,'site')
const manifest=path.join(root,'checksums.sha256')
assert(fs.existsSync(manifest),'Pass the unpacked release directory containing checksums.sha256')
const lines=fs.readFileSync(manifest,'utf8').trim().split(/\r?\n/)
const selected=[]
for(const row of lines){
  const key=row.slice(66)
  if(!/^site\/(data|art)\//.test(key))continue
  assert(/^[0-9a-f]{64}  /.test(row)&&/^site\/(art|data(\/(tiles|maps))?)\/[\w.-]+$/.test(key)&&!key.includes('..'))
  assert(!/^site\/art\/p-/.test(key),'Use the unmodified clean edition')
  const from=path.resolve(root,key)
  assert(!fs.lstatSync(from).isSymbolicLink()&&fs.statSync(from).isFile(),'Invalid release file '+key)
  const sum=crypto.createHash('sha256').update(fs.readFileSync(from)).digest('hex')
  assert.equal(sum,row.slice(0,64),key)
  selected.push([from,path.join(dest,key.slice(5))])
}
for(const key of ['data/index.json.gz','art/ground.webp','art/gallery.webp','art/print.webp'])
  assert(selected.some(([,to])=>to===path.join(dest,key)),'Missing resource '+key)
for(const dir of ['art','data'])assert(!fs.existsSync(path.join(dest,dir)),'Use an empty resource directory. Existing site/'+dir+' is kept intact.')
for(const [from,to] of selected){
  fs.mkdirSync(path.dirname(to),{recursive:true})
  fs.copyFileSync(from,to,fs.constants.COPYFILE_EXCL)
}
console.log('Verified and copied',selected.length,'assets.')
