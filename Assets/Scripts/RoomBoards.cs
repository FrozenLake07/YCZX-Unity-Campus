using System;
using UnityEngine;

// Each pair is ordered by the source room id. The two panels meet over the display.
// No change to the board at the next door or on the floor above.
public sealed class RoomBoards : MonoBehaviour
{
    const float Travel = 1.052f;
    const float Duration = .76f;
    [SerializeField] Transform[] panels;
    Vector3[] start,midpoint,slide,normal;
    float[] amount;
    bool[] close;
    int active;
    public int Count => panels==null?0:panels.Length/2;
    public int LastRoom { get; private set; }=-1;
    public void SetPairs(Transform[] source){panels=source;}
    public float ClosedFraction(int index){return amount[index];}
    void Awake()
    {
        if(panels==null||panels.Length==0)return;
        int n=Count;
        start=new Vector3[panels.Length];midpoint=new Vector3[n];slide=new Vector3[n];normal=new Vector3[n];
        amount=new float[n];close=new bool[n];
        for(int j=0;j<n;++j)
        {
            var t=panels[j*2];var a=start[j*2]=t.position;var b=start[j*2+1]=panels[j*2+1].position;
            float w=(b-a).magnitude;
            if(Mathf.Abs(w-3.148f)>.018f)throw new InvalidOperationException("Bad board layout "+j);
            slide[j]=(b-a)*(Travel/w);midpoint[j]=(a+b)*.5f;normal[j]=-t.right;
        }
    }
    public bool TrySlide(Camera viewer)
    {
        if(midpoint==null||!viewer)return false;
        int nearest=-1;float best=float.PositiveInfinity;
        var eye=viewer.transform.position;var look=viewer.transform.forward;
        for(int j=0;j<midpoint.Length;++j){
            Vector3 delta=eye-midpoint[j];
            if(Mathf.Abs(delta.y)>1.9f||Mathf.Abs(delta.z)>4.03f)continue;
            float inward=Vector3.Dot(normal[j],delta);
            if(inward<.12f||inward>9.47f)continue;
            float cost=delta.sqrMagnitude+Mathf.Max(0,Vector3.Dot(look,delta))*3;
            if(cost<best){nearest=j;best=cost;}
        }
        if(nearest<0)return false;
        LastRoom=nearest;
        close[nearest]=!close[nearest];
        active=1;
        return true;
    }
    void Update()
    {
        if(active==0)return;
        float increment=Time.deltaTime/Duration;
        active=0;
        for(int j=0;j<amount.Length;++j){
            float target=close[j]?1f:0f;
            if(amount[j]==target)continue;
            float t=amount[j]=Mathf.MoveTowards(amount[j],target,increment);
            var delta=slide[j]*(t*t*(3-2*t));
            panels[2*j].position=start[2*j]+delta;
            panels[2*j+1].position=start[2*j+1]-delta;
            if(t!=target)active=1;
        }
    }
}
