const path=require('node:path')
process.env.LM_SITE=path.resolve(__dirname,'site')
process.env.LM_DATA=path.join(process.env.LM_SITE,'data')
process.env.LM_PORT=process.env.LM_PORT||'8174'
require('./app/serve.cjs')
