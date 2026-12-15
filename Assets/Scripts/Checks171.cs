#if CAMPUS_QA
using System;
using UnityEngine;

// Run after the campus mesh colliders and player have been created.
// Unity X points towards the track. d is the unsigned distance north/south of Z=-192.
public static class Checks171
{
    const int Mesh=1<<15, Count=23;
    const float Center=-192, Foot=-.407f, Deck=3.867f;
    const float Nosing=148.6075f, Apron=143.077f, Front=148.7215f;
    const float Tread=(Nosing-Apron)/Count, Rise=(Deck-Foot)/Count;
    const float Inside=9.239f, OldEdge=10.4675f, NewEdge=11.755f;
    const QueryTriggerInteraction Ignore=QueryTriggerInteraction.Ignore;
    static readonly Vector3 Up=Vector3.up;

    sealed class Sample
    {
        public int tests,failed;
        public string note="";
        public void Test(bool ok,Vector3 at,float value,string label)
        {
            tests++;
            if(!ok && ++failed<=3) note+=$" [{label} at {at:F4} got={value:F4}]";
        }
        // Short rays start under any handrails. The old track under the gap must never count as a tread.
        public void Ground(float x,float y,float z,float tolerance=.026f)
        {
            Vector3 p=new Vector3(x,y,z);
            bool hit=Physics.Raycast(p+Up*.132f,Vector3.down,out var h,.225f,Mesh,Ignore);
            Test(hit && h.normal.y>.96f && Mathf.Abs(h.point.y-y)<tolerance,p,hit?h.point.y:float.NaN,"floor");
        }
    }

    static void Seam(Sample s,int side)
    {
        void Strip(float x,float y)
        {
            s.Ground(x,y,Center+side*Inside);
            s.Ground(x,y,Center+side*(OldEdge-.003f));
            // Probe both edges to within 3 mm and sample the entire former 1.2875 m gap.
            for(int j=0;j<=22;j++)
                s.Ground(x,y,Center+side*Mathf.Lerp(OldEdge+.003f,NewEdge-.003f,j/22f));
            if(x>=141f)
            {
                // On the red side, sample the exposed concrete before the first coloured seat.
                int row=Mathf.Clamp(Mathf.FloorToInt((Front-x)/.892f),0,9);
                float red=-.060f+row*.378f;
                foreach(float offset in new[]{.003f,.080f,.393f})
                    s.Ground(x,red,Center+side*(NewEdge+offset));
            }
        }
        for(int i=0;i<Count;i++)
        {
            float y=Foot+Rise*(i+1);
            foreach(float a in new[]{.07f,.50f,.93f})Strip(Nosing-(i+a)*Tread,y);
        }
        // The first tread now reaches the eastern face of the red stand.
        Strip(Nosing+.006f,Foot+Rise);
        Strip(Front-.004f,Foot+Rise);
        for(int j=0;j<=48;j++)
        {
            float x=Mathf.Lerp(138.733f,Apron-.004f,j/48f);
            Strip(x,Deck);
            // The former rear slab ended 234 mm before the original stair edge.
            if(x<141.9445f)
                for(int k=0;k<=5;k++)s.Ground(x,Deck,Center+side*(10.2235f+.046f*k));
        }
        s.note+=$" side={side} treads={Count} oldEdge={Center+side*OldEdge:F4} newEdge={Center+side*NewEdge:F4}";
    }

    static void ReturnSteps(Sample s,int side)
    {
        // Two short steps between the platform and the highest row, outside the long flight.
        foreach(float x in new[]{139.95f,140.27f,140.48f})
        {
            s.Ground(x,Deck,Center+side*11.748f);
            for(int i=0;i<=12;i++)
            {
                s.Ground(x,3.692f,Center+side*Mathf.Lerp(11.783f,12.047f,i/12f));
                s.Ground(x,3.517f,Center+side*Mathf.Lerp(12.053f,12.317f,i/12f));
            }
            s.Ground(x,3.342f,Center+side*12.36f);
        }
    }

    static void Tunnel(Sample s)
    {
        for(int lane=-5;lane<=5;lane++)
        {
            float z=Center+.418f*lane;
            for(int j=0;j<=70;j++)s.Ground(136.6f+.20f*j,-.39f,z,.04f);
            foreach(int sign in new[]{-1,1})
            {
                var p=new Vector3(sign>0?136.6f:150.6f,-.39f,z);
                var hits=Physics.CapsuleCastAll(p+Up*.326f,p+Up*1.529f,.236f,
                          sign*Vector3.right,14f,Physics.DefaultRaycastLayers,Ignore);
                bool clear=true;
                foreach(var h in hits)
                {
                    if(h.collider is CharacterController)continue;
                    s.Test(false,h.point,h.distance,"blocked by "+h.collider.name);
                    clear=false;break;
                }
                if(clear)s.Test(true,p,14,"clear");
            }
        }
        s.note+=" lanes=11 sweeps=22";
    }

    static void Walk(Sample s,float z,bool reverse,bool stairs)
    {
        Vector3 start=stairs?new Vector3(149.75f,Foot,z):new Vector3(150.6f,-.39f,z);
        Vector3 end=stairs?new Vector3(142.50f,Deck,z):new Vector3(136.6f,-.39f,z);
        if(reverse){var p=start;start=end;end=p;}
        var player=GameObject.Find("校园漫游");
        var model=player?player.GetComponent<CharacterController>():null;
        var go=new GameObject("CHECK171");
        try
        {
            go.hideFlags=HideFlags.HideAndDontSave;
            if(player)go.layer=player.layer;
            go.transform.position=start+Up*.10f;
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
            int ticks=Mathf.CeilToInt(Mathf.Abs(end.x-start.x)/.042f);
            int grounded=0,done=0;
            float drift=0,dy=0;
            var motion=new Vector3((end.x-start.x)/ticks,-.063f,0);
            // Only horizontal movement and gravity. Never place the probe on the next tread.
            for(int i=1;i<=ticks;i++)
            {
                var flags=cc.Move(motion);
                if((flags&CollisionFlags.Below)!=0)grounded++;
                done=i;
                var p=go.transform.position;
                float x=Mathf.Lerp(start.x,end.x,(float)i/ticks);
                float y=stairs?Mathf.Lerp(Foot,Deck,(Nosing-x)/(Nosing-Apron)):-.39f;
                drift=Mathf.Max(drift,new Vector2(p.x-x,p.z-z).magnitude);
                dy=Mathf.Max(dy,Mathf.Abs(p.y-y));
                if(drift>.30f || dy>.58f)break;
            }
            var at=go.transform.position;
            s.Test(done==ticks && drift<.12f,at,drift,"horizontal drift");
            s.Test(dy<(stairs ? .44f : .10f),at,dy,"path height error");
            s.Test(cc.isGrounded && grounded>=ticks*(stairs ? .76f : .97f),at,grounded,"grounded ticks");
            s.Test((at-end).magnitude<.10f,at,(at-end).magnitude,"endpoint error");
            s.note+=$" ticks={done}/{ticks} grounded={grounded} drift={drift:F3} dy={dy:F3} end={at:F3}";
        }
        finally
        {
            go.SetActive(false);
            UnityEngine.Object.Destroy(go);
        }
    }

    public static void Run()
    {
        int cases=0,failed=0;
        void Check(string label,Action<Sample> action)
        {
            var s=new Sample();
            cases++;
            try { action(s); }
            catch(Exception e){s.Test(false,Vector3.zero,0,e.ToString());}
            bool pass=s.tests>0 && s.failed==0;
            if(!pass)failed++;
            Debug.Log($"CHECK171 {label} {(pass?"PASS":"FAIL")} {s.tests-s.failed}/{s.tests}{s.note}");
        }
        try
        {
            Physics.SyncTransforms();
            foreach(int side in new[]{-1,1})
            {
                string label=side<0?"south":"north";
                Check(label+"-seam",s=>Seam(s,side));
                Check(label+"-return",s=>ReturnSteps(s,side));
                foreach(float d in new[]{Inside,11.10f})
                {
                    string lane=label+(d==Inside?"-original":"-extension");
                    Check(lane+"-up",s=>Walk(s,Center+side*d,false,true));
                    Check(lane+"-down",s=>Walk(s,Center+side*d,true,true));
                }
            }
            Check("underpass",Tunnel);
            Check("underpass-west",s=>Walk(s,Center,false,false));
            Check("underpass-east",s=>Walk(s,Center,true,false));
        }
        catch(Exception e){cases++;failed++;Debug.Log("CHECK171 setup FAIL "+e);}
        Debug.Log($"CHECK171 summary {(failed==0 && cases==15?"PASS":"FAIL")} {cases-failed}/{cases}");
    }
}
#endif
