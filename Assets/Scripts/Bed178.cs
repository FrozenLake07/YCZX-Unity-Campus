using System;
using UnityEngine;

// Exact season masks live on groups of connected plants. Tiny leaves that
// belong to a nearby bed never acquire their own short distance cut-off.
public sealed class Bed178 : MonoBehaviour {
    [Serializable]
    public sealed class Row {
        public Bounds original;
        public MeshRenderer[] draws;
        public int[] seasons;
        [NonSerialized] internal bool wide;
    }
    public Row[] rows;
    int last=-1;
    static readonly int Calendar=Shader.PropertyToID("_LMSeason");
    public void ForView(Camera eye,int tier){
        if(!isActiveAndEnabled||rows==null)return;
        int season=1<<Mathf.Clamp(Mathf.RoundToInt(Shader.GetGlobalFloat(Calendar)),0,3);
        Vector3 p=eye.transform.position;
        float range=tier==2?233f:tier==1?145f:82f;
        foreach(var row in rows){
            float sure=range-row.original.extents.magnitude-.75f;
            // Far from the camera use the exact pre-split bounds. In the near
            // field the farthest vertex is inside the original spherical range,
            // so the tighter cluster bounds can be culled losslessly.
            bool wide=sure<=0f||(p-row.original.center).sqrMagnitude>sure*sure;
            if(last==season&&row.wide==wide)continue;
            for(int j=0;j<row.draws.Length;j++){
                var r=row.draws[j];
                if(last!=season) r.forceRenderingOff=(row.seasons[j]&season)==0;
                if(wide!=row.wide){
                    if(wide)r.localBounds=row.original;
                    else r.ResetLocalBounds();
                }
            }
            row.wide=wide;
        }
        last=season;
    }
    void OnDisable(){
        last=-1;
        if(rows==null)return;
        foreach(var row in rows){
            foreach(var r in row.draws)if(r){r.ResetLocalBounds();r.forceRenderingOff=false;}
            row.wide=false;
        }
    }
}
