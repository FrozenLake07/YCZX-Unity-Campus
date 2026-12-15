#ifndef LUMING_CLOTH
#define LUMING_CLOTH
// Both colours and the pole sleeve use exactly the same deformation field.
// World space is required because spatial batches have no local flag pivot.
void cloth13(inout float4 vertex,half material){
  if(abs(material*255.-33.)>.45)return;
  float3 p=mul(unity_ObjectToWorld,vertex).xyz;
  float t=_Time.y;
  float3 offset=0.;
  if(p.x<15.){
     float u=saturate((p.x-.132)/3.422);
     float amp=.132+.055*sin(t*1.31)+.018*cos(t*2.17);
     float wave=sin(6.87*u-.95*p.y-3.18*t)+.33*sin(13.82*u+.57*p.y-5.24*t);
     offset.z=amp*u*wave;
     offset.y=.043*u*u*sin(6.89*u-2.52*t);
     offset.x=-.019*u*u*wave*wave;
  }else{
     float v=saturate((16.6168-p.y)/3.3513);
     offset.z=v*v*.012*sin(3.03*p.x+v*2.7-1.11*t);
  }
  vertex.xyz+=mul((float3x3)unity_WorldToObject,offset);
}
#endif
