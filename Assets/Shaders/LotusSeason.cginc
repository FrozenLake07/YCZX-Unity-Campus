#ifndef LM_LAKE_PLANT_SEASON
#define LM_LAKE_PLANT_SEASON
// Use the same explicit organ IDs for both lighting passes. No seasonal
// clipping across a triangle. The peduncle goes with its flower or seed head.
bool lmLotusVisible(float packed,float season) {
    if(season>2.5) return false;
    int id=(int)(packed*255.+.5);
    if((id>=16 && id<=23) || id==28 || id==29) return season>.5 && season<1.5;
    if(id==24 || id==35 || id==36) return season<1.5;
    if((id>=25 && id<=27) || id==34 || id==37) return season>.5;
    return true;
}
// Keep colour and depth passes in lock-step, including stems of seasonal flowers.
bool lmFloweringVisible(float packedAlpha, float season) {
    int tag=(int)(packedAlpha*255.+.5);
    // Both sides of each authored triangle have the same botanical ID.
    // Cull the winter blades in both vertex passes before they reach the rasterizer.
    if(tag==183 || tag==187)return season<=2.5;
    if(tag==188)return season<.5;
    if(tag==189)return season>1.5 && season<2.5;
    if(tag==200)return season>.5 && season<2.5;
    if(tag==34 || tag==195 || tag==197)return season<.5;
    if(tag==192 || tag==193 || tag==196 || tag==198)return season<2.5;
    return true;
}
#endif
