using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// Owned by the main Lens. Only one plane may issue a reflection render in a frame.
// A captured view/projection pair belongs to its texture until the next update.
public sealed class WaterReflection : System.IDisposable
{
    const float Lake = -.322f, Pool = -1.424f, River = -.590f;
    const int WaterLayer = 12;
    const int MirrorMask = (1<<0)|(1<<8)|(1<<9)|(1<<13)|(1<<14);
    readonly Plane[] planes = new Plane[6];
    Camera mirror;
    RenderTexture image;
    Texture2D slopes, shore;
    Vector3 lastEye, lastDirection;
    Vector4 lastSun;
    float lastCloud, lastNight;
    int frame, captured;
    Matrix4x4 capture;
    bool busy;
    public int RenderCount { get; private set; }

    static float Level(int id) => id==1 ? Lake : id==2 ? Pool : River;

    // Reject even nearby water when it is behind us. Distances count from the
    // nearest bank, not the centre, particularly for the very long north river.
    void Consider(int id, float west, float east, float south, float north,
                  Vector3 eye, float range, ref float best, ref int choice)
    {
        float h=Level(id), dy=eye.y-h;
        if(dy<.04f || dy>range) return;
        float dx=eye.x-Mathf.Clamp(eye.x,west,east);
        float dz=eye.z-Mathf.Clamp(eye.z,south,north);
        float d2=dx*dx+dz*dz+.42f*dy*dy;
        if(d2>=range*range || d2>=best) return;
        var b=new Bounds(new Vector3((west+east)*.5f,h,(south+north)*.5f),
                         new Vector3(east-west,.08f,north-south));
        if(!GeometryUtility.TestPlanesAABB(planes,b)) return;
        best=d2;
        choice=id;
    }

    int SelectPlane(Camera eye, bool high)
    {
        Vector3 p=eye.transform.position;
        if(p.y>36 || (p.z> -75 && p.z<53)) return 0;
        GeometryUtility.CalculateFrustumPlanes(eye,planes);
        float best=float.MaxValue;
        int choice=0;
        // Campus.lum layer 4. The four basins are separated by a level cross.
        if(p.z< -110)
            Consider(1,29.16f,72.43f,-234.98f,-150.41f,p,high?35:25,ref best,ref choice);
        if(p.z< -76 && p.z> -147)
            Consider(2,-9.033f,9.033f,-117.798f,-99.732f,p,high?26:17,ref best,ref choice);
        if(p.z>53)
            Consider(3,-166,320,72.5f,83.5f,p,high?17:12,ref best,ref choice);
        return choice;
    }

    public void BeforeCull(Camera eye,int quality)
    {
        if(busy || !eye) return;
        if(!slopes) MakeMaps();
        Shader.SetGlobalFloat("_MirrorReady",0);
        if(quality<1)
        {
            captured=0;
            if(image) FreeTarget();
            return;
        }
        bool high=quality>=2;
        int id=SelectPlane(eye,high);
        if(id==0){captured=0;return;}
        int width=Mathf.Min(Screen.width,eye.scaledPixelWidth);
        int w=Mathf.Max(1,Mathf.Min(high?1280:512,width));
        int h=Mathf.Max(1,Mathf.Clamp(Mathf.RoundToInt(w/Mathf.Max(.5f,eye.aspect)),w/3,w*3/4));
        if(!mirror)
        {
            var go=new GameObject("水面 · 倒影"){hideFlags=HideFlags.HideAndDontSave};
            mirror=go.AddComponent<Camera>();
            mirror.enabled=false;
        }
        if(!image || !image.IsCreated() || image.width!=w || image.height!=h)
        {
            FreeTarget();
            var fmt=SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf)
                ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;
            image=new RenderTexture(w,h,16,fmt){
                name="校园 · 水面反射", filterMode=FilterMode.Bilinear,
                wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave
            };
            if(!image.Create()){FreeTarget();return;}
        }
        var p=eye.transform.position;
        var dir=eye.transform.forward;
        var sun=Shader.GetGlobalVector("_Solar");
        float cloud=Shader.GetGlobalFloat("_LMCloud"), night=Shader.GetGlobalFloat("_LMNight");
        // Big viewpoint jumps and the weather console need an immediate fresh view.
        // Small pans reproject the existing image instead of sliding it across the screen.
        if(captured!=id || Time.frameCount-frame>=(high?2:4) ||
            (p-lastEye).sqrMagnitude>.49f || Vector3.Dot(dir,lastDirection)<.958f ||
            (sun-lastSun).sqrMagnitude>.006f || Mathf.Abs(cloud-lastCloud)>.08f ||
            Mathf.Abs(night-lastNight)>.12f)
        {
            Capture(eye,p,Level(id));
            frame=Time.frameCount;captured=id;
            lastEye=p;lastDirection=dir;lastSun=sun;lastNight=night;lastCloud=cloud;
        }
        Shader.SetGlobalTexture("_LakeMirror",image);
        Shader.SetGlobalMatrix("_WaterCapture",capture);
        Shader.SetGlobalFloat("_WaterHeight",Level(id));
        Shader.SetGlobalFloat("_MirrorReady",1);
    }

    void Capture(Camera eye,Vector3 p,float level)
    {
        mirror.CopyFrom(eye);
        mirror.enabled=false;
        mirror.targetTexture=image;
        mirror.rect=new Rect(0,0,1,1);
        mirror.allowMSAA=false;
        mirror.allowHDR=image.format==RenderTextureFormat.ARGBHalf;
        mirror.depthTextureMode=DepthTextureMode.None;
        mirror.cullingMask=MirrorMask & eye.cullingMask;
        mirror.useOcclusionCulling=false;
        var flip=Matrix4x4.identity;
        flip.m11=-1;flip.m13=2*level;
        mirror.transform.SetPositionAndRotation(flip.MultiplyPoint3x4(p),
            Quaternion.LookRotation(flip.MultiplyVector(eye.transform.forward),
                                    flip.MultiplyVector(eye.transform.up)));
        var view=eye.worldToCameraMatrix*flip;
        mirror.worldToCameraMatrix=view;
        var point=view.MultiplyPoint3x4(new Vector3(0,level+.009f,0));
        var normal=view.MultiplyVector(Vector3.up).normalized;
        var clip=new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(point,normal));
        var projection=eye.CalculateObliqueMatrix(clip);
        mirror.projectionMatrix=projection;
        // The shader wants ordinary bottom-left viewport UV, hence the CPU projection.
        // The camera already handles the device-specific render-target flip.
        capture=projection*view;
        bool invert=GL.invertCulling;
        var shadows=QualitySettings.shadows;
        float grove=Shader.GetGlobalFloat("_GroveMirror");
        busy=true;
        try
        {
            QualitySettings.shadows=ShadowQuality.Disable;
            GL.invertCulling=!invert;
            Shader.SetGlobalFloat("_GroveMirror",1);
            mirror.Render();
            RenderCount++;
        }
        finally
        {
            Shader.SetGlobalFloat("_GroveMirror",grove);
            GL.invertCulling=invert;
            QualitySettings.shadows=shadows;
            busy=false;
        }
    }

    void FreeTarget()
    {
        captured=0;
        if(mirror) mirror.targetTexture=null;
        if(image)
        {
            Shader.SetGlobalTexture("_LakeMirror",Texture2D.blackTexture);
            image.Release();
            Object.Destroy(image);
            image=null;
        }
    }

    public void Dispose()
    {
        Shader.SetGlobalFloat("_MirrorReady",0);
        Shader.SetGlobalFloat("_WaterMapReady",0);
        Shader.SetGlobalTexture("_WaterSlope",Texture2D.grayTexture);
        Shader.SetGlobalTexture("_WaterBank",Texture2D.blackTexture);
        FreeTarget();
        if(mirror) Object.Destroy(mirror.gameObject);
        if(shore) Object.Destroy(shore);
        if(slopes) Object.Destroy(slopes);
    }

    // Fourier components on a periodic lattice. Linear, mip-filtered XY slopes
    // avoid aliasing and high-frequency trigonometry on the integrated-GPU path.
    static Texture2D BuildSlopes()
    {
        const int n=128;
        var pixels=new Color32[n*n];
        float[] sine=new float[n];
        for(int i=0;i<n;i++) sine[i]=Mathf.Sin(i*(Mathf.PI*2/n));
        for(int y=0;y<n;y++)
        for(int x=0;x<n;x++)
        {
            float a=sine[( 4*x+ 7*y+ 6)&127], b=sine[( 7*x- 4*y+46)&127];
            float c=sine[(11*x+ 3*y+30)&127], d=sine[(-3*x+13*y+81)&127];
            float e=sine[(-8*x+17*y+63)&127], f=sine[(19*x- 7*y+21)&127];
            float g=sine[(22*x+11*y+39)&127], j=sine[(10*x+23*y+94)&127];
            float sx=.14f*a+.20f*b+.19f*c-.06f*d-.064f*e+.11f*f+.08f*g+.04f*j;
            float sz=.245f*a-.114f*b+.052f*c+.26f*d+.136f*e-.04f*f+.04f*g+.092f*j;
            pixels[y*n+x]=new Color32((byte)(127.5f+127*sx+.5f),(byte)(127.5f+127*sz+.5f),
                (byte)(127.5f+44*a+33*c-27*d+17*f+.5f),(byte)(127.5f+51*e+42*g+30*j+.5f));
        }
        var tex=new Texture2D(n,n,TextureFormat.RGBA32,true,true){
            name="涟漪 · 水面斜率", hideFlags=HideFlags.HideAndDontSave,
            wrapMode=TextureWrapMode.Repeat, filterMode=FilterMode.Trilinear
        };
        tex.SetPixels32(pixels);tex.Apply(true,true);
        return tex;
    }

    // At 12.5 cm per texel the entire lake uses 264 KiB before mipmaps.
    // Record proximity to external edges only. Internal triangulation, the
    // boat ripple and the swans' moving wakes must never become fixed banks.
    const int W=384,H=704;
    const float Radius=2.25f;
    static void Edge(HashSet<ulong> edges,int a,int b)
    {
        ulong id=((ulong)(uint)Mathf.Min(a,b)<<32) | (uint)Mathf.Max(a,b);
        if(!edges.Add(id)) edges.Remove(id);
    }
    static void Mark(byte[] bytes,Vector3 start,Vector3 end)
    {
        float x0=start.x-27f, z0=start.z+237f;
        float dx=end.x-start.x,dz=end.z-start.z;
        float inv=1f/Mathf.Max(.000001f,dx*dx+dz*dz);
        int l=Mathf.Max(0,Mathf.FloorToInt(8*(x0+Mathf.Min(dx,0)-Radius)));
        int r=Mathf.Min(W-1,Mathf.CeilToInt(8*(x0+Mathf.Max(dx,0)+Radius)));
        int a=Mathf.Max(0,Mathf.FloorToInt(8*(z0+Mathf.Min(dz,0)-Radius)));
        int b=Mathf.Min(H-1,Mathf.CeilToInt(8*(z0+Mathf.Max(dz,0)+Radius)));
        for(int z=a;z<=b;z++)
        for(int x=l;x<=r;x++)
        {
            float u=(x+.5f)*.125f-x0,v=(z+.5f)*.125f-z0;
            float t=Mathf.Clamp01((u*dx+v*dz)*inv);
            u-=t*dx;v-=t*dz;
            float dd=u*u+v*v;
            if(dd>=Radius*Radius) continue;
            int i=z*W+x;
            byte shade=(byte)(255.5f-(255f/Radius)*Mathf.Sqrt(dd));
            if(shade>bytes[i]) bytes[i]=shade;
        }
    }

    static Texture2D BuildShore()
    {
        if(!SystemInfo.SupportsTextureFormat(TextureFormat.R8)) return null;
        foreach(var f in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
        {
            if(f.gameObject.layer!=WaterLayer) continue;
            Mesh mesh=f.sharedMesh;
            if(!mesh || !mesh.isReadable || mesh.vertexCount<16 || mesh.vertexCount>65535) continue;
            var vertices=mesh.vertices;
            var m=f.transform.localToWorldMatrix;
            for(int i=0;i<vertices.Length;i++) vertices[i]=m.MultiplyPoint3x4(vertices[i]);
            var indices=mesh.triangles;
            var edges=new HashSet<ulong>();
            for(int i=0;i<indices.Length;i+=3)
            {
                int a=indices[i],b=indices[i+1],c=indices[i+2];
                if(Mathf.Abs(vertices[a].y-Lake)>.0005f ||
                   Mathf.Abs(vertices[b].y-Lake)>.0005f ||
                   Mathf.Abs(vertices[c].y-Lake)>.0005f) continue;
                Edge(edges,a,b);Edge(edges,b,c);Edge(edges,c,a);
            }
            if(edges.Count<3) continue;
            byte[] pixels=new byte[W*H];
            foreach(ulong k in edges) Mark(pixels,vertices[(int)(k>>32)],vertices[(int)(k&0xffffffffUL)]);
            var tex=new Texture2D(W,H,TextureFormat.R8,true,true){
                name="鹿鸣湖 · 岸线", hideFlags=HideFlags.HideAndDontSave,
                wrapMode=TextureWrapMode.Clamp, filterMode=FilterMode.Bilinear
            };
            tex.SetPixelData(pixels,0);tex.Apply(true,true);
            return tex;
        }
        return null;
    }

    void MakeMaps()
    {
        slopes=BuildSlopes();
        shore=BuildShore();
        Shader.SetGlobalTexture("_WaterSlope",slopes);
        Shader.SetGlobalTexture("_WaterBank",shore?shore:Texture2D.blackTexture);
        Shader.SetGlobalFloat("_WaterMapReady",1);
    }
}
