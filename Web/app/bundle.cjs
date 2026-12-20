const path=require('node:path'),fs=require('node:fs'),esbuild=require('esbuild')
process.chdir(__dirname)
const local=null
const debug=process.argv.includes('--qa')
const outdir=path.resolve('../site')
fs.mkdirSync(outdir,{recursive:true})
esbuild.buildSync({
 entryPoints:['src/main.js','src/decode.js'],outdir,bundle:true,format:'esm',
 minify:!debug, legalComments:'inline',target:['es2022'],charset:'utf8',
 absWorkingDir:__dirname,nodePaths:[path.resolve(__dirname,'../node_modules')],define:{__QA__:String(debug),__ALBUM__:JSON.stringify(local)}
})
for(const file of ['index.html','style.css','emblem.svg'])fs.copyFileSync('src/'+file,path.join(outdir,file))
fs.copyFileSync('../atlas/campus.svg',path.join(outdir,'campus.svg'))
console.log('LuMing '+(debug?'QA':'web')+' '+(fs.statSync(path.join(outdir,'main.js')).size/1048576).toFixed(2)+' MiB')
