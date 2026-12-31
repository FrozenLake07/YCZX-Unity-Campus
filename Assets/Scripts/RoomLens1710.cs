using System;
using UnityEngine;
using UnityEngine.Rendering;

// Render the vanity from the reflected eye onto the actual mirror plane.
// Uses only this room's two local meshes, not a second campus camera.
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class RoomLens1710:MonoBehaviour {
    public MeshFilter[] walls;
    public MeshFilter[] fittings;
    public Material tile;
    static readonly int Eye=Shader.PropertyToID("_RoomEye");
    static readonly int Origin=Shader.PropertyToID("_RoomAnchor");
    static readonly int Reflected=Shader.PropertyToID("_RoomPanel");
    static readonly int Cull=Shader.PropertyToID("_RoomCull");
    Camera eye;
    Material silver;
    RenderTexture reflection;
    CommandBuffer cb;
    Plane[] clipPlanes;
    bool bound;
    int lastDraw;
    const float PlaneX=3.753f;
    void OnEnable(){eye=GetComponent<Camera>();clipPlanes=new Plane[6];}
    void Release(){
        if(bound){Shader.SetGlobalVector(Origin,Vector4.zero);Shader.SetGlobalTexture(Reflected,Texture2D.blackTexture);bound=false;}
        if(cb!=null){cb.Release();cb=null;}
        if(reflection){reflection.Release();Destroy(reflection);reflection=null;}
        if(silver){Destroy(silver);silver=null;}
    }
    void OnDisable(){Release();}
    void OnPreCull(){
        if(!tile||walls==null||walls.Length==0)return;
        Vector3 p=eye.transform.position;
        float east=Mathf.Abs(p.x);
        if(east>=51.2f&&east<=58.1f&&p.y>-.1f&&p.y<20.65f&&
           ((p.z>=-5.91f&&p.z<=2.83f)||(p.z>=39.1f&&p.z<=47.71f))){
            for(int i=0;i<walls.Length;i++){
                MeshFilter f=walls[i],g=fittings[i];
                if(!f||!g)continue;
                Transform t=f.transform;
                Vector3 local=t.InverseTransformPoint(p);
                if(local.x<-.04f||local.x>=PlaneX-.012f||local.y<.015f||local.y>3.23f||
                   local.z<-.95f||local.z>f.sharedMesh.bounds.max.z)continue;
                Vector3 aim=t.TransformPoint(PlaneX,1.584f,.732f);
                GeometryUtility.CalculateFrustumPlanes(eye,clipPlanes);
                if(!GeometryUtility.TestPlanesAABB(clipPlanes,new Bounds(aim,new Vector3(1.04f,1.09f,1.04f))))continue;
                Show(f,g,local);
                return;
            }
        }
        if(bound){
            Shader.SetGlobalVector(Origin,Vector4.zero);
            Shader.SetGlobalTexture(Reflected,Texture2D.blackTexture);
            bound=false;
        }
        if(reflection&&Time.frameCount-lastDraw>75)Release();
    }
    void Show(MeshFilter body,MeshFilter trim,Vector3 local){
        if(!silver){
            silver=new Material(tile){name="Mirror · current bay",hideFlags=HideFlags.DontSave};
            silver.EnableKeyword("ROOM_MIRRORED_1710");
            silver.SetFloat(Cull,(float)CullMode.Off);
            silver.enableInstancing=false;
            cb=new CommandBuffer{name="洗手台 · 局部镜像"};
        }
        if(!reflection){
            reflection=new RenderTexture(704,768,24,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear){
                name="盥洗室 · 镀银面",hideFlags=HideFlags.DontSave,wrapMode=TextureWrapMode.Clamp,
                filterMode=FilterMode.Bilinear,useMipMap=true,autoGenerateMips=false};
        }
        if(!reflection.IsCreated()&&!reflection.Create()){Release();return;}
        silver.SetVector(Eye,new Vector4(2f*PlaneX-local.x,local.z,local.y,1f));
        float light=1f-.89f*Shader.GetGlobalFloat("_LMNight");
        Shader.SetGlobalTexture(Reflected,Texture2D.blackTexture);
        cb.Clear();
        cb.SetRenderTarget(reflection);
        cb.ClearRenderTarget(true,true,new Color(.222f*light,.198f*light,.176f*light,1));
        cb.DrawMesh(body.sharedMesh,body.transform.localToWorldMatrix,silver,0,0);
        cb.DrawMesh(trim.sharedMesh,trim.transform.localToWorldMatrix,silver,0,0);
        cb.GenerateMips(reflection);
        cb.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
        Graphics.ExecuteCommandBuffer(cb);
        var at=body.transform.position;
        Shader.SetGlobalVector(Origin,new Vector4(at.x,at.y,at.z,1f));
        Shader.SetGlobalTexture(Reflected,reflection);
        lastDraw=Time.frameCount;
        bound=true;
    }
}
