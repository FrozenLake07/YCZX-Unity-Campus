using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// An individual animal, following the sampled western bank of the Luming Lake model.
/// The six actors share neighbours only. Each has its own destination, gait and feeding clock.
/// </summary>
[DisallowMultipleComponent]
public sealed class Swan : MonoBehaviour
{
    [SerializeField] int number;
    [SerializeField] float size;
    [SerializeField] Transform body;
    [SerializeField] Swan[] flock;

    public float Land { get; private set; }
    public int Transitions { get; private set; }
    public bool IsYoung => number >= 2;
    public bool Foraging => dip > .4f;
    public bool Alert => alarm > 0f;
    public float Speed => velocity.magnitude;

    const float Water = -.322f;
    const float Tau = 2 * Mathf.PI;
    static readonly Vector2[] Starts = {
        new Vector2(31.60f,-191.21f), new Vector2(34.69f,-193.39f),
        new Vector2(32.38f,-190.92f), new Vector2(32.65f,-191.53f),
        new Vector2(35.44f,-193.04f), new Vector2(35.76f,-193.6f)
    };
    static readonly float[] Scales = {1.05f,.98f,.298f,.283f,.276f,.262f};

    // The editor serializes only references to the original imported meshes.
    // Transient skin, feet and wave geometry belong to the running player.
    public static void Populate(Mesh[] shapes, Material opaque)
    {
        if (shapes == null || shapes.Length < 3 || !shapes[0] || !shapes[1] || !shapes[2] || !opaque)
            throw new ArgumentException("Swan.Populate needs two adult meshes, the cygnet mesh and the vertex-colour material.");
        var home = new GameObject("鹿鸣湖 · 黑天鹅一家").transform;
        var group = new Swan[6];
        for (int i=0; i<group.Length; i++) {
            var t = Child(home,i<2 ? "黑天鹅 "+(i+1) : "雏鸟 "+(i-1));
            t.position = new Vector3(Starts[i].x,Water,Starts[i].y);
            t.rotation = Quaternion.Euler(0,180,0);
            var a = group[i] = t.gameObject.AddComponent<Swan>();
            a.number=i; a.size=Scales[i];
            a.body = Child(t,"羽衣");
            a.body.localScale = Vector3.one * a.size;
            a.body.gameObject.AddComponent<MeshFilter>().sharedMesh=shapes[Math.Min(i,2)];
            a.body.gameObject.AddComponent<MeshRenderer>().sharedMaterial=opaque;
        }
        foreach (var a in group) a.flock = group;
    }

    static Transform Child(Transform root,string label)
    {
        var t=new GameObject(label).transform;
        t.SetParent(root,false);
        return t;
    }

    // Lake coordinates are Unity X/Z. Interpolate the actual quarter-metre shore vertices,
    // including the two knots outside each end used by the feet and bill.
    const float TurfStart=25.244f, TurfTop=.523f, TurfEdge=-.272f;
    static readonly float[] ShoreX={
        29.923916f,29.896835f,29.861021f,29.812180f,29.756664f,29.708439f,29.681082f,29.679562f,
        29.696722f,29.716597f,29.722725f,29.706623f,29.671530f,29.629347f,29.592707f,29.567022f,
        29.547279f,29.521481f,29.480270f,29.419788f,29.349155f,29.284763f,29.241690f,29.225634f,
        29.230051f,29.240145f,29.241325f,29.227129f,29.201979f,29.177261f,29.163193f,29.219223f,29.281260f
    };
    static float Edge(float z)
    {
        float u=Mathf.Clamp((z+196.25f)*4,0,ShoreX.Length-1);
        int i=Mathf.Min((int)u,ShoreX.Length-2);
        return Mathf.Lerp(ShoreX[i],ShoreX[i+1],u-i);
    }
    static float Lawn(Vector2 p)
    {
        float t=Mathf.Clamp01((p.x-TurfStart)/(Edge(p.y)-TurfStart));
        return TurfTop+(TurfEdge-TurfTop)*Mathf.Pow(t,1.41f)+.035f*Mathf.Sin(Mathf.PI*t)*Mathf.Sin(p.y*1.1f+p.x*.912f);
    }
    static float Ease(float lo,float hi,float u)
        => Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,u));
    // Only three clusters in the landing area project appreciably above
    // the five-centimetre lip. Use rounded profiles at sole scale.
    static float ShoreSupport(Vector2 p)
    {
        float d=Edge(p.y)-p.x;
        if(d>.32f)return Lawn(p);
        if(d<-.34f)return Water-.05f;
        float h=Mathf.Lerp(Water-.05f,Lawn(p),Ease(-.19f,.012f,d));
        float a=(p-new Vector2(29.504f,-192.65f)).sqrMagnitude;
        float b=(p-new Vector2(29.323f,-189.83f)).sqrMagnitude;
        float c=(p-new Vector2(29.327f,-189.56f)).sqrMagnitude;
        h=Mathf.Max(h,Mathf.Lerp(Water-.05f,-.216f,1-Ease(.003f,.032f,a)));
        h=Mathf.Max(h,Mathf.Lerp(Water-.05f,-.213f,1-Ease(.001f,.018f,b)));
        return Mathf.Max(h,Mathf.Lerp(Water-.05f,-.231f,1-Ease(.0005f,.013f,c)));
    }

    // Open water and a connected swath of turf. Ends are inside the two signs.
    // The expanded exclusion around the hooded boat includes both ends of the hull.
    const float West=26.32f, East=62.5f, Opening=33.38f;
    const float South=-211.2f, North=-176.84f, Low=-195.10f, High=-189.25f;
    const float Left=38.12f, Right=41.53f, Bottom=-196.43f, Top=-190.34f;
    static readonly Vector2[] Corners = {
        new Vector2(Opening+.41f,Low+.42f), new Vector2(Opening+.41f,High-.42f),
        new Vector2(Left-.47f,Bottom-.47f), new Vector2(Right+.47f,Bottom-.47f),
        new Vector2(Left-.47f,Top+.47f), new Vector2(Right+.47f,Top+.47f)
    };
    static bool InBoat(Vector2 p) => p.x>Left && p.x<Right && p.y>Bottom && p.y<Top;
    static Vector2 Confine(Vector2 p,Vector2 from)
    {
        p.x=Mathf.Clamp(p.x,West,East); p.y=Mathf.Clamp(p.y,South,North);
        if (p.x<Opening && (p.y<Low || p.y>High)) {
            if (from.x>=Opening) p.x=Opening;
            else p.y=Mathf.Clamp(p.y,Low,High);
        }
        if (InBoat(p)) {
            if (from.x<=Left) p.x=Left;
            else if (from.x>=Right) p.x=Right;
            else p.y=from.y<=Bottom ? Bottom : Top;
        }
        return p;
    }
    static bool Slab(float a,float d,float lo,float hi,ref float enter,ref float exit)
    {
        if (Mathf.Abs(d)<.00001f) return a>lo && a<hi;
        float u=(lo-a)/d,v=(hi-a)/d;
        enter=Mathf.Max(enter,Mathf.Min(u,v)); exit=Mathf.Min(exit,Mathf.Max(u,v));
        return exit>enter;
    }
    static bool Clear(Vector2 p, Vector2 goal)
    {
        if (p.x<Opening && goal.x<Opening) return true;
        Vector2 v=goal-p;
        if (p.x<Opening || goal.x<Opening) {
            float z=p.y+v.y*((Opening-p.x)/v.x);
            if (z<Low || z>High) return false;
        }
        float enter=0,exit=1;
        return !(Slab(p.x,v.x,Left,Right,ref enter,ref exit)
              && Slab(p.y,v.y,Bottom,Top,ref enter,ref exit));
    }
    static Vector2 Aim(Vector2 p, Vector2 goal)
    {
        // Only take an intermediate point if an actual boundary obscures the goal.
        if (Clear(p,goal)) return goal;
        float best=float.PositiveInfinity; Vector2 next=goal;
        foreach (Vector2 a in Corners) {
            if (!Clear(p,a)) continue;
            float dist=Vector2.Distance(p,a);
            if (Clear(a,goal)) {
                float d=dist+Vector2.Distance(a,goal);
                if (d<best) { best=d; next=a; }
            } else foreach (Vector2 b in Corners) {
                if (!Clear(a,b) || !Clear(b,goal)) continue;
                float d=dist+Vector2.Distance(a,b)+Vector2.Distance(b,goal);
                if (d<best) { best=d; next=a; }
            }
        }
        return next;
    }

    System.Random dice;
    Vector2 pos, velocity, target, steerTo;
    float phase,clock,yaw=180,think,rest,alarm,dip,deadline,visit,walk,scan;
    bool ashore,wantLand;
    Vector2 paceOrigin,detour;
    float still,detourTime;
    Vector2 visitor;
    float calm;
    float cruise,waitForBreak,reaction,turn,paddling;
    bool peck;
    Vector2 following;
    Vector2 Forward => new Vector2(Mathf.Cos(yaw*Mathf.Deg2Rad),-Mathf.Sin(yaw*Mathf.Deg2Rad));
    void Pause(float time)
    {
        rest=time;
        peck=Mathf.Sin(phase*9.114f+clock*.836f+number)>(ashore?-.77f:-.37f);
        waitForBreak=clock+time+1.2f+.36f*number;
    }
    void Shore()
    {
        float signed=Edge(pos.y)-pos.x;
        Land=Ease(-.39f*size-.029f,.129f*size+.024f,signed);
        if ((!ashore && Land>.979f) || (ashore && Land<.021f)) {
            ashore=!ashore; Transitions++;
            visit=clock+(ashore ? R(12.7f,21.9f) : R(17.4f,36f));
        }
    }
    // If a stationary observer is standing in the landing, use an open side
    // of the same bank. Keep the obstacle graph for the boat and far shore.
    Vector2 AroundVisitor(Vector2 goal)
    {
        if (calm<.147f || visitor.x<West-.76f || visitor.x>Opening+3.6f ||
            visitor.y<Low-1.53f || visitor.y>High+1.53f || alarm>0)return goal;
        Vector2 delta=goal-pos;
        if (delta.sqrMagnitude<.075f)return goal;
        float t=Mathf.Clamp01(Vector2.Dot(visitor-pos,delta)/delta.sqrMagnitude);
        float radius=2.5f-.99f*calm;
        if ((pos+delta*t-visitor).sqrMagnitude>(radius+.26f)*(radius+.26f))return goal;
        float pad=radius+.278f;
        float s=visitor.y-pad,n=visitor.y+pad;
        bool south=s>=Low+.157f,north=n<=High-.157f;
        if (!south&&!north)return goal;
        float lane=!north || (south && pos.y+goal.y<2*visitor.y) ? s:n;
        float x=visitor.x;
        float dir=goal.x>=pos.x?1:-1;
        if (Mathf.Abs(pos.y-visitor.y)<pad-.062f && (x-pos.x)*dir>0)
            x-=dir*(radius+.25f);
        else x+=dir*(radius+.25f);
        return Confine(new Vector2(Mathf.Clamp(x,West+.34f,Left-.36f),lane),pos);
    }
    bool ReachableFood()
    {
        Vector2 dir=Forward;
        float length=size*(IsYoung?.707f:.98f);
        Vector2 tip=pos+dir*length;
        float inland=Edge(tip.y)-tip.x;
        if (ashore ? inland<.071f : inland>-.107f || InBoat(tip))return false;
        foreach(var a in flock) {
            if(!a||a==this||!a.isActiveAndEnabled)continue;
            Vector2 d=a.pos-pos;
            if(d.sqrMagnitude>3.3f)continue;
            float clearance=.305f*a.size+.11f*size;
            float along=Mathf.Clamp(Vector2.Dot(d,dir),.36f*size,length);
            if ((d-dir*along).sqrMagnitude<clearance*clearance)return false;
        }
        return true;
    }
    float R(float min,float max) => Mathf.Lerp(min,max,(float)dice.NextDouble());
    Vector2 Grass()
    {
        Vector2 p=new Vector2(R(26.91f,28.45f),R(-194.55f,-189.89f));
        // A visitor watching from one spot leaves the other side of the bank free.
        if (calm>.31f && visitor.x>West-1.65f && visitor.x<Opening+1.84f &&
            visitor.y>Low-1.9f && visitor.y<High+1.9f && Mathf.Abs(p.y-visitor.y)<2.04f) {
            float a=visitor.y-2.04f, b=visitor.y+2.04f;
            bool south=b>High-.48f || (a>Low+.48f && R(0,1)<.5f);
            p.y=south ? R(Low+.48f,a) : R(b,High-.48f);
        }
        return p;
    }
    Vector2 Swim(bool distant)
    {
        if (!distant) return new Vector2(R(31.15f,36.87f),R(-194.78f,-189.72f));
        Vector2 p;
        do p=new Vector2(R(35,57.8f),R(-208.89f,-178.85f)); while (InBoat(p));
        return p;
    }
    void Initialize(int seed)
    {
        dice=new System.Random(seed);
        phase=R(0,Tau); walk=R(0,Tau); scan=R(-1,1);
        cruise=.988f+.037f*Mathf.Sin(phase*1.7f+number*1.8f);
        following=Vector2.left;
        paddling=phase;

        wantLand=true;
        // The first excursion starts near the water's edge, in sight of the visitor.
        target=Grass();
        if (!IsYoung) target.y=number==0 ? R(-192.0f,-190.65f) : R(-194.47f,-192.95f);
        deadline=20f; visit=0; paceOrigin=pos;
    }
    void NewTrip(bool bank)
    {
        wantLand=bank; rest=0;
        target=bank ? Grass() : Swim(R(0,1)<(number==0 ? .14f : .32f));
        if (!bank && !IsYoung && target.x>Left && flock[1-number] && !flock[1-number].ashore) {
            var other=flock[1-number];
            if ((target-other.pos).sqrMagnitude>256 && Mathf.Sin(phase+clock*.38f)>-.33f) {
                Vector2 at=other.pos+new Vector2(3.5f*Mathf.Cos(clock),3.8f*Mathf.Sin(phase+clock));
                if(at.x>Opening+.62f&&!InBoat(at))target=Confine(at,pos);
            }
        }
        deadline=clock+9+2*Vector2.Distance(pos,target);
        think=0;
    }
    // A nearby visitor can interrupt even the first approach to shore.
    // A water-to-water retreat has no shoreline event to start its next visit.
    void Retreat(Vector2 visitor)
    {
        wantLand=false; rest=0; think=0;
        Vector2 away=pos-visitor;
        if (pos.x<Opening+3.9f) {
            float side=away.y<0 ? -1 : 1;
            target=new Vector2(Mathf.Clamp(pos.x+R(2.8f,5.1f),31.87f,37.63f),
                Mathf.Clamp(pos.y+side*R(.62f,2.51f),Low+.29f,High-.29f));
        } else {
            Vector2 dir=away.sqrMagnitude>.001f ? away.normalized : Vector2.right;
            target=Confine(pos+dir*R(3.2f,5.62f)+new Vector2(-dir.y,dir.x)*R(-2,2),pos);
        }
        deadline=clock+10+2*Vector2.Distance(pos,target);
        if (!ashore) visit=clock+(calm>.5f ? R(5.61f,10.37f) : R(11.38f,22.6f));
    }

    // Only used if a moving bird has made almost no progress. Look for a
    // short clear step around a companion, bank corner or the moored boat.
    Vector2 Sidestep(Vector2 intended, Vector2 visitor)
    {
        Vector2 heading=intended.normalized;
        float best=float.NegativeInfinity;
        Vector2 choice=pos;
        float stride=IsYoung ? .83f : 1.07f;
        for (int i=0;i<12;i++) {
            float a=phase+i*Tau/12;
            Vector2 direction=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
            Vector2 candidate=pos+direction*stride;
            if (candidate.x<West || candidate.x>East || candidate.y<South || candidate.y>North ||
                (candidate.x<Opening && (candidate.y<Low || candidate.y>High)) ||
                InBoat(candidate) || !Clear(pos,candidate)) continue;
            float score=.48f*Vector2.Dot(heading,direction);
            if ((pos-visitor).sqrMagnitude<12.25f) score+=1.45f*Vector2.Distance(candidate,visitor);
            foreach(var other in flock) {
                if (!other || !other.isActiveAndEnabled || other==this) continue;
                Vector2 delta=other.pos-pos;
                if (delta.sqrMagnitude>6.25f) continue;
                float r=(size+other.size)*.54f+.12f;
                Vector2 gap=delta-direction*Mathf.Clamp(Vector2.Dot(delta,direction),0,stride);
                score-=5.8f*Mathf.Max(0,r-gap.magnitude);
                score+=.19f*Mathf.Min(2,Vector2.Distance(other.pos,candidate));
            }
            if (score>best) {choice=candidate;best=score;}
        }
        return choice;
    }
    void Decide()
    {
        if (IsYoung) {
            var adult=flock[(number-2)/2];
            if (!adult || !adult.isActiveAndEnabled) adult=flock[1-(number-2)/2];
            if (!adult || !adult.isActiveAndEnabled) {
                if (clock>deadline || (pos-target).sqrMagnitude<.05f) NewTrip(!wantLand);
                steerTo=Aim(pos,target); think=.24f;
                return;
            }
            bool hurry=(pos-adult.pos).sqrMagnitude>3.2f;
            Vector2 heading=adult.velocity.sqrMagnitude>.024f ? adult.velocity.normalized : adult.Forward;
            // A short memory of the previous course keeps a chick from orbiting
            // the adult when the adult turns to graze.
            float ease=hurry?.78f:adult.Speed<.12f?.194f:(number%2==0?.457f:.372f);
            following=Vector2.Lerp(following,heading,ease);
            Vector2 dir=following.sqrMagnitude>.073f?following.normalized:heading;
            // Gentle wandering around a trailing station, not a fixed offset or parented transform.
            float sign=number%2==0 ? -1f : 1f;
            Vector2 side = new Vector2(-dir.y,dir.x)*sign;
            Vector2 slot = adult.pos - dir*(.69f+.21f*Mathf.Sin(clock*.83f+phase))
                         + side*(.37f+.15f*Mathf.Cos(clock*.92f+phase));
            if (adult.ashore && !hurry) {
                slot.x=Mathf.Clamp(slot.x,26.51f,Edge(slot.y)-.42f);
                slot.y=Mathf.Clamp(slot.y,Low+.11f,High-.11f);
            }
            target=Confine(slot,adult.pos);
            if (hurry || adult.Speed>.34f) rest=0;
            else if (clock>waitForBreak && rest<=0 && (target-pos).sqrMagnitude<.104f && R(0,1)<.36f) Pause(R(.63f,2.07f));
        } else {
            if (alarm<=0 && clock>visit && ashore==wantLand) NewTrip(!ashore);
            else if (clock>deadline) NewTrip(wantLand);
            else if ((target-pos).sqrMagnitude<.095f && rest<=0) {
                Pause(ashore ? R(1.51f,4.1f) : R(.85f,2.67f));
                target=wantLand ? Grass() : Swim(!ashore && R(0,1)<.10f);
                deadline=clock+rest+10f+2f*Vector2.Distance(pos,target);
            }
        }
        steerTo=AroundVisitor(Aim(pos,target));
        think=R(.183f,.361f);
    }
    void Step(float dt, Vector2 person)
    {
        clock+=dt; rest-=dt; think-=dt; alarm-=dt;
        float oldYaw=yaw;
        Vector2 away=pos-person;
        // Resume grazing at a respectful distance if a visitor stands still.
        // Moving towards the family immediately restores the wider alert range.
        if ((visitor-person).sqrMagnitude>.1024f || away.sqrMagnitude>196f) {
            visitor=person;
            calm=0;
        } else calm=Mathf.Min(1,calm+dt*.042f);
        float flightRange=2.5f-.99f*calm;
        if (away.sqrMagnitude<flightRange*flightRange) {
            if (alarm<=0) {
                detourTime=0;
                if (!IsYoung) Retreat(person);
            }
            if (!IsYoung && !ashore) visit=Mathf.Max(visit,clock+4.3f);
            alarm=1.35f; rest=0;
        }
        if (think<=0) Decide();
        Vector2 to=steerTo-pos;
        float max=IsYoung ? Mathf.Lerp(1.27f,.766f,Land) : Mathf.Lerp(.901f,.498f,Land);
        paddling+=dt*(IsYoung?9.2f:5.84f)*cruise;
        max*=cruise*(1+.045f*(1-Land)*Mathf.Sin(paddling));
        float approach=IsYoung ? 2.74f : 1.76f;
        Vector2 desire=rest>0 ? Vector2.zero : Vector2.ClampMagnitude(to*approach,max);
        if (!IsYoung && alarm<=0) {
            // Wait beyond the disturbance if a cygnet has fallen behind.
            for(int i=2+number*2;i<=3+number*2;i++) {
                var young=flock[i];
                if (young && young.isActiveAndEnabled && (young.pos-pos).sqrMagnitude>11.56f)
                    desire*=.035f;
            }
        }
        float flightBuffer=flightRange+.40f;
        if (away.sqrMagnitude<flightBuffer*flightBuffer && alarm>0) {
            if (away.sqrMagnitude<.01f) away=Vector2.right;
            Vector2 n=away.normalized;
            if (IsYoung && to.sqrMagnitude>1.6f && away.sqrMagnitude>1.56f) {
                // Circle around a nearby visitor to rejoin the parent.
                Vector2 side=new Vector2(-n.y,n.x);
                if (Vector2.Dot(to,side)<0) side=-side;
                if (pos.x<West+.21f && side.x<-.71f) side=-side;
                desire=(side*.89f+n*.32f+to.normalized*.55f)*max;
            } else desire=n*(max*1.47f)+Vector2.right*.39f;
        }
        // Never interrupt planned feeding, a rest or a parent waiting for
        // young. When blocked, steer to open space instead of pushing harder.
        detourTime-=dt;
        if (detourTime>0 && (detour-pos).sqrMagnitude>.017f) {
            desire=Vector2.ClampMagnitude((detour-pos)*approach,max);
        } else if (rest>0 || desire.sqrMagnitude<.052f || (pos-paceOrigin).sqrMagnitude>.0324f) {
            still=0; paceOrigin=pos;
        } else if ((still+=dt)>1.86f) {
            detour=Sidestep(to,person);
            detourTime=IsYoung ? .98f : 1.37f;
            still=0; paceOrigin=pos; think=0;
        }
        // Spacing anticipates where the other bird will be, using a short horizon.
        Vector2 repel=Vector2.zero;
        foreach (var a in flock) {
            if (!a || a==this || !a.isActiveAndEnabled) continue;
            Vector2 gap=pos-a.pos;
            if (gap.sqrMagnitude>2.4f) continue;
            float space=.521f*(size+a.size)+.053f;
            float actual=gap.magnitude;
            Vector2 future=gap+(velocity-a.velocity)*.19f;
            float d=Mathf.Min(actual,future.magnitude);
            if (d<space) {
                Vector2 n=actual>.001f ? gap/actual : (number<a.number ? Vector2.up : Vector2.down);
                float pressure=(space-d)/space;
                Vector2 sidestep=new Vector2(-n.y,n.x);
                repel+=(n+.41f*sidestep)*pressure*(IsYoung ? 3.55f : 2.37f)*(!IsYoung && a.IsYoung ? .52f : 1);
            }
        }
        desire=Vector2.ClampMagnitude(desire+repel,alarm>0 ? max*1.73f : max);
        if (desire.sqrMagnitude>.0019f) {
            float angle=-Mathf.Atan2(desire.y,desire.x)*Mathf.Rad2Deg;
            yaw=Mathf.MoveTowardsAngle(yaw,angle,dt*(IsYoung ? 205f : 112f));
            float alignment=Mathf.Clamp01(Mathf.Cos((angle-yaw)*Mathf.Deg2Rad));
            desire*=.13f+.87f*alignment;
            if (alarm<=0&&alignment>.085f)
                desire=Vector2.Lerp(desire,Forward*desire.magnitude,.32f*(1-Land));
        }
        velocity=Vector2.MoveTowards(velocity,desire,dt*(IsYoung ? 3.16f : 1.82f));
        Vector2 newPos=Confine(pos+velocity*dt,pos);
        // Both agents steer independently. Enforce a physical minimum even during
        // an abrupt reversal, when steering alone can lag behind the new intent.
        for (int pass=0;pass<2;pass++) foreach(var a in flock) {
            if (!a || a==this || !a.isActiveAndEnabled) continue;
            Vector2 gap=newPos-a.pos;
            float solid=.433f*(size+a.size)+.02f;
            if (gap.sqrMagnitude>=solid*solid || gap.sqrMagnitude<.000001f) continue;
            Vector2 n=gap.normalized;
            newPos=Confine(a.pos+n*solid,pos);
            velocity-=n*Mathf.Min(0,Vector2.Dot(n,velocity));
        }
        if (newPos.x==pos.x) velocity.x=0;
        if (newPos.y==pos.y) velocity.y=0;
        Vector2 traveled=newPos-pos;
        pos=newPos;
        Shore();
        turn=Mathf.MoveTowards(turn,Mathf.Clamp(Mathf.DeltaAngle(oldYaw,yaw)/(135*dt),-1,1),dt*4.9f);
        reaction=Mathf.MoveTowards(reaction,alarm>0?1:0,dt*(alarm>0?4.4f:1.85f));
        // Phase follows accepted displacement, so a foot does not keep walking
        // in place during a turn or while a companion is in the way.
        float strideLength=Stride*size;
        walk+=Tau*traveled.magnitude/strideLength;
        if(walk>Tau)walk-=Tau;
        float feed=0;
        if (alarm<=0 && peck && rest>.08f && Speed<.164f && ReachableFood()) {
            // Short pauses within a long graze raise the bill between bites.
            float pause=Ease(.81f,.98f,Mathf.Sin(clock*3.68f+phase*1.84f));
            feed=1-.19f*pause;
        }
        dip=Mathf.MoveTowards(dip,feed,dt*(feed>dip ? 1.64f : 2.39f));
    }

    const float Stride=.637f;
    float Waterline(float bob)
    {
        float h=Water+size*(.009f*bob+.003f*Mathf.Sin(paddling));
        if (Land<=0)return h;
        float terrain=Mathf.Max(ShoreSupport(pos),Lawn(pos));
        float rise=terrain+size*(IsYoung?.19f:.24f);
        float blend=Mathf.Max(Land,.89f*Ease(-.34f*size-.075f,.01f,Edge(pos.y)-pos.x));
        return Mathf.Lerp(h,rise,blend);
    }
    void StridePose(int foot, float gait, out float heel, out float lift)
    {
        float u=walk/Tau+.5f*foot;
        if (u>=1)u-=1;
        // A planted sole travels backwards relative to the torso at its walking
        // speed. Only the airborne half of the step swings rapidly forward.
        const float contact=.548f;
        float swing=Mathf.Clamp01((u-contact)/(1-contact));
        float back=u<contact ? u/contact : 1-Mathf.SmoothStep(0,1,swing);
        heel=-.105f+Stride*contact*gait*(.5f-back);
        lift=.082f*gait*Mathf.Sin(Mathf.PI*swing);
    }
    Transform hinge,bend,bill;
    Transform[] feet;
    Mesh skin,web,waves;
    Transform watcher;
    void Start()
    {
        if (!body || flock==null || flock.Length!=6) { enabled=false; return; }
        pos=new Vector2(transform.position.x,transform.position.z);
        Initialize(unchecked(Environment.TickCount*37 + number*37117));
        var original=body.GetComponent<MeshRenderer>();
        var mat=original.sharedMaterial;
        Rig(original);
        MakeFeet(mat);
        MakeWaves(mat);
        emit=.012f+.044f*number;
    }
    void Update()
    {
        if (!watcher) {
            var cam=Camera.main; if(!cam){ var visit=FindObjectOfType<Walk>(); if(visit)cam=visit.eye; }
            if (cam) watcher=cam.transform;
        }
        Vector3 eye=watcher ? watcher.position : new Vector3(1000,10,1000);
        Vector2 person=Mathf.Abs(eye.y)<3.15f ? new Vector2(eye.x,eye.z) : new Vector2(1000,1000);
        float elapsed=Time.deltaTime;
        if (elapsed<=0) return;
        int parts=Mathf.Clamp(Mathf.CeilToInt(elapsed*28),1,20);
        for(int s=0;s<parts;s++) Step(elapsed/parts,person);
        Pose((eye-transform.position).sqrMagnitude,elapsed);
    }

    // Each neck, head, eye, beak and contour feather is a separate island in
    // the source mesh. Keep small rigid features together through a deep bend.
    static int Root(int[] groups,int i)
    {
        while (groups[i]!=i) { groups[i]=groups[groups[i]]; i=groups[i]; }
        return i;
    }
    static Bounds[] Parts(Vector3[] vertices,int[] triangles,out int[] groups)
    {
        groups=new int[vertices.Length];
        for(int i=0;i<groups.Length;i++) groups[i]=i;
        for(int k=0;k<triangles.Length;k+=3) {
            int a=Root(groups,triangles[k]);
            groups[Root(groups,triangles[k+1])]=a;
            groups[Root(groups,triangles[k+2])]=a;
        }
        var boxes=new Bounds[groups.Length];
        for(int i=0;i<groups.Length;i++) boxes[i]=new Bounds(vertices[i],Vector3.zero);
        for(int i=0;i<groups.Length;i++) {
            groups[i]=Root(groups,i);
            boxes[groups[i]].Encapsulate(vertices[i]);
        }
        return boxes;
    }
    Material feather;
    void Rig(MeshRenderer original)
    {
        var src=body.GetComponent<MeshFilter>().sharedMesh;
        if (!src || !src.isReadable) return;
        Vector3 a=number==0 ? new Vector3(.346f,.211f,0) : number==1 ? new Vector3(.293f,.221f,0) : new Vector3(.341f,.197f,0);
        Vector3 b=number==0 ? new Vector3(.364f,.419f,0) : number==1 ? new Vector3(.212f,.441f,0) : new Vector3(.362f,.279f,0);
        Vector3 c=number==0 ? new Vector3(.418f,.691f,0) : number==1 ? new Vector3(.275f,.694f,0) : new Vector3(.394f,.337f,0);
        hinge=Child(body,"颈根"); hinge.localPosition=a;
        bend=Child(hinge,"颈弯"); bend.localPosition=b-a;
        bill=Child(bend,"颅首"); bill.localPosition=c-b;
        var joints=new []{body,hinge,bend,bill};
        var bind=new Matrix4x4[joints.Length];
        for(int k=0;k<joints.Length;k++) bind[k]=joints[k].worldToLocalMatrix*body.localToWorldMatrix;
        var coords=src.vertices;
        var triangles=src.triangles;
        var parts=Parts(coords,triangles,out var group);
        // The importer keeps static assets in separate compact streams.
        // Bind a fresh standard mesh and leave the shared source untouched.
        skin=new Mesh { name=src.name+" · 活动颈部", vertices=coords, triangles=triangles, colors32=src.colors32 };
        skin.RecalculateNormals();
        var weights=new BoneWeight[coords.Length];
        for(int i=0;i<coords.Length;i++) {
            Vector3 p=coords[i]; float y=p.y;
            int lower=0; float w=0;
            Bounds island=parts[group[i]];
            if (island.min.x>.30f && island.min.y>.28f) { lower=2; w=1; }
            else if (island.min.x>.114f && island.min.y<.18f && island.max.y>.33f) {
                if (y>(IsYoung ? .309f : .54f)) {
                    lower=2; w=Mathf.InverseLerp(IsYoung ? .309f : .546f, IsYoung ? .361f : .687f,y);
                } else if (y>(IsYoung ? .231f : .31f)) {
                    lower=1; w=Mathf.InverseLerp(IsYoung ? .238f : .334f, IsYoung ? .304f : .512f,y);
                } else w=Mathf.InverseLerp(IsYoung ? .147f : .139f, IsYoung ? .231f : .301f,y);
            }
            if(w>.5f) weights[i]=new BoneWeight{ boneIndex0=lower+1,weight0=w,boneIndex1=lower,weight1=1-w };
            else weights[i]=new BoneWeight{ boneIndex0=lower,weight0=1-w,boneIndex1=lower+1,weight1=w };
        }
        skin.bindposes=bind; skin.boneWeights=weights;
        var live=Child(body,"羽衣 · 动态").gameObject.AddComponent<SkinnedMeshRenderer>();
        live.rootBone=body; live.bones=joints; live.sharedMesh=skin;
        var shader=Resources.Load<Shader>("Plumage"); feather=shader?new Material(shader):null; live.sharedMaterial=feather?feather:original.sharedMaterial; live.quality=SkinQuality.Bone2;
        live.localBounds=new Bounds(new Vector3(.18f,.219f,0),new Vector3(2.52f,1.83f,1.75f));
        original.enabled=false;
    }
    void Pose(float dist2,float dt)
    {
        float bob=Mathf.Sin(clock*(1.87f+.071f*number)+phase), s=Speed;
        float gait=Land*Ease(.025f,IsYoung?.43f:.327f,s);
        float h=Waterline(bob);
        transform.SetPositionAndRotation(new Vector3(pos.x,h,pos.y),Quaternion.Euler(0,yaw,0));
        Vector2 dir=Forward;
        float reach=.194f*size;
        float climb=Land>.01f ? Land*Mathf.Atan2(Lawn(pos+dir*reach)-Lawn(pos-dir*reach),reach*2)*Mathf.Rad2Deg:0;
        float feed=Mathf.SmoothStep(0,1,dip);
        float roll=1.07f*bob+(gait*4.33f)*Mathf.Sin(walk)+turn*(1.8f-Land);
        float pitch=climb*.928f+.73f*Mathf.Sin(2.43f*clock+phase)+gait*1.48f*Mathf.Sin(walk*2);
        body.localPosition=new Vector3(0,.012f*size*gait*Mathf.Cos(2*walk),0);
        body.localRotation=Quaternion.Euler(roll,0,pitch-feed*(number==1?6f:8f));
        if (hinge!=null) {
            float glance=Mathf.Sin(clock*1.09f+phase)*8.9f+Mathf.Sin(clock*.511f+scan)*12f;
            Vector2 watch=visitor-pos;
            if (watch.sqrMagnitude<18.49f) {
                float bearing=Mathf.DeltaAngle(yaw,-Mathf.Atan2(watch.y,watch.x)*Mathf.Rad2Deg);
                float interest=Mathf.Clamp01((4.3f-watch.magnitude)*.47f)*(1-.58f*calm);
                glance=Mathf.Lerp(glance,Mathf.Clamp(bearing,-29f,29f),interest);
            }
            glance=(glance+6f*turn)*(1-.88f*feed);
            // Grass and water require different angles for each rest shape.
            // A mesh with a naturally bowed neck needs less head rotation.
            float rootAngle,midAngle,headAngle;
            if (IsYoung) {
                rootAngle=Mathf.Lerp(-71,-68,Land);midAngle=-41;headAngle=Mathf.Lerp(104,50,Land);
            } else if (number==0) {
                rootAngle=Mathf.Lerp(-50,-86,Land);midAngle=-37;headAngle=Mathf.Lerp(50,106,Land);
            } else {
                rootAngle=Mathf.Lerp(-71,-98,Land);midAngle=Mathf.Lerp(-37,-29,Land);headAngle=Mathf.Lerp(112,116,Land);
            }
            float still=1-.85f*feed;
            float breath=Mathf.Sin(clock*2.45f+phase);
            if (feed>.05f&&Land>.8f) {
                float span=(IsYoung?.56f:number==0?.967f:.816f)*size;
                float slope=Mathf.Atan2(Lawn(pos+dir*span)-Lawn(pos),span)*Mathf.Rad2Deg;
                rootAngle+=Mathf.Clamp((slope-pitch)*1.34f,-8f,8f);
            }
            hinge.localRotation=Quaternion.Euler(0,glance*.18f,rootAngle*feed+still*(1.84f*bob+2.35f*reaction));
            bend.localRotation=Quaternion.Euler(0,glance*.32f,midAngle*feed+still*(1.3f*breath-1.14f*gait*Mathf.Sin(walk*2)));
            bill.localRotation=Quaternion.Euler(0,glance*.5f,headAngle*feed+1.82f*still*bob+8.84f*reaction);
        }
        Feet(gait,dir,h,dist2);
        Ripples(dt,dir,dist2);
    }

    // One shared low-polygon webbed foot per pair. Its heel follows the local grade.
    void MakeFeet(Material mat)
    {
        var v=new List<Vector3>(); var t=new List<int>();
        Vector3[] axis={new Vector3(0,.019f,0),new Vector3(-.038f,.137f,0),new Vector3(.029f,.242f,0)};
        for(int i=0;i<3;i++) for(int j=0;j<8;j++) {
            float a=Tau*j/8, rad=i==1?.026f:.021f;
            v.Add(axis[i]+rad*new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)));
            if(i==0) continue;
            int q=(i-1)*8+j,u=(i-1)*8+(j+1)%8;
            t.AddRange(new[]{q,q+8,u,u,q+8,u+8});
        }
        int start=v.Count;
        Vector2[] rim={new Vector2(-.033f,0),new Vector2(.028f,.034f),new Vector2(.123f,.081f),
            new Vector2(.13f,.034f),new Vector2(.174f,0),new Vector2(.13f,-.035f),
            new Vector2(.123f,-.081f),new Vector2(.028f,-.034f)};
        for(int k=0;k<2;k++) foreach(Vector2 p in rim) v.Add(new Vector3(p.x,k==0?.003f:.017f,p.y));
        for(int j=0;j<8;j++) {
            int a=start+j,b=start+(j+1)%8;
            t.AddRange(new []{a,b,b+8,a,b+8,a+8});
            if(j>0 && j<7) t.AddRange(new []{start+8,a+8,b+8,start,b,a});
        }
        var colors=new Color32[v.Count];
        for (int j=0;j<colors.Length;j++) colors[j]=IsYoung ? new Color32(108,87,73,0) : new Color32(54,56,59,0);
        web=new Mesh { name="蹼足", vertices=v.ToArray(), triangles=t.ToArray(), colors32=colors };
        web.RecalculateNormals();
        feet=new Transform[2];
        for(int i=0;i<2;i++) {
            Transform f=feet[i]=Child(transform,i==0?"左蹼":"右蹼");
            f.gameObject.AddComponent<MeshFilter>().sharedMesh=web;
            f.gameObject.AddComponent<MeshRenderer>().sharedMaterial=mat;
            f.gameObject.SetActive(false);
        }
    }
    void Feet(float gait,Vector2 dir,float h,float dist2)
    {
        bool show=Land>.32f && dist2<1850;
        for(int i=0;i<2;i++) {
            var foot=feet[i];
            if (foot.gameObject.activeSelf!=show) foot.gameObject.SetActive(show);
            if (!show) continue;
            StridePose(i,gait,out float x,out float lift);
            float sign=i==0?-1:1,z=sign*.119f;
            Vector2 side=new Vector2(-dir.y,dir.x);
            Vector2 at=pos+(dir*x+side*z)*size;
            Vector2 toe=dir*.98768834f+side*(sign*.15643447f);
            float ground=ShoreSupport(at);
            float heel=(ground-h)/size+lift;
            float len=.147f*size;
            float pitch=Mathf.Atan2(ShoreSupport(at+toe*len)-ground,len)*Mathf.Rad2Deg;
            foot.localPosition=new Vector3(x,heel,z)*size;
            foot.localRotation=Quaternion.Euler(0,-sign*9,Mathf.Clamp(pitch,-33,33));
            foot.localScale=new Vector3(1,Mathf.Clamp((-heel+.018f)/.242f,.38f,1.53f),1)*size;
        }
    }

    const int Rings=3, Segments=32;
    static readonly Vector2[] circle=Circle(1),lobes=Circle(4);
    static Vector2[] Circle(int k)
    {
        var p=new Vector2[Segments];
        for(int j=0;j<Segments;j++) {
            float a=Tau*j*k/Segments;
            p[j]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
        }
        return p;
    }
    MeshRenderer trail;
    Vector3[] wavePoints;
    readonly Vector2[] centres=new Vector2[Rings], headings=new Vector2[Rings];
    readonly float[] age=new float[Rings];
    int ring;
    float emit;
    void MakeWaves(Material mat)
    {
        var t=Child(transform,"划水余纹");
        waves=new Mesh { name="水纹 · 局部" };
        waves.MarkDynamic();
        wavePoints=new Vector3[Rings*Segments*2];
        var ids=new int[Rings*Segments*6];
        var colors=new Color32[wavePoints.Length];
        var normals=new Vector3[wavePoints.Length];
        for(int i=0;i<Rings;i++) {
            age[i]=2;
            for(int j=0;j<Segments;j++) {
                int a=(i*Segments+j)*2,b=(i*Segments+(j+1)%Segments)*2,k=a*3;
                ids[k]=a; ids[k+1]=b; ids[k+2]=a+1; ids[k+3]=a+1; ids[k+4]=b; ids[k+5]=b+1;
                colors[a]=new Color32(109,151,147,0); colors[a+1]=new Color32(185,211,195,0);
                normals[a]=normals[a+1]=Vector3.up;
            }
        }
        waves.vertices=wavePoints; waves.triangles=ids; waves.colors32=colors; waves.normals=normals;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=waves;
        trail=t.gameObject.AddComponent<MeshRenderer>(); trail.sharedMaterial=mat;
        trail.shadowCastingMode=ShadowCastingMode.Off; trail.receiveShadows=false;
    }
    void Ripples(float dt,Vector2 dir,float dist2)
    {
        emit-=dt;
        float activity=Mathf.Clamp01(Speed*1.33f+dip*.48f);
        if (emit<=0 && Land<.2f && dist2<4200) {
            emit=(.87f-.44f*activity)*(1+.082f*Mathf.Sin(clock*1.28f+phase));
            centres[ring]=pos-dir*(.151f*size); headings[ring]=dir; age[ring]=0;
            ring=(ring+1)%Rings;
        }
        bool any=false;
        for(int i=0;i<Rings;i++) {
            age[i]+=dt;
            if (age[i]<1.37f && dist2<4200) any=true;
        }
        trail.enabled=any;
        if (!any) return;
        // Each ripple stays at its point of origin while the bird moves on.
        trail.transform.rotation=Quaternion.identity;
        float ca=Mathf.Cos(clock*2.35f+phase),sa=Mathf.Sin(clock*2.35f+phase);
        float elevation=Water+.009f-transform.position.y;
        for(int i=0;i<Rings;i++) {
            float u=age[i]/1.37f;
            Vector2 f=headings[i],r=new Vector2(-f.y,f.x);
            for(int j=0;j<Segments;j++) {
                int k=(i*Segments+j)*2;
                if (u>=1) { wavePoints[k]=wavePoints[k+1]=Vector3.zero; continue; }
                float c=circle[j].x,s=circle[j].y;
                Vector2 normal=f*c+r*s;
                Vector2 p=centres[i]+size*(f*(c*.44f)+r*(s*.239f)+normal*(u*.47f));
                float wobble=lobes[j].y*ca+lobes[j].x*sa;
                float w=size*(1-u)*(.0102f+.0075f*wobble)*(1-.5f*c)*(.52f+.48f*activity);
                if (p.x<31f&&p.x<Edge(p.y)+.034f) w=0;
                Vector2 delta=p-pos;
                float h=elevation+.001f*i;
                wavePoints[k]=new Vector3(delta.x,h,delta.y);
                wavePoints[k+1]=wavePoints[k]+new Vector3(normal.x,0,normal.y)*w;
            }
        }
        waves.vertices=wavePoints;
        waves.bounds=new Bounds(Vector3.zero,new Vector3(8,3,8));
    }
    void OnDestroy()
    {
        if(feather)Destroy(feather); if (skin) Destroy(skin);
        if (web) Destroy(web);
        if (waves) Destroy(waves);
    }
}

