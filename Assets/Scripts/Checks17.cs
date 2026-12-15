#if CAMPUS_QA
using System;
using UnityEngine;

// Invoke once from CampusQA.Start after the scene is ready. Coordinates in Unity metres.
public static class Checks17
{
    // CampusBuilder creates k=7 meshes on layer 15, SportsBoundary uses layer 0.
    const int Mesh = 1 << 15;
    const QueryTriggerInteraction Ignore = QueryTriggerInteraction.Ignore;
    const float Radius = .236f, Height = 1.765f;
    static readonly Vector3 Up = Vector3.up;

    sealed class Sample
    {
        public int count, failed;
        public string note = "";
        public void Test(bool ok, Vector3 at, float result, string what)
        {
            count++;
            if (ok) return;
            if (++failed <= 3) note += $" [{at:F3} {what} {result:F4}]";
        }
    }

    public static void Run()
    {
        int total = 0, failed = 0;
        void Check(string label, Action<Sample> action)
        {
            var s = new Sample();
            total++;
            try { action(s); }
            catch (Exception e) { s.failed++; s.count++; s.note += " exception=" + e; }
            if (s.failed > 0 || s.count == 0) failed++;
            Debug.Log($"CHECK17 {label} {(s.failed == 0 && s.count > 0 ? "PASS" : "FAIL")} {s.count - s.failed}/{s.count}{s.note}");
        }
        try
        {
            Physics.SyncTransforms();
            Check("west-road", Road);
            Check("south-west", s => Wall(s,new Vector3(140.014f,0,-263.306f),new Vector3(139,0,-288.980f)));
            Check("south-east", s => Wall(s,new Vector3(241.695f,0,-243.581f),new Vector3(241.695f,0,-288.932f)));
            Check("east-gates", Gates);
            Check("library-wall", s => Library(s,false));
            Check("library-glass-left", s => Library(s,true));
            Check("tunnel", Tunnel);
            Check("walk-track-to-path", s => WalkThrough(s,false));
            Check("walk-path-to-track", s => WalkThrough(s,true));
        }
        catch (Exception e) { total++; failed++; Debug.Log("CHECK17 error " + e); }
        Debug.Log($"CHECK17 summary {(failed == 0 ? "PASS" : "FAIL")} {total - failed}/{total}");
    }

    static void Ground(Sample s, float x, float z, float y, float tolerance)
    {
        var g = new Vector3(x,y,z);
        bool ok = Physics.Raycast(g+Up*.60f,Vector3.down,out var hit,.72f,Mesh,Ignore);
        s.Test(ok && Mathf.Abs(hit.point.y-y)<tolerance && hit.normal.y>.96f,g,ok ? hit.point.y : float.NaN,"floor");
    }

    // Sweep above the paving so a 5 cm kerb is tested separately by floor-height sampling.
    static void Clear(Sample s, Vector3 a, Vector3 b)
    {
        var d = b-a;
        var hits = Physics.CapsuleCastAll(a+Up*(Radius+.09f),a+Up*(Height-Radius),Radius,
                                          d.normalized,d.magnitude,Physics.DefaultRaycastLayers,Ignore);
        foreach (var h in hits)
        {
            if (h.collider is CharacterController) continue;
            s.Test(false,h.point,h.distance,"blocked " + h.collider.name);
            return;
        }
        s.Test(true,b,d.magnitude,"clear");
    }

    static void Road(Sample s)
    {
        const float x = -67.46f;
        for (int lane=-2;lane<=2;lane++)
        {
            float u=x+1.33f*lane;
            for (int j=0;j<236;j++)
            {
                float z=-33.685f-j*.5f;
                Ground(s,u,z,-.420f-.0175f*Mathf.Max(0,z+34.581f),.012f);
            }
            Clear(s,new Vector3(u,-.420f,-34),new Vector3(u,-.420f,-152));
        }
        for (int j=0;j<13;j++)
        {
            float z=-146.5f-j*.22f;
            float w=5.732f-Mathf.Sqrt(Mathf.Max(0,6.25f-(z+146.5f)*(z+146.5f)))-.12f;
            for (int i=-12;i<=12;i++) Ground(s,x+w*i/12,z,-.420f,.012f);
        }
        Clear(s,new Vector3(-76,-.42f,-152),new Vector3(-62,-.42f,-152));
        s.note+=" x=-67.46 north=-33.685 junction=-149 lanes=5";
    }

    static void Wall(Sample s, Vector3 a, Vector3 b)
    {
        var n=Vector3.Cross(b-a,Up).normalized;
        int intervals=Mathf.CeilToInt(Vector3.Distance(a,b)/.15f);
        var levels=new[]{-.16f,.73f,1.58f};
        for (int i=0;i<intervals;i++)
        {
            var p=Vector3.Lerp(a,b,(i+.5f)/intervals);
            foreach (float y in levels)
            for (int sign=-1;sign<=1;sign+=2)
            {
                var q=p+Up*y;
                var d=sign*n;
                bool hit=Physics.Raycast(q+d*.46f,-d,out var h,.425f,Mesh,Ignore);
                float offset=hit ? .46f-h.distance : float.NaN;
                // The end post and the existing boundary can both cover the last 31 cm.
                s.Test(hit && offset>=.126f && offset<=(i==0 || i>=intervals-2 ? .33f : .24f),q,offset,"face");
            }
        }
        s.note+=$" length={Vector3.Distance(a,b):F3}m stations={intervals} levels=3 sides=2";
    }

    static void Gates(Sample s)
    {
        foreach (var z in new[]{-104.176f,-187.8195f})
        for (int side=-1;side<=1;side++)
        {
            // The eastern hard court rises 127 mm from the track. Sweep from the upper grade.
            float t=z+.6f*side;
            Ground(s,241.1f,t,-.407f,.018f);
            Ground(s,242.3f,t,-.28f,.018f);
            Clear(s,new Vector3(240.93f,-.28f,t),new Vector3(242.46f,-.28f,t));
        }
        s.note+=" east x=241.695 z=-104.176,-187.820";
    }

    static void Library(Sample s,bool glass)
    {
        var n=new Vector3(1,0,1).normalized;
        var tangent=new Vector3(-n.x,0,n.z);
        var origin=new Vector3(61,-.404f,-77)+n*15.07083f;
        float half=glass ? .0134f : .192444f;
        var centers=glass ? new[]{26.06975f} : new[]{28.74297f,31.41618f,34.08939f,36.76260f};
        foreach(float v in centers)
        foreach(float lateral in new[]{-.85f,-.38f,.38f,.85f})
        foreach(float height in new[]{1.00f,1.64f,2.12f,2.91f,3.07f})
        for (int sign=-1;sign<=1;sign+=2)
        {
            Vector3 p=origin+tangent*(v+lateral)+Up*height;
            Vector3 d=n*sign;
            bool hit=Physics.Raycast(p+d*.32f,-d,out var h,.36f,Mesh,Ignore);
            float offset=hit ? .32f-h.distance : float.NaN;
            s.Test(hit && Mathf.Abs(offset-half)<.012f,p,offset,"face");
        }
        s.note+=$" bays={centers.Length} thickness={half*2:F4}m transom=yes";
    }

    static void Tunnel(Sample s)
    {
        for (int lane=-5;lane<=5;lane++)
        {
            float z=-192+lane*.418f;
            for (int i=0;i<=70;i++) Ground(s,136.6f+.2f*i,z,-.39f,.04f);
            Clear(s,new Vector3(136.6f,-.39f,z),new Vector3(150.6f,-.39f,z));
            Clear(s,new Vector3(150.6f,-.39f,z),new Vector3(136.6f,-.39f,z));
        }
        Clear(s,new Vector3(136.6f,-.39f,-197),new Vector3(136.6f,-.39f,-187));
        s.note+=" x=136.6..150.6 lanes=11 side-path=10m";
    }

    static void WalkThrough(Sample s,bool reverse)
    {
        var route=new[]{new Vector3(150.6f,-.39f,-192),new Vector3(136.6f,-.39f,-192),new Vector3(136.6f,-.39f,-187)};
        if(reverse) Array.Reverse(route);
        var player=GameObject.Find("校园漫游");
        var model=player ? player.GetComponent<CharacterController>() : null;
        var probe=new GameObject("CHECK17");
        try
        {
            probe.hideFlags=HideFlags.HideAndDontSave;
            if(player) probe.layer=player.layer;
            probe.transform.position=route[0]+Up*.10f;
            var cc=probe.AddComponent<CharacterController>();
            cc.radius=model ? model.radius : Radius;
            cc.height=model ? model.height : Height;
            cc.center=model ? model.center : Up*.891f;
            cc.slopeLimit=model ? model.slopeLimit : 51;
            cc.stepOffset=model ? model.stepOffset : .315f;
            cc.skinWidth=model ? model.skinWidth : .024f;
            cc.minMoveDistance=model ? model.minMoveDistance : 0;
            if(model && model.enabled) Physics.IgnoreCollision(cc,model,true);
            Physics.SyncTransforms();
            cc.Move(Vector3.down*.16f);
            int steps=0,grounded=0;
            float drift=0,dy=0;
            for(int i=1;i<route.Length;i++)
            {
                var a=route[i-1];var b=route[i];
                int ticks=Mathf.CeilToInt((b-a).magnitude/.042f);
                var step=(b-a)/ticks-Up*.063f;
                for(int j=1;j<=ticks;j++)
                {
                    var flags=cc.Move(step);
                    steps++;
                    if ((flags & CollisionFlags.Below)!=0) grounded++;
                    var expected=Vector3.Lerp(a,b,(float)j/ticks);
                    var delta=probe.transform.position-expected;
                    dy=Mathf.Max(dy,Mathf.Abs(delta.y));delta.y=0;
                    drift=Mathf.Max(drift,delta.magnitude);
                    if(drift>.35f || dy>.35f) break;
                }
                s.Test(drift<.10f && dy<.12f && cc.isGrounded,probe.transform.position,drift,"walk-drift");
                if(s.failed>0)break;
            }
            s.Test(grounded>=steps*.97f,probe.transform.position,grounded,"grounded");
            s.note+=$" steps={steps} grounded={grounded} drift={drift:F3} dy={dy:F3} end={probe.transform.position:F3}";
        }
        finally
        {
            probe.SetActive(false);
            UnityEngine.Object.Destroy(probe);
        }
    }
}
#endif

