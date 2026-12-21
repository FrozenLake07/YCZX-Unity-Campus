// Retain the original ordering. Tight, consecutive bounds can reject whole
// runs of triangles without changing winding, blending or material indices.
export const blockSize=3*192
export function blocks(draw){
  const {position:p,index}=draw
  if(draw.matrices||draw.layer>2||index.length<4*blockSize)return
  const b=draw.blocks=new Float32Array(6*Math.ceil(index.length/blockSize))
  for(let start=0,k=0;start<index.length;start+=blockSize,k+=6){
    const end=Math.min(start+blockSize,index.length)
    let x0=Infinity,y0=Infinity,z0=Infinity,x1=-Infinity,y1=-Infinity,z1=-Infinity
    for(let i=start;i<end;i++){
      const j=index[i]*3,x=p[j],y=p[j+1],z=p[j+2]
      x0=Math.min(x0,x);y0=Math.min(y0,y);z0=Math.min(z0,z)
      x1=Math.max(x1,x);y1=Math.max(y1,y);z1=Math.max(z1,z)
    }
    b[k]=x0;b[k+1]=y0;b[k+2]=z0;b[k+3]=x1;b[k+4]=y1;b[k+5]=z1
  }
}
