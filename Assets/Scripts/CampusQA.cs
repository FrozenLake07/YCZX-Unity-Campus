#if CAMPUS_QA
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Separate player built only by CampusBuilder.BuildQA. Not part of the normal player.
[DefaultExecutionOrder(1500)]
public sealed class CampusQA : MonoBehaviour {
    Walk walk;
    CharacterController cc;
    string dir;
    string Option(string key,string fallback){
        var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,key);return i<0?fallback:a[i+1];
    }
    void Log(string s){Debug.Log("VERIFY "+s);File.AppendAllText(Path.Combine(dir,"run.txt"),s+"\n");}
    void Place(Vector3 p){cc.enabled=false;transform.position=p+Vector3.up*.058f;cc.enabled=true;}
    IEnumerator TrailsTest(){
        Physics.SyncTransforms();
        int passed=0,tried=0,steps=0;
        Vector3[][] routes=Trails.Paths.Concat(AdminTrails.Paths).Concat(GroundTrails.Paths).ToArray();
        string[] labels=Trails.Names.Concat(AdminTrails.Names).Concat(GroundTrails.Names).ToArray();
        foreach(int j in Enumerable.Range(0,routes.Length))for(int backwards=0;backwards<=1;backwards++){
            var points=backwards==0?routes[j]:routes[j].Reverse().ToArray();
            string tag=(j<Trails.Paths.Length?"T"+j:j<Trails.Paths.Length+AdminTrails.Paths.Length?"A"+(j-Trails.Paths.Length):"G"+(j-Trails.Paths.Length-AdminTrails.Paths.Length))+(backwards==1?"-":"+");
            Place(points[0]);cc.Move(Vector3.down*.12f);
            tried++;
            float worst=0,vertical=0;Vector3 wanted=default,got=default;int moves=0;
            for(int k=1;k<points.Length;k++){
                var a=points[k-1];var b=points[k];
                int ticks=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(a,b)/.042f));
                var delta=(b-a)/ticks;delta.y=-.063f;
                for(int t=1;t<=ticks;t++){
                    var expected=Vector3.Lerp(a,b,(float)t/ticks);
                    cc.Move(delta);moves++;
                    var err=transform.position-expected;
                    vertical=Mathf.Max(vertical,Mathf.Abs(err.y));err.y=0;
                    if(err.magnitude>worst){worst=err.magnitude;wanted=expected;got=transform.position;}
                    if(worst>1.12f)break;
                }
                if(worst>1.12f)break;
            }
            bool ok=worst<.29f&&vertical<.38f;
            Log($"TRACK {tag} {labels[j]} {(ok?"PASS":"FAIL")} moves {moves} drift {worst:F3} elevation {vertical:F3} desired {wanted:F3} observed {got:F3}");
            steps+=moves;if(ok)passed++;
            if((tried%4)==0)yield return null;
        }
        var origins=new[]{new Vector3(132.6f,-.331f,-96.36f),new Vector3(138.25f,-.386f,-107.62f)};
        for(int j=0;j<2;j++){
            Place(origins[j]);for(int t=0;t<72;t++)cc.Move((j==0?Vector3.back:Vector3.right)*.045f-Vector3.up*.05f);
            Log($"FENCE {j} {((j==0?transform.position.z>-97.8f:transform.position.x<139.805f)?"PASS":"FAIL")} {transform.position:F3}");
        }
        foreach(var barrier in new[]{
            (new Vector3(-165.8f,-.403f,-232.66f),Vector3.right,"West"),
            (new Vector3(-165.8f,-.403f,-103.8f),Vector3.right,"WestNorth"),
            (new Vector3(-116.57f,-.463f,-291.34f),Vector3.forward,"SouthWest"),
            (new Vector3(68.5f,-.463f,-291.4f),Vector3.forward,"SouthEast"),
            (new Vector3(-53.55f,-.477f,68.95f),Vector3.forward,"River")
        }){
            Place(barrier.Item1);
            for(int k=0;k<120;k++)cc.Move(barrier.Item2*.044f-Vector3.up*.054f);
            float progress=Vector3.Dot(transform.position-barrier.Item1,barrier.Item2);
            Log($"WALL176 {barrier.Item3} {(progress>.83f&&progress<2.45f&&cc.isGrounded?"PASS":"FAIL")} {progress:F3} pos={transform.position:F3}");
        }
        bool wall=Physics.Raycast(new Vector3(12.31f,1.7f,-3.91f),Vector3.forward,2.4f);
        Log($"A1 {(!wall?"PASS":"FAIL")} centre should be open, wall={wall}");
        Log($"TRAILS {passed}/{tried} STEPS {steps}");
        foreach(int j in Enumerable.Range(0,walk.Locations.Length)){
            walk.JumpTo(j);var p=transform.position;
            for(int k=0;k<24;k++) cc.Move(Vector3.down*.056f);
            float dy=transform.position.y-p.y;
            float drift=Vector2.Distance(new Vector2(transform.position.x,transform.position.z),new Vector2(p.x,p.z));
            Log($"SPAWN {j} {walk.Locations[j]} {(cc.isGrounded&&Mathf.Abs(dy)<.41&&drift<.075f?"PASS":"FAIL")} dy={dy:F3} floor={transform.position.y:F3} drift={drift:F3} pos={transform.position:F3}");
        }
    }
    RenderTexture surface;
    Texture2D sync;
    bool captureActive;
    void LateUpdate(){
        if(!captureActive)return;
        int samples=Mathf.Max(1,QualitySettings.antiAliasing);
        if(surface.antiAliasing!=samples){
            walk.eye.targetTexture=null;surface.Release();surface.antiAliasing=samples;surface.Create();walk.eye.targetTexture=surface;
        }
        walk.eye.Render();
        var previous=RenderTexture.active;
        RenderTexture.active=surface;
        sync.ReadPixels(new Rect(0,0,1,1),0,0,false);
        RenderTexture.active=previous;
    }
    void Shot(string name){
        var previous=RenderTexture.active;
        RenderTexture.active=surface;
        Texture2D img=new Texture2D(surface.width,surface.height,TextureFormat.RGB24,false);
        img.ReadPixels(new Rect(0,0,surface.width,surface.height),0,0);img.Apply();
        bool png=Walk.HasArg("-lossless") || CaptureMode(name)>=3;
        File.WriteAllBytes(Path.Combine(dir,name+(png?".png":".jpg")),png?img.EncodeToPNG():img.EncodeToJPG(96));
        Destroy(img);RenderTexture.active=previous;
    }
    void ResetView(int index){
        walk.JumpTo(index);
        for(int j=0;j<8;j++)cc.Move(Vector3.down*.044f);
        walk.eye.transform.localPosition=Vector3.up*1.613f;
        foreach(var c in FindObjectsOfType<CanvasGroup>())if(c.gameObject.name!="Panel")c.alpha=0;
    }
    IEnumerator Movie(){
        foreach(var canv in FindObjectsOfType<Canvas>())canv.enabled=false;
        Time.captureFramerate=30;walk.SetQuality(2);
        if(walk.Sunset)walk.ToggleSun();
        var bird=FindObjectsOfType<Swan>().First(s=>s.name=="黑天鹅 1").transform;
        bool proof=Walk.HasArg("-proof");
        var clips=new (int frames,float lens,Vector3 from,Vector3 to,Vector3 target)[]{
            (66,43,new Vector3(48.7f,1.64f,-222.8f),new Vector3(45.3f,1.06f,-222.09f),new Vector3(55,6.48f,-162.3f)),
            (136,34,new Vector3(-.34f,.87f,-3.65f),new Vector3(-.85f,1.015f,-3.84f),new Vector3(-.11f,.31f,0)),
            (90,46,new Vector3(-149.4f,1.19f,-155.24f),new Vector3(-141f,1.58f,-155),new Vector3(0,4,-155)),
            (90,41,new Vector3(20.3f,3.11f,-30.94f),new Vector3(22.4f,5.74f,-31.76f),new Vector3(25.55f,6.23f,-40.7f)),
            (78,55,new Vector3(24.75f,5.08f,-48.035f),new Vector3(26.25f,5.62f,-48.316f),new Vector3(25.338f,5.818f,-38.36f)),
            (108,59,new Vector3(16.83f,9.20f,-8.43f),new Vector3(16.78f,9.20f,-1.08f),new Vector3(16.62f,9.44f,8.12f)),
            (75,27,new Vector3(14.17f,17.13f,-4.72f),new Vector3(13.88f,17.16f,-4.7f),new Vector3(12.91f,17.559f,-2.435f)),
            (79,24,new Vector3(44.347f,17.15f,4.74f),new Vector3(44.03f,17.145f,4.653f),new Vector3(42.889f,17.664f,2.51f)),
            (73,43,new Vector3(-6.76f,1.121f,-198.31f),new Vector3(-6.72f,1.28f,-194.74f),new Vector3(-1.51f,2.83f,-177.66f)),
            (75,31,new Vector3(-6.21f,.717f,-188.22f),new Vector3(-5.73f,.791f,-186.85f),new Vector3(-.427f,.41f,-179.06f)),
            (96,49,new Vector3(43.83f,18.59f,46.7f),new Vector3(45.048f,18.72f,46.7f),new Vector3(50.48f,18.5f,43.3f)),
            (96,53,new Vector3(174.614f,1.261f,15.41f),new Vector3(180.72f,1.47f,14.44f),new Vector3(202.86f,1.51f,7.41f)),
            (107,36,new Vector3(153.47f,33.294f,-73.21f),new Vector3(145.164f,27.51f,-85.882f),new Vector3(126.84f,2.172f,-107.5f)),
            (102,56,new Vector3(134.1f,1.21f,-125),new Vector3(134.1f,1.41f,-131.75f),new Vector3(134.1f,2.22f,-149)),
            (81,39,new Vector3(100.34f,1.284f,-158.3f),new Vector3(98.53f,1.395f,-158.21f),new Vector3(95.01f,1.69f,-154.51f)),
            (90,44,new Vector3(34.82f,1.58f,-215.37f),new Vector3(38.8f,1.39f,-215.55f),new Vector3(42.5f,3.48f,-228.1f)),
            (78,24,new Vector3(44.88f,2.537f,-222.57f),new Vector3(43.79f,2.49f,-222.81f),new Vector3(42.467f,4.191f,-226.94f)),
            (117,44,new Vector3(44.89f,1.112f,-221.78f),new Vector3(50.119f,1.841f,-217.276f),new Vector3(64.94f,5.576f,-178.5f))
        };
        int index=0;
        var eof=new WaitForEndOfFrame();
        for(int cut=0;cut<clips.Length;cut++){
            var cl=walk.Climate;
            int[] seasons={0,0,0,1,1,1,1,1,1,1,1,2,2,2,2,2,3,3};
            int[] skies={2,0,0,1,3,3,0,0,3,0,1,0,0,3,0,0,0,4};
            float[] hours={7.1f,8,9.5f,12,13,14,14,15,15,15,16,19.5f,12,15,16.15f,16.83f,20,13};
            cl.SetSeason(seasons[cut]);cl.SetWeather(skies[cut]);cl.SetTime(hours[cut]);
            var c=clips[cut];walk.eye.fieldOfView=c.lens;
            Log($"CUT {cut} {index}");
            for(int i=0;i<c.frames;i++){
                float u=(float)i/(c.frames-1);
                float f=Mathf.Lerp(u,Mathf.SmoothStep(0,1,u),.44f);
                var root=cut==1?bird.position:Vector3.zero;
                walk.eye.transform.position=root+Vector3.Lerp(c.from,c.to,f);
                walk.eye.transform.LookAt(root+c.target);
                yield return eof;
                if(!proof||i==0||i==c.frames/2||i==c.frames-1)Shot($"f{index:D5}");
                index++;
            }
        }
        Log($"END {index}");
    }

    [Serializable] public class Plate {public string name;public Vector3 at,dir;public int weather,season,tier;public float time,fov,focus,travel,advance,roll;}
    [Serializable] public class Plan {public Plate[] views;}
    // Only the explicit -campusQA -plan path sets these shader checks.
    // Channel views skip colour grading and film effects, then save losslessly.
    static readonly string[] captureModes = {
        "Gray", "Static", "Albedo", "Rough", "Normal", "Contact", "Glass", "Checker", "FlatN", "FlatR",
        "GrayAll", "RakeL", "RakeR"
    };
    static int CaptureMode(string name){
        for(int i=0;i<captureModes.Length;i++)
            if(name.EndsWith(captureModes[i],StringComparison.Ordinal))return i+1;
        return 0;
    }
    IEnumerator ShootPlan(string file){
        foreach(var u in FindObjectsOfType<Canvas>())u.enabled=false;
        var wait=new WaitForEndOfFrame();
        var plan=JsonUtility.FromJson<Plan>(File.ReadAllText(file));
        var cover=GetComponent<Meadow>();
        bool film=Walk.HasArg("-glide");
        int count=0;
        if(film) Time.captureFramerate=30;
        foreach(var v in plan.views){
            if(!System.Text.RegularExpressions.Regex.IsMatch(v.name,@"^[a-zA-Z0-9_-]+$"))throw new InvalidDataException("Bad view name");
            walk.SetQuality(v.tier);walk.Climate.SetAuto(false);
            walk.Climate.SetSeason(v.season);walk.Climate.SetTime(v.time);walk.Climate.SetWeather(v.weather);
            walk.eye.fieldOfView=v.fov;
            walk.SetSightline(v.at.y);
            int mode=CaptureMode(v.name);
            Shader.SetGlobalFloat("_LMTest17",mode);
            walk.eye.GetComponent<Lens>().ChannelPreview=(mode>=3 && mode<=8) || (mode>=11 && mode<=13);
            Log("LENS17 "+v.name+" "+walk.eye.nearClipPlane+" "+walk.eye.farClipPlane+" HDR="+walk.eye.allowHDR+" AA="+QualitySettings.antiAliasing+" Scale="+ScalableBufferManager.widthScaleFactor+" FOV="+v.fov+" Sun="+walk.key.intensity);
            walk.eye.transform.position=v.at;walk.eye.transform.forward=v.dir.normalized;
            if (v.roll != 0) walk.eye.transform.localRotation *= Quaternion.AngleAxis(v.roll,Vector3.forward);
            if(film){
                var eye=walk.eye.transform;
                var start=eye.position;
                float focus=v.focus>0?v.focus:5.7f;
                float drift=v.focus>0?v.travel:.64f;
                float dolly=v.focus>0?v.advance:.36f;
                var center=start+eye.forward*focus;
                var dir=(count%2==0?1f:-1f)*eye.right;
                var front=eye.forward;
                for(int j=0;j<90;j++){
                    float t=Mathf.Lerp(j/89f,Mathf.SmoothStep(0,1,j/89f),.48f);
                    eye.position=start+dir*((t-.5f)*drift)+front*(t*dolly-(v.focus>0?dolly*.5f:.08f));
                    eye.LookAt(center);
                    if(v.roll != 0) eye.localRotation *= Quaternion.AngleAxis(v.roll,Vector3.forward);
                    if(j==0)for(int k=0;k<10;k++)yield return wait;
                    yield return wait;
                    if(!Walk.HasArg("-proof")||j==0||j==45||j==89)Shot($"f{count*90+j:D5}");
                }
                count++;
            }else{
                for(int j=0;j<9;j++)yield return wait;
                Shot(v.name);
            }
            Log($"PLAN {v.name} Q{v.tier} grass={cover.Visible} tris={cover.TriangleCount} draws={cover.Batches}");
        }
        Shader.SetGlobalFloat("_LMTest17",0);
        walk.eye.GetComponent<Lens>().ChannelPreview=false;
        Log("PLAN DONE");
    }
    IEnumerator BoardsAndClocks(){
        var wait=new WaitForEndOfFrame();
        walk.SetQuality(2);walk.Climate.SetTime(15+47/60f);walk.Climate.SetAuto(false);
        var clocks=GetComponent<RoomClocks>();var boards=GetComponent<RoomBoards>();
        bool a=boards&&boards.Count==87,b=clocks&&clocks.Count==87;
        ResetView(6);
        for(int j=0;j<4;++j)yield return wait;
        Shot("A510-open");
        bool east=boards.TrySlide(walk.eye);
        int roomA=boards.LastRoom;
        yield return new WaitForSecondsRealtime(.98f);yield return wait;
        east&=roomA>=0&&boards.ClosedFraction(roomA)>.99f&&Enumerable.Range(0,87).Count(k=>boards.ClosedFraction(k)>.01f)==1;
        Shot("A510-closed");
        east&=boards.TrySlide(walk.eye);
        yield return new WaitForSecondsRealtime(.98f);yield return wait;
        east&=roomA>=0&&roomA==boards.LastRoom&&Enumerable.Range(0,87).All(k=>boards.ClosedFraction(k)<.01f);
        Log($"EAST172 {(east?"PASS":"FAIL")} pair={roomA}");
        ResetView(8);
        for(int j=0;j<3;++j)yield return wait;
        b&=clocks.MinuteOfDay==947;
        Shot("board0");
        bool play=boards.TrySlide(walk.eye);
        int id=boards.LastRoom;
        yield return new WaitForSecondsRealtime(.98f);yield return wait;
        a&=play&&id>=0&&boards.ClosedFraction(id)>.99f&&Enumerable.Range(0,87).Count(k=>boards.ClosedFraction(k)>.01f)==1;
        Shot("board1");
        play=boards.TrySlide(walk.eye);
        yield return new WaitForSecondsRealtime(.98f);yield return wait;
        a&=play&&id==boards.LastRoom&&id>=0&&boards.ClosedFraction(id)<.01f;
        Log($"BOARDS {(a?"PASS":"FAIL")} count={boards.Count} pair={id}");
        foreach(int m in new[]{0,361,720,947,1189,1439}){
            walk.Climate.SetTime(m/60f);
            for(int j=0;j<4;++j)yield return wait;
            b&=clocks.MinuteOfDay==m;
            if(m==947||m==1189){
                walk.eye.fieldOfView=32;
                walk.eye.transform.position=new Vector3(49.98f,19.703f,43.383f);walk.eye.transform.forward=Vector3.right;
                yield return wait;yield return wait;Shot("front"+m);
                walk.eye.transform.position=new Vector3(46.34f,19.938f,43.673f);walk.eye.transform.forward=Vector3.left;
                yield return wait;yield return wait;Shot("rearWall"+m);
            }
        }
        Log($"CLOCKS {(b?"PASS":"FAIL")} {clocks.Count} front LED displays");
        walk.Climate.ResetDefaults();walk.JumpTo(0);
    }
    IEnumerator Start(){
        walk=GetComponent<Walk>();cc=GetComponent<CharacterController>();
        dir=Path.GetFullPath(Option("-captureTo","captures"));Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir,"run.txt"),"");
        Log($"GPU {SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsMemorySize}MB, {SystemInfo.graphicsDeviceType} {Screen.width}x{Screen.height} CPU {SystemInfo.processorType}");
        if(Walk.HasArg("-check17")){
            Checks17.Run(); ChecksArena17.Run(); Checks171.Run(); StairQA171.Run();
            var oldIndex=walk.Index;
            for(int gy=0;gy<2;gy++){
                walk.VisitGym();
                var gc=walk.GetComponent<CharacterController>(); var initialDrop=walk.transform.position;
                for(int s=0;s<12;s++) gc.Move(Vector3.down*.025f);
                bool ok=Vector2.Distance(new Vector2(walk.transform.position.x,walk.transform.position.z),new Vector2(initialDrop.x,initialDrop.z))<.04f && gc.isGrounded && Mathf.Abs(walk.transform.position.y-(gy==0?.15f:4.174f))<.1f;
                Log("F9 "+(gy+1)+"F "+(ok?"PASS ":"FAIL ")+walk.transform.position.ToString("F4"));
            }
            walk.JumpTo(oldIndex);
        }
        bool uhd=Walk.HasArg("-uhd") && Walk.HasArg("-plan");
        int width=uhd?3840:Screen.width, height=uhd?2160:Screen.height;
        if(Walk.HasArg("-plan") && Walk.HasArg("-captureSize")){
            string[] size=Option("-captureSize","").Split('x');
            int limit=SystemInfo.maxTextureSize;
            if(size.Length!=2 || !int.TryParse(size[0],out width) || !int.TryParse(size[1],out height)
                || width<1 || height<1 || width>limit || height>limit)
                throw new ArgumentException("Use -captureSize WIDTHxHEIGHT, within the GPU texture limit.");
        }
        surface=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
        Log($"OUTPUT {surface.width}x{surface.height} camera={walk.eye.name} scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().path} linear={QualitySettings.activeColorSpace} builtin={UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline==null}");
        surface.Create();sync=new Texture2D(1,1,TextureFormat.RGB24,false);
        walk.eye.enabled=false;walk.eye.targetTexture=surface;
        foreach(var canv in FindObjectsOfType<Canvas>()){
            canv.renderMode=RenderMode.ScreenSpaceCamera;canv.worldCamera=walk.eye;canv.planeDistance=.17f;
        }
        captureActive=true;
        var wait=new WaitForEndOfFrame();
        for(int j=0;j<10;j++)yield return wait; if(Walk.HasArg("-tour")){yield return Movie();Application.Quit(0);yield break;}
        if(Walk.HasArg("-passage")){
            foreach(var canv in FindObjectsOfType<Canvas>())canv.enabled=false;
            Time.captureFramerate=30;walk.SetQuality(2);walk.Climate.SetAuto(false);
            walk.Climate.SetTime(14);walk.Climate.SetSeason(1);walk.Climate.SetWeather(0);
            var cam=walk.eye;cam.fieldOfView=60;
            Place(new Vector3(16.875f,7.60f,-9.352f));cc.Move(Vector3.down*.14f);
            cam.transform.localPosition=Vector3.up*1.613f;
            for(int k=-15;k<330;k++){
                float t=Mathf.Max(k,0)/30f;
                float step=Mathf.Max(0f,k-233)*.057f;
                var wanted=new Vector3(16.875f+step,7.6f,Mathf.Min(3.918f,-9.352f+t*1.711f));
                var delta=wanted-transform.position;delta.y=-.053f;cc.Move(delta);
                cam.transform.rotation=Quaternion.Euler(-1.7f,Mathf.SmoothStep(0,85,Mathf.InverseLerp(6.2f,8.91f,t)),0);
                yield return wait;
                if(k>=0){
                    if(!Walk.HasArg("-proof") || k%15==0 || k==329)Shot($"f{k:D5}");
                    if(k%15==0||k==329) Log($"WALK {k} eye={cam.transform.position:F3} delta={Vector3.Distance(wanted,transform.position):F3}");
                }
            }
            Log("PASSAGE DONE");Application.Quit(0);yield break;
        }
        if(Walk.HasArg("-plan")){yield return ShootPlan(Option("-plan",""));Application.Quit(0);yield break;}
        if(Walk.HasArg("-classWalk"))yield return ClassWalkAudit.Run(walk,Log);
        if(!Walk.HasArg("-benchOnly")){
            if(!Walk.HasArg("-noRoutes"))yield return TrailsTest();
            if(Walk.HasArg("-routesOnly")){Log("ROUTES DONE");Application.Quit(0);yield break;}
            walk.JumpTo(0);
            for(int j=0;j<12;j++)yield return wait;
            Shot("intro");walk.Pause(true);
            for(int j=0;j<36||j<180&&Time.unscaledDeltaTime<.004f;j++)yield return wait;
            yield return new WaitForSecondsRealtime(.4f);yield return wait;
            Shot("guide");
            void Click(string target){GameObject.Find(target).GetComponent<Button>().onClick.Invoke();}
            bool ok=true;var initial=walk.Sunset;
            var guide=GetComponent<Guide>();
            for(int page=1;page<guide.PageCount;page++){
                Click("NextPage");ok&=guide.PageIndex==page;
                yield return wait;Shot("guide"+(page+1));
            }
            Click("NextPage");ok&=guide.PageIndex==0;
            Click("Toggle0");ok&=walk.Sunset!=initial;Click("Toggle0");
            Click("Toggle1");ok&=walk.Flying;Click("Toggle1");
            Click("Quality0");ok&=walk.Quality==0;Click("Quality2");ok&=walk.Quality==2;
            Click("Quit");Click("Cancel");
            for(int k=0;k<walk.Locations.Length;k++){
                if(k>0&&k%Guide.PageSize==0)Click("NextPage");
                Click("Stop"+(k+1));ok&=!walk.Paused&&walk.Index==k;walk.Pause(true);
            }
            Click("Continue");ok&=!walk.Paused;Log("GUIDE "+(ok?"PASS":"FAIL"));
            var cl=walk.Climate;
            var pr=GetComponent<Precipitation>();
            walk.JumpTo(0);walk.Pause(true);
            Click("OpenClimate");
            bool verified=walk.Panel.Visible&&!walk.Paused;
            for(int n=0;n<5;n++){Click("Weather"+n);verified&=cl.Weather==n;}
            for(int n=0;n<4;n++){Click("Season"+n);verified&=cl.Season==n;}
            for(int n=0;n<4;n++){Click("Moment"+n);}
            verified&=cl.Hour==21;
            var field=GameObject.Find("ClimateInput").GetComponent<InputField>();
            field.text="time 15:40";Click("ClimateRun");
            verified&=Mathf.Abs(cl.Hour-15.666667f)<.0001f;
            field.text="weather snow";field.onSubmit.Invoke(field.text);verified&=cl.Weather==4;
            GameObject.Find("ClimateTime").GetComponent<Slider>().value=13.25f;
            GameObject.Find("ClimateRate").GetComponent<Slider>().value=15f;
            verified&=Mathf.Abs(cl.Hour-13.25f)<.001f&&cl.Rate==15;
            Click("ClimateAuto");verified&=cl.Auto;
            cl.SetTime(23.999f);
            yield return new WaitForSecondsRealtime(.28f);yield return wait;
            verified&=cl.Hour<1;Click("ClimateAuto");
            cl.SetTime(13.25f);
            yield return new WaitForSecondsRealtime(.28f);yield return wait;
            var eventSys=UnityEngine.EventSystems.EventSystem.current;
            int hits=0,totalButtons=0;
            foreach(var control in FindObjectsOfType<Selectable>()){
                if(!control.isActiveAndEnabled||control.GetComponentInParent<Canvas>().name!="LumingClimate")continue;
                totalButtons++;
                var rt=(RectTransform)control.transform;
                var ray=new UnityEngine.EventSystems.PointerEventData(eventSys);
                ray.position=RectTransformUtility.WorldToScreenPoint(walk.eye,rt.TransformPoint(rt.rect.center));
                var results=new List<UnityEngine.EventSystems.RaycastResult>();
                eventSys.RaycastAll(ray,results);
                if(results.Count>0&&results[0].gameObject.GetComponentInParent<Selectable>()==control)hits++;
                else Log("POINTER blocked "+control.name+" "+ray.position);
            }
            Log($"POINTER {hits}/{totalButtons}");verified&=hits==totalButtons&&hits>=24;

            Shot("console");
            Click("ClimateReset");verified&=cl.Hour==10&&cl.Season==1&&cl.Weather==0&&!cl.Auto;
            Click("ClimateClose");verified&=walk.Paused&&!walk.Panel.Visible;
            Click("Continue");walk.TogglePanel();
            cl.Execute("季节 秋");cl.Execute("天气 雨");cl.Execute("时间 17:30");
            cl.Execute("time 71:99");cl.Execute("weather pong");cl.Execute("speed -3");
            verified&=cl.Weather==3&&cl.Hour==17.5f&&cl.Season==2&&cl.Rate==2;
            yield return new WaitForSecondsRealtime(.3f);yield return wait;Shot("command");
            walk.TogglePanel();verified&=!walk.Paused&&!walk.Panel.Visible;
            Log("CLIMATE "+(verified?"PASS":"FAIL")+" panel, text input, parameters, clock, midnight, navigation");
            cl.ResetDefaults();
            foreach(var canv in FindObjectsOfType<Canvas>())canv.enabled=false;
            yield return BoardsAndClocks();
            walk.SetQuality(2);
            foreach(var v in new (string name,Vector3 cam,Vector3 target,int season,int weather,float hour,int roof)[]{
                ("spring",new Vector3(35,1.62f,-215.36f),new Vector3(42.5f,3.3f,-228.1f),0,0,8,0),
                ("summer",new Vector3(35,1.62f,-215.36f),new Vector3(42.5f,3.3f,-228.1f),1,0,12,0),
                ("autumn",new Vector3(35,1.62f,-215.36f),new Vector3(42.5f,3.3f,-228.1f),2,0,16.8f,0),
                ("winter",new Vector3(35,1.62f,-215.36f),new Vector3(42.5f,3.3f,-228.1f),3,4,10,0),
                ("quiet",new Vector3(35,1.62f,-215.36f),new Vector3(42.5f,3.3f,-228.1f),1,0,21,0),
                ("moon",new Vector3(24,2.1f,-191),new Vector3(71,5,-184),1,0,22,0),
                ("cloudy",new Vector3(-133,1.23f,-155),new Vector3(0,4,-155),1,1,13,0),
                ("mist",new Vector3(24,2.1f,-191),new Vector3(71,5,-184),0,2,6.5f,0),
                ("wet",new Vector3(-127,1.23f,-155),new Vector3(0,4,-155),1,3,13,0),
                ("covered",new Vector3(45.125f,18.64f,40.109f),new Vector3(50.48f,18.54f,43.31f),3,4,14,1),
                ("room",new Vector3(45.125f,18.64f,40.109f),new Vector3(50.48f,18.54f,43.31f),1,3,21,1),
                ("divide",new Vector3(174.614f,1.261f,15.412f),new Vector3(202.86f,1.01f,7.41f),2,0,20,0),
                ("split",new Vector3(134.1f,1.21f,-125),new Vector3(134.1f,2,-147),2,3,11,0),
                ("stair",new Vector3(25.4f,5.7f,-47.7f),new Vector3(25.6f,5.76f,-40.98f),2,3,11,1),
                ("roof",new Vector3(134.089f,24.373f,-117.505f),new Vector3(132.006f,14.875f,-119.84f),1,0,11,0),
                ("garden",new Vector3(-6.762f,1.278f,-198.316f),new Vector3(-4.278f,2.03f,-188.659f),0,0,9,0),
                ("yard",new Vector3(153.47f,33.294f,-73.21f),new Vector3(148.409f,27.326f,-79.437f),1,0,10,0)
            }){
                cl.SetSeason(v.season);cl.SetTime(v.hour);cl.SetWeather(v.weather);
                walk.eye.fieldOfView=v.name=="yard"?39.5f:v.name=="roof"?42.56f:60;
                walk.eye.transform.position=v.cam;walk.eye.transform.LookAt(v.target);
                for(int j=0;j<9;j++)yield return wait;
                bool valid=(v.weather>=3)==(pr.ParticleCount>0)&&(v.weather<3||pr.Sheltered==(v.roof==1));
                Log($"ENV {v.name} {(valid?"PASS":"FAIL")} night {cl.Night:F2} particles {pr.ParticleCount} cover {pr.Sheltered}");
                Shot("wx_"+v.name);
            }
            cl.ResetDefaults();

            for(int j=0;j<walk.Locations.Length;j++){
                ResetView(j);
                for(int b=0;b<7;b++)yield return wait;
                Shot($"place{j:D2}");
                var cover=GetComponent<Meadow>();
                Log($"PLACE {j} {walk.Locations[j]} grass={cover.Visible} tris={cover.TriangleCount} draws={cover.Batches}");
            }
            walk.ToggleSun();ResetView(0);
            for(int j=0;j<6;j++)yield return wait;
            Shot("dusk");walk.ToggleSun();
            foreach(var p in new (string,Vector3,Vector3)[]{
                ("shoreside",new Vector3(30.85f,.413f,-194.76f),new Vector3(30.1f,.09f,-191f)),
                ("approach",new Vector3(33.82f,1.48f,-215.54f),new Vector3(42.5f,3.31f,-228.1f)),
                ("lake",new Vector3(47.6f,1.584f,-223.62f),new Vector3(54.3f,6.48f,-162.3f)),
                ("class",new Vector3(45.125f,18.64f,40.109f),new Vector3(50.48f,18.54f,43.31f)),
                ("overlook",new Vector3(-78,55,-97),new Vector3(-2,5,18)),
                ("hall",new Vector3(15.824f,1.61f,-3.88f),new Vector3(8.35f,1.57f,-2.16f))}){
                walk.eye.transform.position=p.Item2;walk.eye.transform.LookAt(p.Item3);
                for(int j=0;j<7;j++)yield return wait;
                Shot(p.Item1);
            }
            ResetView(12);
            for(int j=0;j<7;j++)yield return wait;
            Shot("foyer");
        }
        foreach(var canv in FindObjectsOfType<Canvas>())canv.enabled=false;
        walk.Climate.SetWeather(int.Parse(Option("-weather","0")));
        walk.Climate.SetTime(int.Parse(Option("-hour","10")));
        walk.Climate.SetSeason(int.Parse(Option("-season","1")));
        // Keep textures resident for every measurement. Only disable the drawing stage under test.
        if(Walk.HasArg("-benchOnly") && Walk.HasArg("-isolate")){
            string isolate=Option("-isolate","full");
            switch(isolate){
                case "sprigs": foreach(var hedge in FindObjectsOfType<Boxwood>())hedge.enabled=false;break;
                case "probes": Shader.SetGlobalFloat("_LMGlassReady",0); break;
                case "contact": Shader.SetGlobalFloat("_LMEdgesReady",0); break;
                case "full": break;
                default: throw new ArgumentException("isolate");
            }
            Log("ISOLATE "+isolate);
        }
        foreach(char digit in Option("-tiers","012")){
            int tier=digit-'0';
            walk.SetQuality(tier);
            foreach(int j in Option("-sites","0,2,5,8,9,11,15,17,21,25,30,32").Split(',').Select(x=>int.Parse(x))){
                ResetView(j);
                for(int tick=0;tick<15;tick++)yield return wait;
                double last=Time.realtimeSinceStartupAsDouble;
                List<float> ms=new List<float>();
                var ft=new FrameTiming[1];var cpu=new List<double>();var gpu=new List<double>();
                var mem=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576.0;
                int frames=int.Parse(Option("-frames","100"));
                for(int tick=0;tick<frames;tick++){
                    transform.Rotate(0,30f/frames,0);
                    FrameTimingManager.CaptureFrameTimings();
                    if(tick>7 && FrameTimingManager.GetLatestTimings(1,ft)>0){
                         if(ft[0].cpuFrameTime>0)cpu.Add(ft[0].cpuFrameTime);
                         if(ft[0].gpuFrameTime>0)gpu.Add(ft[0].gpuFrameTime);
                    }
                    yield return wait;
                    double time=Time.realtimeSinceStartupAsDouble;ms.Add((float)((time-last)*1000));last=time;
                }
                ms.Sort();
                Log($"COST {tier} {j} {(cpu.Count>0?cpu.Average():-1):F3} {(gpu.Count>0?gpu.Average():-1):F3} {mem:F1} {cpu.Count} {gpu.Count}");
                Log($"FRAME {tier} {j} {1000/ms.Average():F2} {ms[(int)(ms.Count*.95f)]:F2} {ms.Max():F2}");
            }
        }
        if(!Walk.HasArg("-benchOnly")&&!Walk.HasArg("-short")){
            ResetView(0);
            var birds=FindObjectsOfType<Swan>();
            float duration=0;Time.timeScale=2;
            while(duration<90&&birds.Any(b=>b.Transitions<2)){
                yield return wait;duration+=Time.deltaTime;
            }
            Time.timeScale=1;
            Log("FLOCK "+(birds.Length==6&&birds.All(v=>v.Transitions>=2)?"PASS":"FAIL")+" "+duration.ToString("F2"));
            Log("SWANS "+string.Join(" / ",birds.Select(s=>s.name+" "+s.Transitions+" "+s.transform.position.ToString("F2"))));
        }
        Log("DONE");Application.Quit(0);
    }
}
#endif



