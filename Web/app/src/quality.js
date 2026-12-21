export const qualities=['small','balanced','full']
const preference='LuMing.quality'

// An explicit mode in a link applies to this visit only.
export function initialQuality(params){
 if(params.get('compat')==='1')return 'small'
 const requested=params.get('quality')
 if(qualities.includes(requested))return requested
 try{
   const saved=localStorage.getItem(preference)
   if(qualities.includes(saved))return saved
 }catch{}
 return 'full'
}
export function rememberQuality(value){
 if(!qualities.includes(value))return
 try{localStorage.setItem(preference,value)}catch{}
}
