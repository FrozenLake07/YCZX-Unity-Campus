#if CAMPUS_QA
using System;
using UnityEngine;

// Metres in the campus world frame. Called once in the dedicated QA player.
public static class ChecksArena17
{
    const int Mesh = 1<<15; // CampusBuilder k=7
    const QueryTriggerInteraction Ignore = QueryTriggerInteraction.Ignore;
    const float Lower=.15f, Upper=4.174f;
    const float West=85.62f, East=124.38f, North=-171.71f, South=-207.36f;
    const float WestLane=84.85f, EastLane=125.15f, NorthLane=-170.42f, SouthLane=-210.40f;
    const float OldDoor=111.265f, NewDoor=115.593f, Facade=-163.898f;
    static Vector3 Floor(float x,float z,float h=Lower) => new Vector3(x,h,z);
    static Vector3 Hall(float x,float z) => Floor(x,z,Upper);
    static readonly Vector3 Up=Vector3.up;

    sealed class Batch
    {
        int cases, fail;
        public void Check(string label, Action<Probe> test)
        {
            var p = new Probe();
            cases++;
            try { test(p); }
            catch(Exception e) { p.Record(false,Vector3.zero,0,e.ToString()); }
            bool pass=p.total>0 && p.bad==0;
            if(!pass)fail++;
            Debug.Log($"CHECK17 ARENA17 {label} {(pass?"PASS":"FAIL")} {p.total-p.bad}/{p.total}{p.info}");
        }
        public void Summary()
        {
            Debug.Log($"CHECK17 ARENA17 summary {(fail==0 && cases>0?"PASS":"FAIL")} {cases-fail}/{cases}");
        }
    }
    sealed class Probe
    {
        public int total,bad;
        public string info="";
        public void Record(bool ok,Vector3 p,float observed,string item)
        {
            total++;
            if(!ok && ++bad<=3)info+=$" [{item} at {p:F3} value={observed:F4}]";
        }
        public void Level(Vector3 p,float tolerance=.045f)
        {
            bool hit=Physics.Raycast(p+Up*.42f,Vector3.down,out var q,.63f,Mesh,Ignore);
            Record(hit && Mathf.Abs(q.point.y-p.y)<tolerance && q.normal.y>.94f,p,hit?q.point.y:float.NaN,"floor");
        }
        public void Clear(Vector3 a,Vector3 b)
        {
            Vector3 d=b-a;
            // Sweep both directions for one-sided surfaces. Exclude the player capsule.
            for(int i=0;i<2;i++)
            {
                var start=i==0?a:b;
                var hits=Physics.CapsuleCastAll(start+Up*.304f,start+Up*1.545f,.236f,
                    (i==0?d:-d).normalized,d.magnitude,Physics.DefaultRaycastLayers,Ignore);
                bool blocked=false;
                foreach(var h in hits)
                {
                    if(h.collider is CharacterController)continue;
                    Record(false,h.point,h.distance,"blocked by "+h.collider.name);
                    blocked=true;break;
                }
                if(!blocked)Record(true,start,0,"clear");
            }
        }
        public void Corridor(Vector3 a,Vector3 b,float tolerance=.045f)
        {
            int steps=Mathf.CeilToInt(Vector3.Distance(a,b)/.22f);
            for(int i=0;i<=steps;i++)Level(Vector3.Lerp(a,b,(float)i/steps),tolerance);
            Clear(a,b);
        }
        public void Path(Vector3[] route)
        {
            for(int i=1;i<route.Length;i++)Corridor(route[i-1],route[i]);
        }
        public void Partition(Vector3 center,Vector3 normal,float span,float halfWidth,float doorA,float doorB)
        {
            // Locate both faces of the 200 mm wall. Short rays start inside the clear aisles.
            Vector3 along=normal==Vector3.right?Vector3.forward:Vector3.right;
            int n=Mathf.CeilToInt((span-1f)/.45f);
            for(int i=0;i<=n;i++)
            {
                var p=center+along*((span-1f)*((float)i/n-.5f));
                float u=along==Vector3.forward?p.z:p.x;
                if(Mathf.Min(Mathf.Abs(u-doorA),Mathf.Abs(u-doorB))<halfWidth+.14f)continue;
                foreach(float y in new[]{.53f,1.44f,2.17f})
                foreach(float side in new[]{-1f,1f})
                {
                    var d=normal*side;
                    var station=p+Up*y;
                    // Probe the wall skin within the column projection. A farther ray
                    // hits the convex column first when both share one MeshCollider.
                    bool face=Physics.Raycast(station+d*.135f,-d,out var skin,.115f,Mesh,Ignore);
                    float error=face?Mathf.Abs(skin.distance-.035f):float.PositiveInfinity;
                    Record(error<.025f,station,error,"wall face error");
                    if(center.z==South && side>0){
                        float dx=Mathf.Abs(Mathf.Abs(station.x-105f)-15.55f);
                        if(dx<.238f){
                            bool visible=Physics.Raycast(station+d*.47f,-d,out var column,.47f,Mesh,Ignore);
                            float expected=.123f+Mathf.Sqrt(.238f*.238f-dx*dx);
                            float radiusError=visible?Mathf.Abs(.47f-column.distance-expected):float.PositiveInfinity;
                            Record(radiusError<.01f,station,radiusError,"south pier profile");
                        }
                    }
                }
            }
        }
        public void Portal(Vector3 center,Vector3 normal,float halfWidth)
        {
            Vector3 tangent=Vector3.Cross(Up,normal);
            // Locate both jambs from within the opening, then move the capsule across it.
            foreach(float y in new[]{.52f,1.32f,2.01f})
            foreach(float side in new[]{-1f,1f})
            {
                var station=center+Up*y;
                bool hit=Physics.Raycast(station,tangent*side,out var q,halfWidth+.10f,Mesh,Ignore);
                Record(hit && Mathf.Abs(q.distance-halfWidth)<.06f,station,hit?q.distance:float.NaN,"jamb");
            }
            foreach(float lateral in new[]{-.78f,0,.78f})
            {
                var p=center+tangent*lateral;
                Corridor(p-normal*.77f,p+normal*.77f);
            }
        }
        public void Door(Vector3 center,Vector3 normal,bool open)
        {
            Vector3 along=Vector3.Cross(normal,Up);
            if(open)
            {
                foreach(float offset in new[]{-.38f,0,.38f})
                {
                    var p=center+along*offset;
                    Corridor(p-normal*.85f,p+normal*.85f);
                }
                return;
            }
            // Probe both panels well away from the centre seam, handles and jambs.
            foreach(float lateral in new[]{-.38f,.38f})
            foreach(float y in new[]{.39f,1.05f,1.89f})
            foreach(float side in new[]{-1f,1f})
            {
                var p=center+along*lateral+Up*y;
                var d=side*normal;
                bool hit=Physics.Raycast(p+d*.65f,-d,out var q,.83f,Mesh,Ignore);
                Record(hit && Mathf.Abs(q.distance-.65f)<.16f,p,hit?q.distance:float.NaN,"closed leaf");
            }
        }

        // Reuse the real controller dimensions only. No player movement, camera or input changes.
        public void Walk(bool steps,params Vector3[] route)
        {
            var player=GameObject.Find("校园漫游");
            var model=player ? player.GetComponent<CharacterController>() : null;
            var go=new GameObject("Arena17 QA");
            try
            {
                go.hideFlags=HideFlags.HideAndDontSave;
                if(player)go.layer=player.layer;
                go.transform.position=route[0]+Up*.10f;
                var cc=go.AddComponent<CharacterController>();
                cc.radius=model ? model.radius : .236f;
                cc.height=model ? model.height : 1.765f;
                cc.center=model ? model.center : Up*.891f;
                cc.slopeLimit=model ? model.slopeLimit : 51;
                cc.stepOffset=model ? model.stepOffset : .315f;
                cc.skinWidth=model ? model.skinWidth : .024f;
                cc.minMoveDistance=model ? model.minMoveDistance : 0;
                if(model && model.enabled)Physics.IgnoreCollision(cc,model,true);
                Physics.SyncTransforms();
                cc.Move(Vector3.down*.20f);
                int n=0,onFloor=0;
                float drift=0,vertical=0;
                for(int i=1;i<route.Length;i++)
                {
                    var a=route[i-1];var b=route[i];
                    var flat=Vector3.ProjectOnPlane(b-a,Up);
                    int ticks=Mathf.Max(1,Mathf.CeilToInt(flat.magnitude/.042f));
                    Vector3 delta=flat/ticks-Up*.063f;
                    for(int j=1;j<=ticks;j++)
                    {
                        var flags=cc.Move(delta);
                        n++;
                        if((flags&CollisionFlags.Below)!=0)onFloor++;
                        var e=go.transform.position-Vector3.Lerp(a,b,(float)j/ticks);
                        vertical=Mathf.Max(vertical,Mathf.Abs(e.y));e.y=0;
                        drift=Mathf.Max(drift,e.magnitude);
                        if(drift>.40f || vertical>.64f)break;
                    }
                    var pos=go.transform.position;
                    // At a stair edge the capsule may already be riding the next tread.
                    float tolerance = steps && i+1<route.Length ? .43f : .13f;
                    Record(drift<.16f && vertical<(steps ? .48f : .15f) && Mathf.Abs(pos.y-b.y)<tolerance,pos,drift,"walk to "+b.ToString("F3"));
                    if(bad>0)break;
                }
                Record(onFloor>=n*(steps ? .55f : .96f) && cc.isGrounded,go.transform.position,onFloor,"grounded ticks");
                info+=$" ticks={n} grounded={onFloor} drift={drift:F3} dy={vertical:F3} end={go.transform.position:F3}";
            }
            finally
            {
                go.SetActive(false);
                UnityEngine.Object.Destroy(go);
            }
        }
    }

    static void First(Batch b)
    {
        b.Check("first-corridors",p=>{
            foreach(float z in new[]{-170.975f,-209.35f})
                p.Corridor(Floor(79.8f,z),Floor(130.2f,z));
            p.Corridor(Floor(109.185f,-170.975f),Floor(109.185f,-209.35f));
        });
        b.Check("first-walk",p=>p.Walk(false,Floor(81,-170.975f),Floor(109.185f,-170.975f),
            Floor(109.185f,-209.35f),Floor(129,-209.35f)));
        foreach(float z in new[]{-174.76f,-189.74f,-193.76f,-205.55f})
        {
            b.Check($"west-open-{z}",p=>p.Door(Floor(105.76f,z),Vector3.right,true));
            bool open=z>-191.68f;
            b.Check($"east-{(open?"open":"closed")}-{z}",p=>p.Door(Floor(112.61f,z),Vector3.right,open));
        }
        b.Check("north-closed",p=>{
            foreach(float x in new[]{102.71f,114.96f})p.Door(Floor(x,-169.19f),Vector3.forward,false);
        });
        foreach(float x in new[]{86.70f,123.30f})
        {
            b.Check($"washroom-{x}",p=>p.Door(Floor(x,-211.06f),Vector3.forward,true));
            b.Check($"walk-washroom-{x}",p=>p.Walk(false,Floor(x,-209.35f),Floor(x,-212.65f)));
        }
        b.Check("walk-training-west",p=>p.Walk(false,Floor(109.185f,-174.76f),Floor(104.55f,-174.76f)));
        b.Check("walk-training-east",p=>p.Walk(false,Floor(109.185f,-189.74f),Floor(113.82f,-189.74f)));
        b.Check("walk-training-south",p=>p.Walk(false,Floor(109.185f,-193.76f),Floor(104.55f,-193.76f)));
    }

    static void Second(Batch b)
    {
        b.Check("court-floor",p=>{
            for(int j=0;j<=82;j++)
            for(int i=0;i<=48;i++)
                p.Level(Floor(97.80f+.30f*i,-200.95f+.30f*j,Upper),.042f);
            p.info+=" x=97.80..112.20 z=-200.95..-176.35";
        });
        foreach(float z in new[]{-184.10f,-195.90f})
        {
            b.Check($"stand-aisle-{z}",p=>{
                for(int i=-1;i<=1;i++)p.Corridor(Hall(WestLane,z+.70f*i),Hall(EastLane,z+.70f*i));
            });
            b.Check($"walk-aisle-{z}",p=>p.Walk(false,Hall(WestLane,z),Hall(EastLane,z)));
        }
        b.Check("south-under",p=>{
            for(int i=-1;i<=1;i++)p.Corridor(Floor(88.5f,-210.40f+i,Upper),Floor(121.5f,-210.40f+i,Upper));
            for(int i=0;i<40;i++)
            {
                var ground=Floor(90.375f+i*.75f,-210.4f,Upper);
                bool hit=Physics.Raycast(ground+Up*1.92f,Up,out var top,2.15f,Mesh,Ignore);
                float clearance=hit?top.point.y-Upper:float.NaN;
                p.Record(hit && clearance>3.13f && clearance<3.90f,ground,clearance,"balcony soffit");
            }
        });
        b.Check("walk-south-under",p=>p.Walk(false,Floor(88.50f,-210.4f,Upper),Floor(121.50f,-210.4f,Upper)));
        foreach(float x in new[]{98.46f,111.54f})
            b.Check($"walk-south-to-court-{x}",p=>p.Walk(false,Floor(x,-213.85f,Upper),Floor(x,-202f,Upper)));
        foreach(float x in new[]{95.68f,114.32f})
            b.Check($"court-long-{x}",p=>{
                float door=x<105?98.46f:111.54f;
                var route=new[]{Hall(door,NorthLane),Hall(door,-173.20f),Hall(x,-173.20f),
                    Hall(x,-206.28f),Hall(door,-206.28f),Hall(door,SouthLane)};
                p.Path(route);
                p.Walk(false,route);
            });
        b.Check("walk-west-stand",p=>p.Walk(true,Floor(94.8f,-182.105f,Upper),Floor(94.22f,-182.105f,Upper),Floor(86.40f,-182.105f,6.734f)));
        b.Check("walk-east-stand",p=>p.Walk(true,Floor(115.2f,-182.105f,Upper),Floor(115.78f,-182.105f,Upper),Floor(123.60f,-182.105f,6.734f)));
    }
    static void Access(Batch b)
    {
        foreach(float z in new[]{-170.975f,-209.35f})
        {
            b.Check($"side-doors-{z}",p=>{
                foreach(float u in new[]{z-.40f,z,z+.40f})
                {
                    p.Corridor(Floor(78.55f,u),Floor(80.50f,u));
                    p.Corridor(Floor(129.50f,u),Floor(131.72f,u));
                }
                for(int i=0;i<3;i++)
                {
                    p.Level(Floor(77.361f+(i+.5f)*.288f,z,.701f-(i+1)*.551f/4));
                    p.Level(Floor(132.18f+(i+.5f)*.324f,z,.15f-(i+1)*.581f/4));
                }
            });
            foreach(int side in new[]{-1,1})
            {
                var path=side<0 ? new[]{Floor(76.89f,z,.701f),Floor(77.361f,z,.701f),Floor(78.225f,z),Floor(81,z)}
                    : new[]{Floor(133.64f,z,-.431f),Floor(133.152f,z,-.431f),Floor(132.18f,z),Floor(129,z)};
                var label=(side<0?"west":"east")+"-"+z;
                b.Check("enter-"+label,p=>p.Walk(true,path));
                Array.Reverse(path);
                b.Check("exit-"+label,p=>p.Walk(true,path));
            }
        }
        foreach(bool east in new[]{false,true})
        {
            float x=east?122.88f:87.12f, u=east?120.34f:89.66f;
            string label=east?"east":"west";
            b.Check("stairs-"+label,p=>{
                for(int i=0;i<10;i++)
                {
                    float dy=(i+.5f)*.246f, rise=(i+1)*(4.17f-.15f)/22;
                    p.Level(Floor(x,-168.915f+dy,.15f+rise));
                    p.Level(Floor(u,-166.455f-dy,2.16f+rise));
                }
                p.Corridor(Floor(x,-165.77f,2.16f),Floor(u,-165.77f,2.16f));
                p.Clear(Floor(x,-170.65f),Floor(x,-169.28f));
                p.Clear(Floor(u,-170.65f,Upper),Floor(u,-169.28f,Upper));
            });
            var path=new[]{Floor(x,-170.65f),Floor(x,-168.915f),Floor(x,-166.455f,2.16f),
                Floor(x,-165.77f,2.16f),Floor(u,-165.77f,2.16f),Floor(u,-166.455f,2.16f),
                Floor(u,-168.915f,4.17f),Floor(u,-170.65f,Upper)};
            b.Check("ascend-"+label,p=>p.Walk(true,path));
            Array.Reverse(path);
            b.Check("descend-"+label,p=>p.Walk(true,path));
        }
    }

    static void Concourse(Batch b)
    {
        // A single controller runs all four legs and returns to its starting corner.
        var ring=new[]{Hall(WestLane,NorthLane),Hall(EastLane,NorthLane),Hall(EastLane,SouthLane),
            Hall(WestLane,SouthLane),Hall(WestLane,NorthLane)};
        b.Check("ring-floor-and-headroom",p=>p.Path(ring));
        b.Check("ring-clockwise",p=>p.Walk(false,ring));
        Array.Reverse(ring);
        b.Check("ring-counterclockwise",p=>p.Walk(false,ring));
        foreach(float x in new[]{West,East})
        {
            b.Check($"wall-x-{x}",p=>p.Partition(Hall(x,(North+South)*.5f),Vector3.right,
                North-South,1.18f,-184.10f,-195.90f));
            b.Check($"portals-x-{x}",p=>{
                foreach(float z in new[]{-184.10f,-195.90f})p.Portal(Hall(x,z),Vector3.right,1.18f);
            });
        }
        foreach(float z in new[]{North,South})
        {
            b.Check($"wall-z-{z}",p=>p.Partition(Hall(105,z),Vector3.forward,
                East-West,1.20f,98.46f,111.54f));
            b.Check($"portals-z-{z}",p=>{
                foreach(float x in new[]{98.46f,111.54f})p.Portal(Hall(x,z),Vector3.forward,1.20f);
            });
        }
        b.Check("old-north-outer-closed",p=>{
            // Probe the central pane beside its projecting mullion.
            foreach(float offset in new[]{-1.60f,-.91f,-.36f,.06f,.36f,.91f,1.60f})
            foreach(float y in new[]{.36f,1.155f,2.05f})
            foreach(float side in new[]{-1f,1f})
            {
                var center=Hall(OldDoor+offset,Facade)+Up*y;
                var dir=Vector3.forward*side;
                // Window hardware sits in front of the glass. Verify the panel behind it.
                bool hit=Physics.Raycast(center+dir*.095f,-dir,out var h,.118f,Mesh,Ignore);
                float face=side>0?.038f:.048f;
                float error=hit?Mathf.Abs(.095f-h.distance-face):float.NaN;
                p.Record(hit && error<.020f,center,error,"old door infill error");
            }
        });
        b.Check("new-north-outer-open",p=>{
            foreach(float dx in new[]{-.69f,0,.69f})
                p.Corridor(Hall(NewDoor+dx,-165.76f),Hall(NewDoor+dx,-160.55f));
            p.Corridor(Hall(NewDoor,-165.76f),Hall(111.54f,-165.76f));
            p.Corridor(Hall(111.54f,-165.76f),Hall(111.54f,NorthLane));
        });
        // Exterior platform to the new door, then turn west through the unchanged inner entry.
        var entry=new[]{Hall(111.231f,-148.666f),Hall(NewDoor,-160.55f),Hall(NewDoor,-165.76f),
            Hall(111.54f,-165.76f),Hall(111.54f,NorthLane),Hall(111.54f,-173.20f)};
        b.Check("walk-terrace-to-court",p=>p.Walk(false,entry));
        Array.Reverse(entry);
        b.Check("walk-court-to-terrace",p=>p.Walk(false,entry));
    }

    public static void Run()
    {
        var results=new Batch();
        try
        {
            Physics.SyncTransforms();
            First(results);
            Access(results);
            Second(results);
            Concourse(results);
        }
        catch(Exception ex)
        {
            results.Check("setup",p=>p.Record(false,Vector3.zero,0,ex.ToString()));
        }
        results.Summary();
    }
}
#endif

