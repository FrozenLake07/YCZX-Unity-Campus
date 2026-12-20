// Black swan family. Coordinates are metres on the Three XZ plane, +Z south.
// Navigation is constrained to the surveyed open water and western landing.
// No waypoint is an animation key. Every bird chooses and reaches its own goals.
const homes=[[31.60,191.21,1.05],[34.69,193.39,.98],[32.38,190.92,.298],[32.65,191.53,.283],[35.44,193.04,.276],[35.76,193.60,.262]]
const min=Math.min,max=Math.max,clamp=(x,a,b)=>max(a,min(b,x))
const {hypot,cos,sin,atan2,PI}=Math
const tau=PI*2
export const STEP=1/60
export const WATER=-.322
const smooth=x=>x*x*(3-2*x)
const approach=(a,b,k)=>a+(b-a)*(1-Math.exp(-k*STEP))
const angle=(a,b)=>atan2(sin(b-a),cos(b-a))
const inBoat=(x,z)=>x>37.44&&x<42.22&&z>190.21&&z<196.54
export const clearLake=(x,z)=>x>=30.76&&x<=59.3&&z>=178.52&&z<=209.2&&
 (x>=33.68||(z>=189.31&&z<=194.99))&&!inBoat(x,z)
function confine(q,x,z){
 x=clamp(x,30.76,59.3);z=clamp(z,178.52,209.2)
 if(x<33.68&&(z<189.31||z>194.99)){
   if(q.x>=33.68)x=33.68
   else z=clamp(z,189.31,194.99)
 }
 if(inBoat(x,z)){
   if(q.x<=37.44)x=37.44
   else if(q.x>=42.22)x=42.22
   else if(q.z<=190.21)z=190.21
   else z=196.54
 }
 q.x=x;q.z=z
}
// Segment against a rectangle with strictly open edges.
function wet(x,z,u,v){
 if((x<33.68)!==(u<33.68)){
   const j=z+(v-z)*(33.68-x)/(u-x)
   if(j<189.31||j>194.99)return false
 }
 if(max(x,u)<=37.44||min(x,u)>=42.22||max(z,v)<=190.21||min(z,v)>=196.54)return true
 const a=(37.44-x)/(u-x||1e-10),b=(42.22-x)/(u-x||1e-10)
 const c=(190.21-z)/(v-z||1e-10),d=(196.54-z)/(v-z||1e-10)
 return min(max(a,b),max(c,d),1)<=max(min(a,b),min(c,d),0)
}
const corners=[[34.13,189.91],[34.13,194.37],[36.74,189.56],[42.82,189.56],[36.74,197.16],[42.82,197.16]]
function route(x,z,u,v){
 if(wet(x,z,u,v))return null
 let cost=1e4,best=null
 for(const a of corners){
   const [ax,az]=a
   if(!wet(x,z,ax,az))continue
   const d=hypot(x-ax,z-az)
   if(wet(ax,az,u,v)){
     const w=d+hypot(ax-u,az-v)
     if(w<cost){cost=w;best=a}
   }else for(const [bx,bz] of corners){
     if(!wet(ax,az,bx,bz)||!wet(bx,bz,u,v))continue
     const w=d+hypot(ax-bx,az-bz)+hypot(bx-u,bz-v)
     if(w<cost){cost=w;best=a}
   }
 }
 return best
}
export const gapFor=(a,b)=>.476*(a.s+b.s)+.075
// Keep the bill's swept path clear. The hull rectangle is already padded
// for a full-size floating bird. Only the tip may enter its outer margin.
function forage(q,flock){
 const fx=cos(q.a),fz=sin(q.a)
 const reach=q.s*(q.young?.765:q.i?.942:1.05)
 const tx=q.x+reach*fx,tz=q.z+reach*fz
 if(tx<29.99||tx<33.05&&(tz<188.93||tz>195.44))return false
 if(tx>38.09&&tx<41.66&&tz>190.83&&tz<195.95)return false
 for(const other of flock){
   if(q===other)continue
   let dx=other.x-q.x,dz=other.z-q.z
   if(dx*dx+dz*dz>3.73)continue
   const h=clamp(dx*fx+dz*fz,.32*q.s,reach)
   const safe=.35*other.s+.125*q.s
   dx-=h*fx;dz-=h*fz
   if(dx*dx+dz*dz<safe*safe)return false
 }
 return true
}
function start([x,z,s],i){
 const parent=i<2?i:i<4?0:1
 const a=i%2?PI*.91:PI*1.06
 return {i,parent,x,z,s,young:i>1,a,goalX:i===1?31.83:31.14,goalZ:i===1?194.14:190.07,
   vx:0,vz:0,turn:0,dip:0,dipUntil:0,glance:0,alert:0,cruise:.44+i*.032,rest:0,nextLook:.25+i*.17,
   phase:i*2.78,mode:'swim',strokes:0,travel:0,rests:0,feeds:0,flees:0,
   visits:0,deadline:i===0?7:11,ox:x,oz:z,oa:a,detour:null,
   vigilance:0,settle:0,effort:0,scan:0,headUntil:0,
   odip:0,oturn:0,ogaze:0,opower:0,oreact:0,osettle:0,ophase:i*2.78,ostroke:0,lookSide:i%2?1:-1,nextAim:0,progress:5+i*.03,prevX:x,prevZ:z}
}
export class ReedFamily{
 constructor(seed=70996){
   this.all=homes.map(start)
   this.seed=seed
   this.clock=0
   this.acc=0
   this.px=1e5;this.pz=1e5;this.still=0
 }
 random(){
   this.seed=(Math.imul(1664525,this.seed)+1013904223)>>>0
   return this.seed/4294967296
 }
 destination(q,x,z){
   const t={x:q.x,z:q.z}
   confine(t,x,z)
   q.goalX=t.x;q.goalZ=t.z
   q.nextAim=0
   q.deadline=this.clock+8+hypot(t.x-q.x,t.z-q.z)*3.95
 }
 rest(q){
   const feed=this.random()<.64
   q.rest=this.clock+(feed?1.65:1.2)+this.random()*(q.young?1.64:feed?2.89:4.12)
   q.lookSide=this.random()>.5?1:-1
   q.dipUntil=feed?q.rest-.15:0
   q.rests++
   if(feed)q.feeds++
 }
 visit(q){
   // Mix near passes, occasional longer circuits, and returns to the group.
   q.visits++
   const other=this.all[1-q.i]
   const r=this.random()
   q.cruise=.33+.285*this.random()
   if(q.visits%7===0 && q.x<37){
     this.destination(q,43.8+this.random()*4.9,q.i?198+this.random()*3:185+this.random()*3)
   }else if(r<.2&&other.x<37&&hypot(other.x-q.x,other.z-q.z)>5){
     this.destination(q,other.x+.6,other.z+(q.i?1.25:-1.25))
   }else if(r<.43&&q.x<37.4){
     this.destination(q,34.38+2.13*this.random(),q.i?196.2+2.4*this.random():186.4+2.7*this.random())
   }else{
     const side=q.x>33.8?31.13+this.random()*1.3:34.2+this.random()*2.6
     this.destination(q,side,189.88+this.random()*4.42)
   }
 }
 decide(q,px,pz,d){
   const t=this.clock
   const young=q.young,leader=this.all[q.parent]
   // A quiet observer on the grass is less alarming than an approaching one.
   const calm=smooth(clamp((this.still-1.2)/9,0,1))
   if(d<(young?2.98:3.48)-calm*.91&&t>=q.alert-.7){
     q.alert=t+2.16+this.random()*.92;q.flees++
     q.rest=0;q.dipUntil=0
     let nx=(q.x-px)/max(.01,d),nz=(q.z-pz)/max(.01,d)
     if(d<.02){nx=1;nz=sin(q.phase)*.65}
     if(q.x<33.71&&nx<.2){nx=.44;nz=q.z<192?1:-1}
     if(q.x<35&&px<32.4)nx=max(.68,nx)
     let u=q.x+nx*4.14,v=q.z+nz*3.26
     if(young){
       // A startled cygnet tends to wheel towards its parent.
       u=.42*u+.58*(leader.x+nx*1.29)
       v=.42*v+.58*(leader.z+nz*1.29)
     }
     if(inBoat(u,v)){
       // Route around a free end of the mooring.
       if(q.x<=37.44||q.x>=42.22){
         u=q.x<=37.44?36.81:42.75
         v=q.z<193.39?189.49:197.21
       }else{
         v=q.z<=190.21?189.66:197.14
         u=q.x<39.82?36.81:42.75
       }
     }
     this.destination(q,u,v)
   }
   if(t>=q.alert){
     if(young){
       const r=hypot(q.x-leader.x,q.z-leader.z)
       const wing=(q.i%2?1:-1)*(.373+.15*sin(.64*t+q.phase))
       const trail=.79+.18*(q.i%2)+.147*sin(.478*t+q.phase)
       const u=leader.x-cos(leader.a)*trail-sin(leader.a)*wing
       const v=leader.z-sin(leader.a)*trail+cos(leader.a)*wing
       const join=r>2.74||leader.alert>t
       if(join)q.rest=q.dipUntil=0
       else if(t>q.rest+2.23&&leader.rest>t&&r<1.23&&this.random()<.37)this.rest(q)
       this.destination(q,join?leader.x:u,join?leader.z:v)
       q.cruise=clamp(.446+r*.163,.43,1.12)
     }else if(q.rest&&t>q.rest){
       q.rest=q.dipUntil=0
       this.visit(q)
     }else if(!q.rest&&(t>q.deadline||hypot(q.x-q.goalX,q.z-q.goalZ)<.36)){
       this.rest(q)
     }
   }
   if(t>q.progress){
     if(!young&&t>q.rest&&t>q.alert&&hypot(q.x-q.prevX,q.z-q.prevZ)<.18)this.visit(q)
     q.prevX=q.x;q.prevZ=q.z;q.progress=t+4.5
   }
   if(t>=q.headUntil){
     q.scan=(this.random()*2-1)*(young?.36:.52)
     q.headUntil=t+.65+this.random()*2.91
   }
   q.nextLook=t+.11+this.random()*.16
 }
 frame(dt,pos,observerHeight=pos?.y??1.6){
   if(!Number.isFinite(dt)||dt<=0)return
   this.acc+=min(.125,dt)
   const visible=observerHeight<4.15&&observerHeight>-1.3&&Number.isFinite(pos?.x)&&Number.isFinite(pos?.z)
   const x=visible?pos.x:1e5,z=visible?pos.z:1e5
   while(this.acc+1e-9>=STEP){
     if(hypot(x-this.px,z-this.pz)>.04){
       this.px=x;this.pz=z;this.still=0
     }else this.still+=STEP
     this.integrate(STEP,x,z)
     this.acc-=STEP
   }
   if(this.acc<0)this.acc=0
 }
 integrate(dt,px,pz){
   const flock=this.all,t=this.clock+=dt
   for(const q of flock){
     const d=hypot(q.x-px,q.z-pz)
     q.ox=q.x;q.oz=q.z;q.oa=q.a;q.ogaze=q.glance;q.oturn=q.turn
     q.odip=q.dip;q.ophase=q.phase;q.ostroke=q.strokes
     q.oreact=q.vigilance;q.osettle=q.settle;q.opower=q.effort
     if(t>q.nextLook||d<1.95&&t>=q.alert)this.decide(q,px,pz,d)
     const alarm=t<q.alert
     const quiet=t<q.rest&&!alarm
     if(t>=q.nextAim){
       q.detour=route(q.x,q.z,q.goalX,q.goalZ);q.nextAim=t+.236
     }
     const rx=(q.detour?.[0]??q.goalX)-q.x,rz=(q.detour?.[1]??q.goalZ)-q.z
     const dist=hypot(rx,rz)||1e-6
     const maxV=alarm?(q.young?1.49:1.31):q.cruise
     const surge=1+.034*sin(q.strokes*tau*2)
     const speed=quiet?0:min(maxV,(q.detour?1.8:q.young?1.16:.75)*dist)
     let vx=rx*speed*surge/dist,vz=rz*speed*surge/dist
     for(const b of flock){
       if(q===b)continue
       const x=q.x-b.x,z=q.z-b.z
       const lim=gapFor(b,q)+(q.young?.23:.57)
       if(x*x+z*z>=lim*lim)continue
       const gap=max(.0001,hypot(x,z))
       const s=(lim-gap)/lim*(q.young?1.98:b.young?.29:1.82)
       vx+=s*(x-.32*z)/gap;vz+=s*(z+.32*x)/gap
     }
     // A soft stand-off keeps trajectories curved beside walls and hull.
     const margin=q.young?.25:.42
     const bx=q.x-clamp(q.x,37.44,42.22),bz=q.z-clamp(q.z,190.21,196.54)
     const berth=hypot(bx,bz)
     if(berth<margin&&berth>.001){
       const away=(1-berth/margin)*.741/berth
       vx+=bx*away;vz+=bz*away
     }
     if(q.x<30.76+margin)vx+=.724*(1-(q.x-30.76)/margin)
     if(q.x<33.62){
       vz+=.62*(max(0,1-(q.z-189.31)/margin)-max(0,1-(194.99-q.z)/margin))
     }else if(q.x>33.68&&q.x<33.68+margin&&(q.z<189.31||q.z>194.99)){
       vx+=.627*(1-(q.x-33.68)/margin)
     }
     const caution=3.12-.64*min(1,this.still/10)
     if(d<caution){
       const push=(caution-d)/max(.1,d)*.66
       vx+=(q.x-px)*push;vz+=(q.z-pz)*push
     }
     const heading=atan2(vz,vx)
     const wish=hypot(vx,vz)
     const maxTurn=dt*(q.young?3.48:alarm?2.6:1.67)
     const yaw=wish>.036?clamp(angle(q.a,heading),-maxTurn,maxTurn):0
     q.turn+=(yaw/maxTurn-q.turn)*(1-Math.exp(-dt*5))
     q.a=angle(0,q.a+yaw)
     const same=max(0,cos(q.a-heading))
     const v=min(maxV*(alarm?1.25:1.1),wish)*(.113+.887*same)
     const damp=1-Math.exp(-dt*(q.young?6.2:3.37))
     const dir=q.a+clamp(angle(q.a,heading),-.52,.52)*.43
     q.vx+=(v*cos(dir)-q.vx)*damp;q.vz+=(v*sin(dir)-q.vz)*damp
     confine(q,q.x+q.vx*dt,q.z+q.vz*dt)
     const glance=q.scan+.091*sin(t*.93+q.phase)+.102*sin(t*.526+q.i*3.4)
     const attention=smooth(clamp((5.8-d)*.523,0,1))
     const target=clamp(angle(q.a,atan2(pz-q.z,px-q.x)),-.737,.737)
     q.glance=approach(q.glance,glance+(target-glance)*attention,4.4)
     q.vigilance=approach(q.vigilance,alarm?1:attention*.43,alarm?6.28:2.6)
     const resting=quiet&&q.dipUntil===0
     q.settle=approach(q.settle,resting?q.lookSide:0,resting?2.2:4.9)
     const nibble=quiet&&q.dipUntil>t&&hypot(q.vx,q.vz)<.145&&forage(q,flock)
     q.mode=alarm?'avoid':nibble?'feed':quiet?'float':q.young?'follow':'swim'
     q.dip=clamp(q.dip+(nibble?1.59:-2.29)*dt,0,1)
   }
   // Position-based separation protects cygnets when an adult turns sharply.
   for(let k=0;k<18;k++){
     let adjusted=false
     for(let i=1;i<flock.length;i++)for(let j=0;j<i;j++){
       const a=flock[i],b=flock[j],d=gapFor(a,b)
       let dx=a.x-b.x,dz=a.z-b.z
       const sq=dx*dx+dz*dz
       if(sq>=d*d-.000001)continue
       adjusted=true
       if(sq<1e-10){dx=cos(a.a)*.00001;dz=sin(a.a)*.00001}
       const gap=max(.00001,Math.sqrt(sq))
       const shift=(d-gap)/gap
       const share=a.young===b.young?.5:a.young?.78:.22
       confine(a,a.x+dx*shift*share,a.z+dz*shift*share)
       confine(b,b.x-dx*shift*(1-share),b.z-dz*shift*(1-share))
     }
     if(!adjusted)break
   }
   for(const q of flock){
     const s=hypot(q.x-q.ox,q.z-q.oz)
     q.travel+=s
     q.effort=approach(q.effort,min(1,s/(dt*(q.young?.68:.75))),5.6)
     q.phase=(q.phase+dt*(q.young?2.71:1.84)+s*.42)%tau
     q.strokes=(q.strokes+s/(q.young?.436:.863)+dt*.167)%1
   }
 }
}
