// Byte-exact horizontal deltas in separate channels. Only the fourth
// classroom channel has redundant bytes: DeskDetail samples the floor
// every two centimetres and fills the intervening positions bilinearly.
export function expandContacts(src,w,h,school){
 const cells=w*h
 if(src.length!==cells*(school?3.25:4))throw Error('接触光照尺寸不符')
 const texels=new Uint8Array(cells*4)
 let next=0
 for(let c=0;c<4;c++){
   const step=school&&c===3?2:1
   for(let j=0;j<h;j+=step){
     let v=0,offset=(j*w)*4+c
     for(let i=0;i<w;i+=step,offset+=step*4){
       v+=src[next++]
       texels[offset]=v
     }
   }
 }
 if(school){
   const tw=w/3,th=h/3
   for(let j=0;j<h;j++)for(let i=0;i<w;i++){
     if(!(j&1)&&!(i&1))continue
     const p=((j&~1)*w+(i&~1))*4+3
     const a=(i&1)&&i%tw!==tw-1?8:0,b=(j&1)&&j%th!==th-1?w*8:0
     texels[(j*w+i)*4+3]=(texels[p]+texels[p+a]+texels[p+b]+texels[p+a+b]+2)>>2
   }
 }
 return texels
}

