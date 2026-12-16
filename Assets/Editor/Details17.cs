using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using System.IO;

public static class Details17 {
    const string dir="Assets/Keepsakes/";
    static Material Mat(string name,string shader) {
        var path=dir+name+".mat";
        var sh=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/"+shader+".shader");
        if(!sh||ShaderUtil.ShaderHasError(sh))throw new System.ApplicationException(shader);
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat==null){mat=new Material(sh);AssetDatabase.CreateAsset(mat,path);}
        mat.shader=sh;EditorUtility.SetDirty(mat);return mat;
    }
    static Mesh Data(string name,Vector3[] v,Vector3[] n,Vector2[] uv,int[] t){
        var path=dir+name+".asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(!mesh){mesh=new Mesh();AssetDatabase.CreateAsset(mesh,path);}
        mesh.Clear();mesh.name=name;mesh.vertices=v;mesh.uv=uv;
        if(n!=null)mesh.normals=n;
        mesh.triangles=t;mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);return mesh;
    }
    static Transform Node(string name,Transform p,Mesh mesh,Material mat,int layer){
        var g=new GameObject(name);g.layer=layer;g.transform.SetParent(p,false);
        g.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=mat;
        r.shadowCastingMode=layer==9?ShadowCastingMode.TwoSided:ShadowCastingMode.Off;
        return g.transform;
    }
    static void Fleet(Transform p) {
        var shade=Mat("Underbody","Contact17");
        var quad=Data("Contact",new[]{new Vector3(-1.59f,0,-2.925f),new Vector3(1.59f,0,-2.925f),new Vector3(1.59f,0,2.925f),new Vector3(-1.59f,0,2.925f)},null,new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up},new[]{0,2,1,0,3,2});
        using(var b=new BinaryReader(File.OpenRead(dir+"Fleet17.bytes"))){
            int n=b.ReadInt32(),count=b.ReadInt32();
            var data=new Mesh[n];
            Vector3 Read3()=>new Vector3(b.ReadSingle(),b.ReadSingle(),b.ReadSingle());
            for(int i=0;i<n;i++){
                int nv=b.ReadInt32(),nt=b.ReadInt32();
                var v=new Vector3[nv];var norm=new Vector3[nv];var uv=new Vector2[nv];var tri=new int[nt];
                for(int j=0;j<nv;j++){v[j]=Read3();norm[j]=Read3();uv[j].x=b.ReadSingle();}
                for(int j=0;j<nt;j++)tri[j]=b.ReadInt32();
                data[i]=Data("Motor"+i,v,norm,uv,tri);
            }
            for(int i=0;i<count;i++){
                int j=b.ReadInt32();var pos=Read3();float yaw=b.ReadSingle();var paint=Read3();
                var m=Mat("Paint"+ColorUtility.ToHtmlStringRGB(new Color(paint.x,paint.y,paint.z).gamma),"Motor17");m.SetVector("_Body",paint);
                var tr=Node((j==0?"轿车 ":"跨界车 ")+(i+1),p,data[j],m,9);tr.localPosition=pos;tr.localRotation=Quaternion.Euler(0,yaw,0);
                var c=new GameObject("车身碰撞");c.layer=15;c.transform.SetParent(tr,false);
                var box=c.AddComponent<BoxCollider>();box.center=new Vector3(0,.49f,0);box.size=new Vector3(1.8f,.91f,4.52f);
                box=c.AddComponent<BoxCollider>();box.center=new Vector3(0,1.16f,.22f);box.size=new Vector3(1.47f,j==0?.53f:.84f,2.07f);
                Node("轮下接触阴影",tr,quad,shade,10).localPosition=Vector3.up*.010f;
            }
            if(b.BaseStream.Position!=b.BaseStream.Length)throw new InvalidDataException();
            Debug.Log("FLEET17 "+count);
        }
    }
    public static void Install(Transform root){
        var p=new GameObject("17 · 校园车辆").transform;p.SetParent(root,false);
        Fleet(p);AssetDatabase.SaveAssets();
    }
}
