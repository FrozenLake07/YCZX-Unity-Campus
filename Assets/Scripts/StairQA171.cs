#if CAMPUS_QA
using System;
using UnityEngine;

// All route heights are foot elevations, in Unity metres. No live player movement.
public static class StairQA171
{
    const int Mesh=1<<15;
    const float OldX=127.71f, X=131.72f, Base=-.386f, Path=-.398f, Deck=4.176f;
    const QueryTriggerInteraction Ignore=QueryTriggerInteraction.Ignore;
    static readonly Vector3 Up=Vector3.up;
    static Vector3 At(float x,float z,float h=Base)=>new Vector3(x,h,z);
    static Vector3 Tread(int j,float dx=0)=>At(X+dx,-123.10f-(j+.5f)*.27f,Base+4.565f*(j+1)/28);

    sealed class Sample
    {
        public int count,fail;
        public string note="";
        public void Test(bool ok,Vector3 p,float actual,string item)
        {
            count++;
            if(!ok && ++fail<=3)note+=$" [{item} at {p:F3} value={actual:F4}]";
        }
        public void Level(Vector3 p,float tolerance=.038f,float start=1.85f)
        {
            bool hit=Physics.Raycast(p+Up*start,Vector3.down,out var h,start+.11f,Mesh,Ignore);
            Test(hit && h.normal.y>.96f && Mathf.Abs(h.point.y-p.y)<tolerance,p,hit?h.point.y:float.NaN,"floor");
        }
        public void Clear(Vector3 a,Vector3 b)
        {
            var d=b-a;
            for(int i=0;i<2;i++)
            {
                var p=i==0?a:b;
                var hits=Physics.CapsuleCastAll(p+Up*.305f,p+Up*1.545f,.236f,(i==0?d:-d).normalized,
                    d.magnitude,Physics.DefaultRaycastLayers,Ignore);
                bool blocked=false;
                foreach(var h in hits)
                {
                    if(h.collider is CharacterController)continue;
                    Test(false,h.point,h.distance,h.collider.name);
                    blocked=true;break;
                }
                if(!blocked)Test(true,p,d.magnitude,"clear");
            }
        }
        public void Aisle(params Vector3[] trail)
        {
            for(int i=1;i<trail.Length;i++)
            {
                var a=trail[i-1];var b=trail[i];
                int n=Mathf.CeilToInt(Vector3.Distance(a,b)/.12f);
                for(int j=0;j<=n;j++)Level(Vector3.Lerp(a,b,(float)j/n));
                Clear(a,b);
            }
        }
        public void Walk(Vector3[] trail,bool stairs)
        {
            var player=GameObject.Find("校园漫游");
            var model=player?player.GetComponent<CharacterController>():null;
            var go=new GameObject("StairQA171");
            try
            {
                go.hideFlags=HideFlags.HideAndDontSave;
                if(player)go.layer=player.layer;
                go.transform.position=trail[0]+Up*.10f;
                var cc=go.AddComponent<CharacterController>();
                cc.radius=model?model.radius:.236f;
                cc.height=model?model.height:1.765f;
                cc.center=model?model.center:Up*.891f;
                cc.slopeLimit=model?model.slopeLimit:51;
                cc.stepOffset=model?model.stepOffset:.315f;
                cc.skinWidth=model?model.skinWidth:.024f;
                cc.minMoveDistance=model?model.minMoveDistance:0;
                if(model && model.enabled)Physics.IgnoreCollision(cc,model,true);
                Physics.SyncTransforms();
                cc.Move(Vector3.down*.19f);
                float drift=0,dy=0;
                int ticks=0,grounded=0;
                for(int i=1;i<trail.Length;i++)
                {
                    var a=trail[i-1];var b=trail[i];
                    int n=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/.042f));
                    var delta=(b-a)/n;
                    // Match the QA player's automatic trails. Elevation is a check, never an input.
                    delta.y=-.063f;
                    for(int j=1;j<=n;j++)
                    {
                        var flags=cc.Move(delta);
                        ticks++;
                        if((flags&CollisionFlags.Below)!=0)grounded++;
                        var e=go.transform.position-Vector3.Lerp(a,b,(float)j/n);
                        dy=Mathf.Max(dy,Mathf.Abs(e.y));e.y=0;
                        drift=Mathf.Max(drift,e.magnitude);
                        if(drift>.35f || dy>.48f)break;
                    }
                    Test(drift<.15f && dy<(stairs ? .38f : .12f),go.transform.position,drift,"walk to "+b.ToString("F3"));
                    if(fail>0)break;
                }
                var end=go.transform.position;
                Test((end-trail[trail.Length-1]).magnitude<.12f,end,end.y,"endpoint");
                Test(cc.isGrounded && grounded>=ticks*(stairs ? .80f : .96f),end,grounded,"grounded");
                note+=$" ticks={ticks} grounded={grounded} drift={drift:F3} dy={dy:F3} end={end:F3}";
            }
            finally
            {
                go.SetActive(false);
                UnityEngine.Object.Destroy(go);
            }
        }
    }
    public static void Run()
    {
        int tests=0,failed=0;
        void Check(string label,Action<Sample> action)
        {
            var s=new Sample();
            tests++;
            try{action(s);}
            catch(Exception e){s.Test(false,Vector3.zero,0,e.ToString());}
            bool pass=s.count>0 && s.fail==0;
            if(!pass)failed++;
            Debug.Log($"STAIR171 {label} {(pass?"PASS":"FAIL")} {s.count-s.fail}/{s.count}{s.note}");
        }
        void Both(string forward,string back,Vector3[] route,bool stairs)
        {
            Check(forward,s=>s.Walk(route,stairs));
            Array.Reverse(route);
            Check(back,s=>s.Walk(route,stairs));
        }
        try
        {
            Physics.SyncTransforms();
            Check("old-site-at-grade",s=>{
                foreach(float x in new[]{126.60f,OldX,128.80f})
                {
                    // A long downward ray also detects any high treads left above the original paving.
                    for(int j=0;j<28;j++)s.Level(At(x,-110.297f-(j+.5f)*.303f),.036f,5.30f);
                    s.Aisle(At(x,-109.50f),At(x,-121.90f));
                }
            });
            Check("new-28-treads",s=>{
                for(int j=0;j<28;j++)
                foreach(float dx in new[]{-.56f,0,.56f})
                foreach(float dz in new[]{-.080f,0,.080f})s.Level(Tread(j,dx)+Vector3.forward*dz,.010f);
            });
            Check("north-path-and-landing",s=>{
                s.Aisle(At(OldX,-105),At(X,-113),At(X,-122.70f,Path));
                s.Level(At(X,-123.078f,Path));
                s.Aisle(At(X,-130.715f,Deck),At(X,-132.293f,Deck),At(OldX,-132.293f,Deck));
            });
            var g3=new[]{At(132.62f,-104.188f),At(134.10f,-120),At(134.10f,-135,Path),At(132.62f,-142,Path)};
            Check("g3-east-lane",s=>s.Aisle(g3));
            Both("g3-south","g3-north",g3,false);
            Both("old-south","old-north",new[]{At(OldX,-109.50f),At(OldX,-121.90f)},false);
            var g8=new Vector3[34];
            g8[0]=At(OldX,-105);g8[1]=At(X,-113);g8[2]=At(X,-123.078f,Path);
            for(int j=0;j<28;j++)g8[3+j]=Tread(j);
            g8[31]=At(X,-130.715f,Deck);g8[32]=At(X,-132.293f,Deck);g8[33]=At(OldX,-132.293f,Deck);
            Both("g8-up","g10-down",g8,true);
        }
        catch(Exception e){tests++;failed++;Debug.Log("STAIR171 setup FAIL "+e);}
        Debug.Log($"STAIR171 summary {(failed==0 && tests==10?"PASS":"FAIL")} {tests-failed}/{tests}");
    }
}
#endif
