using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

[RequireComponent(typeof(CharacterController))]
public sealed class Walk : MonoBehaviour {
    public Material groundCover;
    public Camera eye;
    public Light key;
    public Texture azure, evening, afterglow;
    public AudioClip breeze, splash, steps;
    public readonly string[] Locations={"鹿鸣湖畔","宣德亭","西校门","行政楼","图文中心","A 楼三号梯","高一一班","高二一班","高三一班","羽毛球馆","篮球场与跑道","公寓与食堂","A 楼架空厅","B 楼西梯","二层弧廊","阶梯教室","灰桌教室","教师办公室","主楼二层平台","玻璃梯厅","北侧外梯","实验楼","实验室","图书馆阅读区","南门题石","南园草坪","镜池与广场","紫藤长廊","湖东栈桥","钟楼天桥","艺术中心","宿舍 D 楼","两馆小径","羽馆东侧","看台上平台","田径场","大平台四跨","大数据中心","平台玻璃隔断","校史馆门前","行政楼东梯","东梯首层","连廊玻璃门","学生自我管理发展中心","露天连廊","A 楼教师办公室","B 楼西梯转角","B 楼西梯半层"};
    public int Index {get;private set;}
    public int Quality {get;private set;}
    public CampusClimate Climate {get;private set;}
    public ClimatePanel Panel {get;private set;}
    public bool Sunset => Climate && (Climate.Hour>=(Climate.Season==1?17:Climate.Season==3?15:16) || Climate.Hour<7);
    bool fromGuide;
    public void TogglePanel(){
        if(Panel.Visible){
            Panel.Show(false);Climate.Save();Pause(fromGuide);return;
        }
        fromGuide=Paused;Pause(false);Panel.Show(true);
        move=Vector3.zero;
        if(!Automated){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
    }
    public bool Flying {get;private set;}
    public bool Muted {get;private set;}
    public bool Paused {get;private set;}
    public static readonly Vector3[] Spawn={
        new Vector3(24.062f,0.568f,-191.21f), // 鹿鸣湖畔
        new Vector3(42.5f,-0.105f,-236.68f), // 宣德亭
        new Vector3(-149.35f,-0.403f,-155.24f), // 西校门
        new Vector3(-2.568f,-0.424f,-93.541f), // 行政楼
        new Vector3(49.569f,-0.404f,-77.128f), // 图文中心
        new Vector3(16.875f,7.6f,-9.35f), // A 楼三号梯
        new Vector3(42.132f,15.194f,1.346f), // 高一一班
        new Vector3(51.449f,9.502f,40.429f), // 高二一班
        new Vector3(45.125f,17.094f,40.109f), // 高三一班
        new Vector3(85.363f,-0.418f,-106.21f), // 羽毛球馆
        new Vector3(125.946f,-0.334f,-95.993f), // 篮球场与跑道
        new Vector3(184.866f,-0.407f,12.217f), // 公寓与食堂
        new Vector3(-19.869f,-0.014f,0.919f), // A 楼架空厅
        new Vector3(-62.692f,5.667f,38.035f), // B 楼西梯
        new Vector3(-100.346f,5.7f,9.07f), // 二层弧廊
        new Vector3(-105.263f,5.7f,11.548f), // 阶梯教室
        new Vector3(-8.523f,7.594f,-1.663f), // 灰桌教室
        new Vector3(14.3669f,17.094f,43.660f), // 教师办公室
        new Vector3(-13.042f,3.8f,-65.111f), // 主楼二层平台
        new Vector3(23.48f,-0.41f,-31.18f), // 玻璃梯厅
        new Vector3(12.492f,-0.406f,-31.373f), // 北侧外梯
        new Vector3(-90.786f,5.672f,-45.35f), // 实验楼
        new Vector3(-102.667f,9.472f,-85.385f), // 实验室
        new Vector3(48.536f,-0.404f,-65.075f), // 图书馆阅读区
        new Vector3(-0.636f,-0.42f,-267.961f), // 南门题石
        new Vector3(63.162f,-0.238f,-246.672f), // 南园草坪
        new Vector3(-0.061f,-0.424f,-129.834f), // 镜池与广场
        new Vector3(107.11f,-0.295f,20.07f), // 紫藤长廊
        new Vector3(57.416f,-0.119f,-231.466f), // 湖东栈桥
        new Vector3(68.945f,4.204f,-143.448f), // 钟楼天桥
        new Vector3(-96.475f,3.042f,-202.429f), // 艺术中心
        new Vector3(257.42f,-0.423f,-48.18f), // 宿舍 D 楼
        new Vector3(132.277f,-0.386f,-105.129f), // 两馆小径
        new Vector3(131.659f,-0.398f,-145.354f), // 羽馆东侧
        new Vector3(131.72f,4.176f,-131.56f), // 看台上平台
        new Vector3(178.385f,-0.387f,-163.39f), // 田径场
        new Vector3(-1.15f,3.804f,-59.56f), // 大平台四跨
        new Vector3(-13.14f,3.804f,-48.73f), // 大数据中心
        new Vector3(12.96f,3.804f,-50.04f), // 平台玻璃隔断
        new Vector3(25.66f,3.804f,-46.47f), // 校史馆门前
        new Vector3(25.674f,3.804f,-49.82f), // 行政楼东梯
        new Vector3(25.69f,-0.403f,-49.46f), // 东梯首层
        new Vector3(17.32f,3.804f,-47.97f), // 连廊玻璃门
        new Vector3(16.65f,3.804f,-42.18f), // 学生自我管理发展中心
        new Vector3(17.79f,7.6f,-21.25f), // 露天连廊
        new Vector3(14.22f,15.194f,-1.7f), // A 楼教师办公室
        new Vector3(-58.206f,5.7f,42.97675f), // B 楼西梯转角
        new Vector3(-62.634f,7.6f,45.95925f), // B 楼西梯半层
    };
    static readonly float[] Yaws={80f,0f,89f,357.944f,23.655f,0f,110.45f,303.367f,54.512f,135f,171f,86.463f,85.561f,79.655f,292.965f,289.825f,53.716f,270.09f,75.671f,168f,182.254f,266.399f,290.21f,6.487f,2.093f,252.977f,0.002f,95.956f,286.712f,222.549f,180f,138.428f,179.01f,164.864f,0f,232.02f,12.9f,-76.5f,52.1f,90f,0f,-0.2f,0.8f,62.6f,-178.8f,-51.8f,-90f,90f};
    static readonly float[] Pitch={8f,-14f,-3f,-16.614f,0.04f,0f,1.033f,1.959f,1.657f,-6f,-3f,0.432f,0.401f,-0.302f,2.981f,0.557f,1.304f,4.0f,0.779f,-16f,-2.693f,0.219f,4.11f,0.64f,1.194f,1.681f,2.861f,9.279f,-0.268f,-1.487f,-1.51f,-13.46f,-3.014f,-13.665f,26f,-6f,-0.7f,-2.8f,-0.9f,-2.6f,-3.8f,-3.2f,-0.1f,-5.3f,-1.7f,6.7f,-5.7f,-6.0f};
    CharacterController cc;
    Guide guide;
    Text meter;
    AudioSource wind,lake,step;
    Vector3 move;
    float yaw,pitch,fall,zoom=60,stepCycle,bob,level,frameTime;
    int frameIndex;
    public bool Automated {get;private set;}
    public static bool HasArg(string key){return Array.IndexOf(Environment.GetCommandLineArgs(),key)>=0;}
    AudioSource NewSource(AudioClip clip,bool loop){
        var source=gameObject.AddComponent<AudioSource>();
        source.clip=clip;source.loop=loop;source.spatialBlend=0;source.playOnAwake=false;
        if(loop) source.Play();
        return source;
    }
    void Start(){
        #if CAMPUS_QA
        Automated=HasArg("-campusQA");
#endif
        if(HasArg("-verifyStartup"))Automated=true;
        cc=GetComponent<CharacterController>();
        wind=NewSource(breeze,true);lake=NewSource(splash,true);step=NewSource(steps,false);
        Application.runInBackground=true;
        QualitySettings.vSyncCount=0;Application.targetFrameRate=Automated?-1:90;
        bool integrated=SystemInfo.graphicsDeviceName.ToLower().Contains("intel")||SystemInfo.graphicsMemorySize<2400;
        int auto=integrated?0:SystemInfo.graphicsDeviceName.Contains("1060")?1:SystemInfo.graphicsMemorySize>=6000?2:1;
        Shader.SetGlobalTexture("_Azure",azure);Shader.SetGlobalTexture("_Evening",evening);Shader.SetGlobalTexture("_AfterSky",afterglow);
        SetQuality(Automated?1:PlayerPrefs.GetInt("quality",auto));
        gameObject.AddComponent<Daylight>();
        gameObject.AddComponent<SurfaceMaps>();
        Climate=gameObject.AddComponent<CampusClimate>();Climate.Setup(this);
        gameObject.AddComponent<RoomClocks>();
        gameObject.AddComponent<Meadow>().Bind(this,groundCover);
        Muted=PlayerPrefs.GetInt("quiet",0)==1;AudioListener.volume=Muted?0:.72f;
        guide=gameObject.AddComponent<Guide>();guide.Setup(this);
        Panel=gameObject.AddComponent<ClimatePanel>();Panel.Setup(this,Climate);
        gameObject.AddComponent<Precipitation>().Setup(this,Climate);
        MakeMeter();JumpTo(0);Pause(false);
        if(HasArg("-verifyStartup")){AudioListener.volume=0;StartCoroutine(VerifyStartup());}
        #if CAMPUS_QA
        if(Automated)gameObject.AddComponent<CampusQA>();
#endif
    }
    System.Collections.IEnumerator VerifyStartup(){
        var frame=new WaitForEndOfFrame();
        foreach(int j in new[]{0,6,8,15,19,22,23,25,32}){
            JumpTo(j);
            for(int t=0;t<14;t++){cc.Move(Vector3.down*.025f);yield return frame;}
            bool ready=cc.isGrounded&&eye.isActiveAndEnabled&&GetComponent<RoomBoards>().Count==87&&GetComponent<RoomClocks>().Count==87&&GetComponent<Meadow>().Total>0;
            Debug.Log($"LUMING START {j} {ready} LED={GetComponent<RoomClocks>().Count} FLOCK={FindObjectsOfType<Swan>().Length}");
            if(!ready){Application.Quit(2);yield break;}
        }
        Debug.Log("LUMING START OK");
        Application.Quit(0);
    }
    public void JumpTo(int where){
        Index=Mathf.Clamp(where,0,Spawn.Length-1);
        Flying=false;cc.enabled=false; transform.position=Spawn[Index]+Vector3.up*.096f;cc.enabled=true;
        yaw=Yaws[Index];pitch=Pitch[Index];
        zoom=eye.fieldOfView=60;fall=-1;move=Vector3.zero;stepCycle=bob=0;level=transform.position.y;
        Look();guide.Arrive();
    }
    float groundRange, lastRange;
    readonly float[] aerialCuts=new float[32];
    // At flight altitude a fixed spherical cut can exclude the entire ground,
    // including the paths and roofs directly under the eye. Retain the ground
    // settings for walking and all interiors. Extend structural layers together.
    public void SetSightline(float height){
        float rise=Mathf.Clamp(height-36f,0f,1250f);
        float blend=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(36f,118f,height));
        float climb=Mathf.Lerp(Mathf.Max(0f,height-.30f*groundRange),rise*1.85f,blend);
        float reach=groundRange+1.18f*climb;
        if(Mathf.Abs(reach-lastRange)<.25f && !(reach==groundRange && reach!=lastRange))return;
        float mid=Quality==0?82:Quality==1?145:233;
        // Keep the centre of the aerial frame inside the shadow cascades.
        float baseDistance=Quality==0?24f:Quality==1?55f:107f;
        QualitySettings.shadowDistance=Mathf.Min(1170f,baseDistance+2.2f*rise);
        QualitySettings.shadowCascade4Split=Vector3.Lerp(new Vector3(.091f,.236f,.504f),new Vector3(.29f,.515f,.751f),blend);
        QualitySettings.shadowCascade2Split=Mathf.Lerp(.268f,.515f,blend);
        eye.farClipPlane=reach;
        aerialCuts[8]=aerialCuts[12]=aerialCuts[13]=reach;
        aerialCuts[9]=Mathf.Min(reach,mid+1.12f*climb);
        aerialCuts[11]=Mathf.Min(reach,(Quality==0?68:Quality==1?105:150)+1.13f*climb);
        eye.layerCullDistances=aerialCuts;
        Shader.SetGlobalFloat("_LMRange",reach);
        lastRange=reach;
    }
    void LateUpdate(){
        if(eye && groundRange>0f)SetSightline(eye.transform.position.y);
    }
    public void SetQuality(int tier){
        Quality=Mathf.Clamp(tier,0,2);
        if(!Automated)PlayerPrefs.SetInt("quality",Quality);
        groundRange=new[]{136f,226f,352f}[Quality];lastRange=0;
        var cut=aerialCuts;
        cut[10]=new[]{16,33,53}[Quality];
        cut[14]=new[]{30,51,78}[Quality];cut[15]=new[]{11,17,23}[Quality];
        cut[16]=new[]{42,76,118}[Quality];cut[17]=new[]{15,26,34}[Quality];
        cut[18]=new[]{18,32,53}[Quality];
        cut[19]=new[]{23,38,58}[Quality];
        cut[20]=new[]{6,11,15}[Quality];
        cut[21]=new[]{23,31,47}[Quality];
        eye.layerCullSpherical=true;
        SetSightline(eye.transform.position.y);
        QualitySettings.pixelLightCount=1;
        QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
        QualitySettings.shadows=Quality==0?ShadowQuality.HardOnly:ShadowQuality.All;
        QualitySettings.shadowCascades=Quality==0?0:(Quality==2?4:2);
        QualitySettings.shadowProjection=ShadowProjection.StableFit;
        eye.allowMSAA=Quality>0;QualitySettings.antiAliasing=new[]{0,2,8}[Quality];
        key.shadows=Quality==0?LightShadows.Hard:LightShadows.Soft;
        key.shadowCustomResolution=new[]{1024,2048,4096}[Quality];
        key.shadowBias=Quality==2?.09f:.076f;key.shadowNormalBias=.17f;
        eye.allowHDR=Quality>0;eye.depthTextureMode=Quality>0?DepthTextureMode.Depth:DepthTextureMode.None;
        Shader.SetGlobalFloat("_LMQuality",Quality);
        if(!Application.isEditor&&!Automated)ApplySize(Screen.fullScreen);
    }
    void ApplySize(bool full){
        int size=Mathf.Min(new[]{80,100,240}[Quality],Mathf.Max(1,(Display.main.systemWidth-(full?0:32))/16),Mathf.Max(1,(Display.main.systemHeight-(full?0:96))/9));
        Screen.SetResolution(size*16,size*9,full?FullScreenMode.FullScreenWindow:FullScreenMode.Windowed);
    }
    public void ToggleSun(){
        bool late=Sunset;
        Climate.SetAuto(false);
        Climate.SetTime(late?10:Climate.GoldenMinute/60f);
        Climate.Save();
    }
    public void ToggleMute(){Muted=!Muted;AudioListener.volume=Muted?0:.72f;if(!Automated)PlayerPrefs.SetInt("quiet",Muted?1:0);}
    public void ToggleFlight(){
        Flying=!Flying;cc.enabled=!Flying;fall=0;move=Vector3.zero;
        if(!Flying){
            if(Physics.Raycast(transform.position+Vector3.up*.5f,Vector3.down,out var hit,185)){
                cc.enabled=false;transform.position=hit.point+Vector3.up*.11f;cc.enabled=true;
            }else JumpTo(Index);
        }
        level=transform.position.y;
    }
    public void Pause(bool paused){
        Paused=paused;guide.Show(paused);
        Time.timeScale=paused?0:1;
        if(!Automated){Cursor.lockState=paused?CursorLockMode.None:CursorLockMode.Locked;Cursor.visible=paused;}
        AudioListener.pause=paused;
    }
    void Look(){
        transform.rotation=Quaternion.Euler(0,yaw,0);eye.transform.localRotation=Quaternion.Euler(pitch,0,0);
        eye.transform.localPosition=new Vector3(0,1.613f+level-transform.position.y+bob,0);
    }
    bool nextGymUpper;
    public void VisitGym(){
        bool upstairs=nextGymUpper;
        nextGymUpper=!upstairs;
        Flying=false;
        cc.enabled=false;
        transform.position=upstairs ? new Vector3(102.25f,4.270f,-174.30f) : new Vector3(109.18f,.246f,-177.60f);
        cc.enabled=true;
        yaw=upstairs ? 175.7f : 180f; pitch=upstairs ? -3f : 2f;
        zoom=eye.fieldOfView=65;fall=-1;move=Vector3.zero;stepCycle=bob=0;level=transform.position.y;
        Look();
    }
    void Update(){
        if(Automated)return;
        if(!Paused&&!Panel.Visible&&Input.GetKeyDown(KeyCode.F9)){VisitGym();return;}
        bool toggle=Input.GetKeyDown(KeyCode.F6)||Input.GetKeyDown(KeyCode.BackQuote);
        if(Panel.Visible){
            if(string.IsNullOrEmpty(Input.compositionString)&&(toggle||Input.GetKeyDown(KeyCode.Escape)))TogglePanel();
            return;
        }
        if(toggle){TogglePanel();return;}
        if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.Tab))Pause(!Paused);
        if(Input.GetKeyDown(KeyCode.F1))SetQuality(0);
        if(Input.GetKeyDown(KeyCode.F2))SetQuality(1);
        if(Input.GetKeyDown(KeyCode.F3))SetQuality(2);
        if(Input.GetKeyDown(KeyCode.F4)){
            if(!Paused)Pause(true);
            guide.NextPage();
        }
        if(!Paused&&Input.GetKeyDown(KeyCode.G))GetComponent<RoomBoards>().TrySlide(eye);
        if(Input.GetKeyDown(KeyCode.F8)){meter.enabled=!meter.enabled;meter.text="";frameTime=0;frameIndex=0;}
        if(Input.GetKeyDown(KeyCode.F11))ApplySize(!Screen.fullScreen);
        if(Input.GetKeyDown(KeyCode.T))ToggleSun();
        if(Input.GetKeyDown(KeyCode.F))ToggleFlight();
        if(Input.GetKeyDown(KeyCode.M))ToggleMute();
        if(Input.GetKeyDown(KeyCode.R)){JumpTo(Index);if(Paused)Pause(false);}
        if(meter.enabled)frameIndex++; if(meter.enabled && (frameTime+=Time.unscaledDeltaTime)>.4f){
            meter.text=$"{Mathf.RoundToInt(frameIndex/frameTime)} FPS    {Screen.width} × {Screen.height}";frameIndex=0;frameTime=0;
        }

        if(Paused)return;
        float dt=Mathf.Min(.055f,Time.deltaTime);
        zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*4.2f,22,78);
        eye.fieldOfView=Mathf.Lerp(eye.fieldOfView,zoom,1-Mathf.Exp(-14*dt));
        float sensitivity=1.76f*eye.fieldOfView/60;
        yaw+=Input.GetAxisRaw("Mouse X")*sensitivity;
        pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*sensitivity,-84,84);
        bool quick=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
        Vector3 dir=new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
        dir=Vector3.ClampMagnitude(dir,1);
        if(Flying){
            Vector3 wish=eye.transform.TransformDirection(dir)+Vector3.up*((Input.GetKey(KeyCode.E)?1:0)-(Input.GetKey(KeyCode.Q)?1:0));
            move=Vector3.Lerp(move,wish*(quick?29:7.7f),1-Mathf.Exp(-10*dt));
            transform.position+=move*dt;level=transform.position.y;bob=0;
        }else{
            move=Vector3.MoveTowards(move,transform.TransformDirection(dir)*(quick?5.63f:2.74f),dt*22);
            if(cc.isGrounded){fall=-2.7f;if(Input.GetButtonDown("Jump")){
                // One metre of freeboard at the reflecting pool. A swimmer can
                // climb back to either crosswalk without switching to free flight.
                var foot=transform.position;
                bool inPool=foot.y< -1.02f && Mathf.Abs(foot.x)<9.09f && Mathf.Abs(foot.z+108.765f)<9.09f;
                fall=inPool?7.3f:5.1f;
            }}
            fall=Mathf.Max(-29,fall-19.6f*dt);cc.Move((move+Vector3.up*fall)*dt);
            level=Mathf.Lerp(level,transform.position.y,1-Mathf.Exp(-17*dt));
            float speed=cc.velocity.magnitude;
            if(dir.sqrMagnitude>.15f&&cc.isGrounded&&speed>1){
                stepCycle+=dt*(quick?3.17f:2.03f);if(stepCycle>=1){stepCycle-=1;step.pitch=UnityEngine.Random.Range(.89f,1.08f);step.PlayOneShot(steps,quick?.39f:.255f);}
                bob=Mathf.Cos(stepCycle*Mathf.PI*2)*.012f;
            }else bob=Mathf.Lerp(bob,0,dt*10);
        }
        float near=Mathf.Clamp01(1-Vector2.Distance(new Vector2(transform.position.x,transform.position.z),new Vector2(46,-196))/53f);
        lake.volume=near*.52f;wind.volume=.36f;
        if(transform.position.y<-4||transform.position.y>230||transform.position.sqrMagnitude>640000)JumpTo(Index);
        Look();
    }
    void MakeMeter(){
        var canvas=new GameObject("Frame time",typeof(Canvas)).GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        meter=new GameObject("FPS",typeof(RectTransform),typeof(Text)).GetComponent<Text>();meter.transform.SetParent(canvas.transform,false);
        meter.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");meter.alignment=TextAnchor.MiddleRight;meter.fontSize=18;
        var rt=meter.rectTransform;rt.anchorMin=rt.anchorMax=rt.pivot=Vector2.one;rt.sizeDelta=new Vector2(260,40);rt.anchoredPosition=new Vector2(-20,-8);
        meter.gameObject.AddComponent<Shadow>();meter.raycastTarget=false;meter.enabled=false;
    }
    void OnDestroy(){Time.timeScale=1;AudioListener.pause=false;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
}


