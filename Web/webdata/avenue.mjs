// Three.js +Z is south. Mirror Blender's LM_道心展枝 and the desktop
// Grove.cginc westBend coefficients at the original planting pivots.
export const westRow=(x,z)=>x>=-139&&x<=-18&&(z>=147&&z<=147.8||z>=162.2&&z<=163.23)
export function bend(x,z){
 if(!westRow(x,z)||x< -116)return 0
 // The two flanking crowns begin over the white crossing. Only the
 // high, road-facing branches overlap. A clear trunk and sky gap remain.
 if(x> -42)return z<155?(x> -24?0:x> -31?.21:.79):-1.93
 if(x> -75)return z<155?(x> -47?1.42:x> -55?2.06:2.29):-(x> -49?2.69:x> -57?1.82:2.37)
 return z<155?
   (x< -108?0:x< -102?1.65:x< -94?2.75:x< -86?2.68:x< -79?2.12:2.29):
   -(x< -100?1.87:x< -79?2.25:2.37)
}
const smooth=t=>t<=0?0:t>=1?1:t*t*(3-2*t)
export function extend(x,z,y,depth){
 const a=bend(x,z)
 if(!a||y<=6.2)return 0
 return a*smooth((y-6.2)/(x< -79?1.94:2.95))*smooth(((depth-z)*Math.sign(a)-1.4)/(x< -79?3.7:4.9))
}
export function stretchCards(d){
 if(d.layer!==5)return
 const {position,uv,local}=d
 for(let i=0,j=0;j<position.length;i+=4,j+=3){
   const shift=extend(uv[i+2],uv[i+3],position[j+1],position[j+2])
   if(!shift)continue
   position[j+2]+=shift
   local[2]=Math.min(local[2],position[j+2])
   local[5]=Math.max(local[5],position[j+2])
 }
}
