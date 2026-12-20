// A cut twig on one existing L1/L2 quad. The two coordinates after the
// petiole are the tip. The final pair are leaf width and relative irradiance.
// Mesh, depth and colour passes all use the same alpha-weighted area.
const spreads={
 3:[
  [.184,.503,.146,.166,.289,.653],
  [.209,.502,.126,.841,.261,.858],
  [.346,.513,.338,.082,.348,.815],
  [.419,.518,.418,.921,.299,.713],
  [.565,.509,.704,.132,.357,1.086],
  [.632,.491,.759,.842,.333,.837],
  [.634,.491,.978,.495,.347,1.251],
  [.236,.505,.523,.415,.294,1.125],
  [.382,.513,.617,.687,.253,1.051]
 ],
 1:[
  [.177,.502,.217,.086,.346,.725],
  [.233,.51,.172,.883,.336,.803],
  [.304,.512,.632,.065,.425,1.13],
  [.446,.511,.614,.952,.435,.891],
  [.501,.499,.909,.195,.319,.97],
  [.573,.495,.976,.707,.355,1.148],
  [.183,.498,.598,.427,.288,1.052]
 ],
 4:[
  [.18,.489,.412,.056,.494,.85],
  [.239,.512,.275,.94,.403,.76],
  [.404,.523,.965,.209,.487,1.09],
  [.424,.498,.94,.827,.446,.94],
  [.106,.49,.567,.484,.372,1.101]
 ]
}
export function paintShoot(slot,blade){
  const parts=spreads[slot]
  if(!parts)return blade
  const size=256,d=new Uint8Array(size*size*4),{size:N,data:texture}=blade
  for(let j=0;j<size;++j)for(let i=0;i<size;++i){
    const x=(i+.5)/size, y=(j+.5)/size
    const k=(j*size+i)*4
    const stem=x<.68&&x>.034&&Math.abs(y-.5+.012*Math.cos(x*9))<.013-.009*x
    d[k]=stem?167:143;d[k+1]=stem?114:149;d[k+2]=stem?71:137;d[k+3]=stem?255:0
  }
  // Apply 2x2 box sampling at a leaf edge. A premultiplied composite
  // keeps the painted vein colour when two leaves partly cover one texel.
  for(const [x0,y0,x1,y1,width,light] of parts){
    const a=x1-x0,b=y1-y0,len=Math.hypot(a,b)
    const ux=.91*a/(len*len),uy=.91*b/(len*len)
    const vx=-.91*b/(len*width),vy=.91*a/(len*width)
    const across=(uy<0?-.206:.173)*(light+.117)
    const min=Math.max(0,Math.floor((Math.min(x0,x1)-Math.abs(b)*width/len*.56)*size))
    const max=Math.min(size,Math.ceil((Math.max(x0,x1)+Math.abs(b)*width/len*.56)*size))
    const bottom=Math.max(0,Math.floor((Math.min(y0,y1)-Math.abs(a)*width/len*.56)*size))
    const top=Math.min(size,Math.ceil((Math.max(y0,y1)+Math.abs(a)*width/len*.56)*size))
    for(let j=bottom;j<top;++j)for(let i=min;i<max;++i){
      let r=0,g=0,h=0,mask=0
      const x=(i+.5)/size-x0,y=(j+.5)/size-y0
      const u=x*ux+y*uy+.045,v=x*vx+y*vy+.5
      if(u<=.01||u>=.99||v<=.01||v>=.99)continue
      for(let dy=-.25;dy<.4;dy+=.5)for(let dx=-.25;dx<.4;dx+=.5){
        const U=(u+(dx*ux+dy*uy)/size)*N|0,V=(v+(dx*vx+dy*vy)/size)*N|0
        const k=(V*N+U)*4,t=texture[k+3]
        mask+=t;r+=t*texture[k];g+=t*texture[k+1];h+=t*texture[k+2]
      }
      if(!mask)continue
      const k=(j*size+i)*4
      const fold=light*((v>.5?1+across:1-across)+.22*(u-.5))
      const before=(1-mask/1020)*d[k+3]*4,sum=mask+before
      d[k]=Math.min(255,(fold*r*(.742+.281*light)+d[k]*before)/sum)
      d[k+1]=Math.min(255,(fold*g+d[k+1]*before)/sum)
      d[k+2]=Math.min(255,(fold*h*(1.139-.149*light)+d[k+2]*before)/sum)
      d[k+3]=Math.round(sum/4)
    }
  }
  let mask=0
  for(let i=3;i<d.length;i+=4)mask+=d[i]
  return {data:d,size,area:mask/(size*size*255*.91*.91)}
}
