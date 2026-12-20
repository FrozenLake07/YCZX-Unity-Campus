// Local-only preview. The asset directory is separate from the authoring workstation.
const http=require('node:http'),fs=require('node:fs'),path=require('node:path')
const folder=fs.existsSync(path.join(__dirname,'site','index.html'))?'site':'build'
const site=path.resolve(process.env.LM_SITE||path.join(__dirname,folder))
const data=path.resolve(process.env.LM_DATA||path.join(site,'data'))
const port=Number(process.env.LM_PORT||8176)
const mime={html:'text/html; charset=utf-8',css:'text/css',js:'text/javascript; charset=utf-8',webp:'image/webp',svg:'image/svg+xml',jpg:'image/jpeg',png:'image/png',wav:'audio/wav',ogg:'audio/ogg',woff2:'font/woff2',gz:'application/octet-stream',hdr:'application/octet-stream',bin:'application/octet-stream'}
const server=http.createServer((req,res)=>{
 const p=req.url.split('?')[0].replace(/^\/$/,'/index.html')
 function fail(code=404){res.writeHead(code);res.end()}
 if(!['GET','HEAD'].includes(req.method))return fail(405)
 if(!/^(127\.0\.0\.1|localhost)(:\d+)?$/.test(req.headers.host||''))return fail(403)
 const asset=/^\/data\/(index\.json\.gz|maps\/[a-f0-9]+\.webp|tiles\/[a-f0-9]+\.bin\.gz)$/.test(p)
 if(!asset&&!/^\/(index\.html|style\.css|campus\.svg|main\.js|decode\.js|emblem\.svg|art\/[\w-]+\.(webp|jpg|hdr|bin|wav|ogg|png|woff2))$/.test(p))return fail()
 const file=asset?path.join(data,p.slice(6)):path.join(site,p.slice(1))
 fs.stat(file,(error,s)=>{
  if(error||!s.isFile())return fail()
  const ext=p.split('.').at(-1)
  const immutable=asset&&!p.endsWith('index.json.gz')||/^\/art\/area-[a-f0-9]{24}\.bin$/.test(p)
  const etag='"'+s.size+'-'+Math.floor(s.mtimeMs)+'"'
  const hdr={'Cache-Control':immutable?'max-age=31536000, immutable':'no-cache',ETag:etag,'Cross-Origin-Resource-Policy':'same-origin','X-Content-Type-Options':'nosniff','Referrer-Policy':'no-referrer','Content-Security-Policy':"default-src 'self'; style-src 'self' 'unsafe-inline'; script-src 'self'; img-src 'self' data: blob:; worker-src 'self' blob:; object-src 'none'; base-uri 'none'; frame-ancestors 'none'"}
  if(/^\/art\/p-[a-f0-9]{24}\.webp$/.test(p))hdr['Cache-Control']='private, no-store'
  if(req.headers['if-none-match']===etag){res.writeHead(304,hdr);res.end();return}
  res.writeHead(200,{...hdr,'Content-Type':mime[ext],'Content-Length':s.size})
  if(req.method==='HEAD')return res.end()
  const fileStream=fs.createReadStream(file)
  fileStream.on('error',()=>res.destroy()).pipe(res)
  res.on('close',()=>fileStream.destroy())
 })
})
const home='http://127.0.0.1:'+port+'/'
function launch(){
 if(process.argv.includes('--open')&&process.platform==='win32'&&port===8176){
   require('node:child_process').spawn('explorer.exe',[home],{stdio:'ignore',windowsHide:true}).unref()
 }
}
server.on('error',err=>{
 if(err.code!=='EADDRINUSE')throw err
 http.get(home+'emblem.svg',result=>{
   const parts=[]
   result.on('data',data=>parts.push(data))
   result.on('end',()=>{
     if(result.statusCode===200&&Buffer.concat(parts).equals(fs.readFileSync(path.join(site,'emblem.svg'))))launch()
     else{console.error('Port is in use:',port);process.exitCode=1}
   })
 }).on('error',()=>{console.error('Unable to reach',home);process.exitCode=1})
})
server.listen(port,'127.0.0.1',()=>{
 console.log('LuMing '+home)
 console.log('Keep this window open while exploring. Press Ctrl+C to stop.')
 launch()
})
process.on('SIGINT',()=>server.close())
