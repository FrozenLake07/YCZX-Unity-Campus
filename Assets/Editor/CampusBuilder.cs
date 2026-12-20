using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine.Rendering;

public static class CampusBuilder {
    const string sceneFile="Assets/LuMing.unity";
    const string art="Assets/Art/";
    static readonly string[] labels={"建筑与场地","门窗与设施","近距离细节","透明幕墙","鹿鸣湖","林木","灌木与花草","碰撞","门牌与铭文","课桌椅","室内文字","家具与湖石","教室物件","推拉黑板","教学电子钟","近景树木"};
    static T Load<T>(string path) where T:UnityEngine.Object{
        T result=AssetDatabase.LoadAssetAtPath<T>(art+path);
        if(!result)throw new FileNotFoundException(path);
        return result;
    }
    static Material Make(string name){
        var sh=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/"+(name=="Light"?"Sky":name)+".shader");
        if(sh)foreach(var msg in ShaderUtil.GetShaderMessages(sh))Debug.Log("SHADER-CHECK "+name+" "+msg.line+" "+msg.message);if(sh==null || ShaderUtil.ShaderHasError(sh))throw new InvalidOperationException("Shader "+name);
        string path=art+name+".mat";
        Material m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m){m=new Material(sh);AssetDatabase.CreateAsset(m,path);}
        m.shader=sh;EditorUtility.SetDirty(m);return m;
    }
    // All layers use the original 2048x2048, linear, single-channel BC4 mip
    // chains. No filter or recompression step. Keep the same indices as LM_ROUGH.
    static void SurfaceRoughness(Material opaque){
        const string store=art+"LM_Roughness.asset";
        string[] layers={"granite_tile_rough_2k","brown_mud_03_rough_2k","leafy_grass_rough_2k","weathered_brown_planks_rough_2k","asphalt_02_rough_2k","concrete_wall_004_rough_2k","pavement_04_rough_2k","rock_face_03_rough_2k","painted_plaster_wall_rough_2k","oak_veneer_01_rough_2k"};
        Texture2DArray result=AssetDatabase.LoadAssetAtPath<Texture2DArray>(store);
        if(result==null){
            result=new Texture2DArray(2048,2048,layers.Length,TextureFormat.BC4,true,true);
            result.name="LM_Roughness";
            AssetDatabase.CreateAsset(result,store);
        }
        if(result.depth!=layers.Length || result.format!=TextureFormat.BC4 || result.mipmapCount!=12)
            throw new InvalidDataException("Unexpected packed roughness asset");
        result.wrapMode=TextureWrapMode.Repeat;
        result.anisoLevel=8;
        result.filterMode=FilterMode.Trilinear;
        long n=0;
        for(int i=0;i<layers.Length;i++){
            string path=art+"Relief/"+layers[i]+".jpg";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer==null)throw new FileNotFoundException(path);
            bool readable=importer.isReadable;
            try{
                if(!readable){importer.isReadable=true;importer.SaveAndReimport();}
                var map=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if(!map || map.format!=TextureFormat.BC4 || map.width!=2048 || map.height!=2048 ||
                        map.mipmapCount!=result.mipmapCount || importer.sRGBTexture)
                    throw new InvalidDataException("Incorrect mask format: "+path+" "+map?.format);
                for(int mip=0;mip<map.mipmapCount;mip++){
                    var raw=map.GetPixelData<byte>(mip);
                    result.SetPixelData(raw,mip,i);
                    n+=raw.Length;
                }
            } finally{
                if(!readable){importer.isReadable=false;importer.SaveAndReimport();}
            }
        }
        result.Apply(false,false);
        EditorUtility.SetDirty(result);
        opaque.SetTexture("_LMSatin",result);
        Debug.Log("ROUGHNESS ARRAY "+layers.Length+" layers, "+n+" original bytes");
    }
    static void ImportTextures(){
        foreach(string path in Directory.GetFiles(art).Where(p=>p.EndsWith(".hdr")||p.EndsWith(".png")||p.EndsWith(".jpg"))){
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            if(path.EndsWith("LM176_Print.png")||path.EndsWith("LM176_Gallery.png")){
                t.textureType=TextureImporterType.Default;
                t.sRGBTexture=true;t.mipmapEnabled=true;t.alphaIsTransparency=false;
                t.mipMapsPreserveCoverage=false;t.npotScale=TextureImporterNPOTScale.None;
                t.filterMode=FilterMode.Trilinear;t.anisoLevel=12;t.maxTextureSize=4096;
                t.wrapMode=TextureWrapMode.Clamp;t.textureCompression=TextureImporterCompression.CompressedHQ;
                var setting=t.GetPlatformTextureSettings("Standalone");
                setting.overridden=true;setting.format=TextureImporterFormat.BC7;setting.maxTextureSize=4096;
                t.SetPlatformTextureSettings(setting);
                if(AssetDatabase.WriteImportSettingsIfDirty(path))AssetDatabase.ImportAsset(path);
                continue;
            }
            if(path.EndsWith("LM12_Badge.png")){
                t.textureCompression=TextureImporterCompression.Uncompressed;t.sRGBTexture=true;t.mipmapEnabled=true;
                t.mipMapsPreserveCoverage=false;t.npotScale=TextureImporterNPOTScale.None;t.alphaIsTransparency=false;
                t.wrapMode=TextureWrapMode.Clamp;t.maxTextureSize=1024;t.filterMode=FilterMode.Trilinear;t.anisoLevel=8;
                if(AssetDatabase.WriteImportSettingsIfDirty(path))AssetDatabase.ImportAsset(path);
                continue;
            }
            bool lm=Path.GetFileName(path).StartsWith("LM11_");
            bool seats=path.EndsWith("LM11_Seats.png");
            bool footprint=path.EndsWith("LM11_Plinth.png");
            bool mask=seats||footprint||path.EndsWith("LM11_SouthPlot.png");
            if(seats||footprint){
                var setting=t.GetPlatformTextureSettings("Standalone");
                setting.overridden=true;setting.format=TextureImporterFormat.R8;setting.maxTextureSize=footprint?4096:2048;
                t.SetPlatformTextureSettings(setting);
            }
            bool leaf=!lm&&path.EndsWith(".png");
            t.sRGBTexture=!mask&&!path.EndsWith(".hdr");
            t.alphaIsTransparency=leaf;t.mipMapsPreserveCoverage=leaf;t.alphaTestReferenceValue=.36f;t.mipmapEnabled=true;
            t.maxTextureSize=footprint||leaf||(lm&&!mask)?4096:2048;t.textureCompression=TextureImporterCompression.CompressedHQ;
            if(path.EndsWith(".hdr"))t.maxTextureSize=4096;
            t.wrapMode=mask?TextureWrapMode.Clamp:TextureWrapMode.Repeat;t.anisoLevel=leaf?4:lm?12:8;t.filterMode=FilterMode.Trilinear;if(AssetDatabase.WriteImportSettingsIfDirty(path))AssetDatabase.ImportAsset(path);
        }
    }
    [MenuItem("鹿鸣路/从校园几何新建场景")]
    public static void Assemble(){
        if(!Application.isBatchMode&&!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        PlayerSettings.productName="LuMing";
        PlayerSettings.companyName="Luming Studio";
        PlayerSettings.bundleVersion="17.6";
        PlayerSettings.colorSpace=ColorSpace.Linear;
        PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.defaultIsNativeResolution=false;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
        PlayerSettings.runInBackground=true;PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
        PlayerSettings.stripUnusedMeshComponents=false;
        var tags=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers=tags.FindProperty("layers");
        for(int i=0;i<labels.Length;i++)layers.GetArrayElementAtIndex(i+8).stringValue=labels[i];
        tags.ApplyModifiedProperties();
        ImportTextures();
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var root=new GameObject("鹿鸣路校区 · 第十七版").transform;
        var parents=labels.Select(s=>new GameObject(s).transform).ToArray();
        foreach(var p in parents)p.SetParent(root,false);
        var opaque=Make("Surfaces");
        opaque.SetTexture("_LM12Badge",Load<Texture2D>("LM12_Badge.png"));
        opaque.SetTexture("_LMGallery",Load<Texture2D>("LM176_Gallery.png"));
        opaque.SetTexture("_LMStudy",Load<Texture2D>("LM176_Print.png"));
        opaque.enableInstancing=true;
        foreach(var item in new[]{("_Street","asphalt_02"),("_Wall","concrete_wall_004"),("_Stone","pavement_04"),("_Wood","Rosewood"),("_Rock","rock_moss_set_01")})
            opaque.SetTexture(item.Item1,Load<Texture2D>(item.Item2+".jpg"));
        foreach(var item in new[]{("_Grass","Meadow"),("_Seats","Seats"),("_Plinth","Plinth"),("_SouthField","SouthPlot"),("_Plaza","Plaza"),("_Pin","Pin"),("_Amber","Amber"),("_Lakeside","Lake"),("_Cement","Concrete")})
            opaque.SetTexture(item.Item1,Load<Texture2D>("LM11_"+item.Item2+".png"));
        foreach(var pair in new[]{("_MixBase","granite_tile_diff_2k"),("_MixNormal","granite_tile_nor_gl_2k"),("_MixRough","granite_tile_rough_2k"),("_SoilBase","brown_mud_03_diff_2k"),("_SoilNormal","brown_mud_03_nor_gl_2k"),("_SoilRough","brown_mud_03_rough_2k"),("_LeafBedBase","leafy_grass_diff_2k"),("_LeafBedNormal","leafy_grass_nor_gl_2k"),("_LeafBedRough","leafy_grass_rough_2k"),("_VeneerBase","oak_veneer_01_diff_2k"),("_VeneerNormal","oak_veneer_01_nor_gl_2k"),("_VeneerRough","oak_veneer_01_rough_2k"),("_GrainBase","weathered_brown_planks_diff_2k"),("_GrainNormal","weathered_brown_planks_nor_gl_2k"),("_GrainRough","weathered_brown_planks_rough_2k"),("_TarNormal","asphalt"),("_TarRough","asphalt_02_rough_2k"),("_MortarNormal","concrete_wall_004_nor_gl_2k"),("_MortarRough","concrete_wall_004_rough_2k"),("_PaveNormal","pavement_04_nor_gl_2k"),("_PaveRough","pavement_04_rough_2k"),("_Cliff","rock_face_03_diff_2k"),("_CliffNormal","rock_face_03_nor_gl_2k"),("_CliffRough","rock_face_03_rough_2k"),("_Plaster","painted_plaster_wall_diff_2k"),("_PlasterNormal","painted_plaster_wall_nor_gl_2k"),("_PlasterRough","painted_plaster_wall_rough_2k")}){
            string path=art+"Relief/"+pair.Item2+".jpg";
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            t.sRGBTexture=pair.Item2.Contains("_diff");t.mipmapEnabled=true;t.textureCompression=TextureImporterCompression.CompressedHQ;
            t.wrapMode=TextureWrapMode.Repeat;t.maxTextureSize=2048;t.anisoLevel=8;t.filterMode=FilterMode.Trilinear;
            var setting=t.GetPlatformTextureSettings("Standalone");
            setting.overridden=true;setting.format=pair.Item1.EndsWith("Rough")?TextureImporterFormat.BC4:(t.sRGBTexture?TextureImporterFormat.BC7:TextureImporterFormat.BC5);
            setting.maxTextureSize=2048;t.SetPlatformTextureSettings(setting);
            if(AssetDatabase.WriteImportSettingsIfDirty(path))AssetDatabase.ImportAsset(path);
            if(pair.Item1.EndsWith("Rough"))continue;
            opaque.SetTexture(pair.Item1,Load<Texture2D>("Relief/"+pair.Item2+".jpg"));
        }
        SurfaceRoughness(opaque);
        // Teaching courtyard. The colour map alone is sRGB. The normal maps
        // are unflipped OpenGL XY data; the shader reads the two channels raw.
        foreach(var family in new[]{"Weave","Knot"})
        foreach(var channel in new[]{("","diff"),("Normal","nor_gl"),("Rough","rough")}){
            string file="Relief/LM17_"+family+"_"+channel.Item2+".png";
            string path=art+file;
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            t.textureType=TextureImporterType.Default;
            t.sRGBTexture=channel.Item2=="diff";
            t.mipmapEnabled=true;t.wrapMode=TextureWrapMode.Repeat;
            t.filterMode=FilterMode.Trilinear;t.anisoLevel=12;
            t.npotScale=TextureImporterNPOTScale.None;
            t.maxTextureSize=family=="Weave"?4096:1024;
            t.textureCompression=TextureImporterCompression.CompressedHQ;
            var setting=t.GetPlatformTextureSettings("Standalone");
            setting.overridden=true;setting.maxTextureSize=t.maxTextureSize;
            setting.format=t.sRGBTexture?TextureImporterFormat.BC7:
                channel.Item2=="rough"?TextureImporterFormat.BC4:TextureImporterFormat.BC5;
            t.SetPlatformTextureSettings(setting);
            if(AssetDatabase.WriteImportSettingsIfDirty(path))AssetDatabase.ImportAsset(path);
            opaque.SetTexture("_LM"+family+channel.Item1,Load<Texture2D>(file));
        }
        opaque.SetTexture("_Chips",Aggregate.Make());
        var blades=Make("Meadow");blades.enableInstancing=true;
        var leaves=Make("Canopy");leaves.SetTexture("_MainTex",Load<Texture2D>("Arboretum.png"));
        var glass=Make("Glazing");var lake=Make("Lake");
        RenderSettings.skybox=Make("Light");RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.457f,.534f,.63f);
        RenderSettings.fog=false;RenderSettings.reflectionIntensity=0;
        var grove=new List<Grove.Form>();
        var panels=new List<Transform>();
        var beds=new Dictionary<Vector3Int,Bounds>();
        var verts=new List<Vector3>();var pigments=new List<Color32>();var faces=new List<int>();
        Mesh[] birds=new Mesh[3];int nodes=0,phys=0,meshCount=0;
        foreach(var part in new[]{"Campus"}){
        var all=AssetDatabase.LoadAllAssetsAtPath(art+part+".lum");
        meshCount+=all.OfType<Mesh>().Count();
        var transforms=all.OfType<TextAsset>().Where(x=>x.name.StartsWith("T")).ToDictionary(x=>x.name,x=>Convert.FromBase64String(x.text));
        foreach(var m in all.OfType<Mesh>().OrderBy(x=>x.name)){
            var k=int.Parse(m.name.Substring(0,2));
            if(m.vertexCount==0||m.bounds.size.sqrMagnitude<1e-12f)throw new InvalidDataException("Zero size "+m.name);
            if(k>=10&&k<=12){birds[k-10]=m;continue;}
            if(k<=2 && m.bounds.min.y<.75f){
                m.GetColors(pigments);
                if(pigments.Exists(c=>c.a==1&&c.r==65&&c.g==91&&c.b==40)){
                    m.GetVertices(verts);m.GetTriangles(faces,0);
                    for(int i=0;i<faces.Count;i+=3){
                        var c=pigments[faces[i]];
                        if(c.a!=1||c.r!=65||c.g!=91||c.b!=40)continue;
                        var b=new Bounds(verts[faces[i]],Vector3.zero);
                        b.Encapsulate(verts[faces[i+1]]);b.Encapsulate(verts[faces[i+2]]);
                        if(b.size.y>.001f||b.size.x<.05f||b.size.z<.05f)continue;
                        // Three trim heights from the surveyed planting bed meshes.
                        var top=b.center;
                        float ground=top.y>.5f?.155704f:top.y>.32f?-.126989f:-.335165f;
                        b.Encapsulate(new Vector3(top.x,ground,top.z));
                        beds[Vector3Int.RoundToInt(top*1000f)]=b;
                    }
                }
            }
            int id=k>=21?k-12:k;
            transforms.TryGetValue("T"+m.name,out var bytes);
            int count=bytes==null?1:bytes.Length/48;
            if(k==26){
                if(bytes==null||bytes.Length%48!=0)throw new InvalidDataException("Missing grove transforms");
                var forms=new Matrix4x4[count];
                for(int j=0;j<count;j++){
                    var mat=Matrix4x4.identity;
                    for(int n=0;n<12;n++)mat[n/4,n%4]=BitConverter.ToSingle(bytes,j*48+n*4);
                    forms[j]=mat;
                }
                grove.Add(new Grove.Form{mesh=m,trees=forms});
                continue;
            }
            for(int j=0;j<count;j++){
                var g=new GameObject(m.name+(count>1?"_"+j:""));nodes++;g.transform.SetParent(parents[id],false);
                if(k==25)panels.Add(g.transform);
                g.layer=id+8;
                if(bytes!=null){
                    Matrix4x4 mat=Matrix4x4.identity;
                    for(int n=0;n<12;n++)mat[n/4,n%4]=BitConverter.ToSingle(bytes,j*48+n*4);
                    g.transform.localPosition=mat.GetColumn(3);g.transform.localRotation=mat.rotation;g.transform.localScale=mat.lossyScale;
                }else {
                    // Vertices are georeferenced. The Unity renderer culls on actual mesh bounds.
                    g.name+="   "+Mathf.RoundToInt(m.bounds.center.x)+" / "+Mathf.RoundToInt(m.bounds.center.z);
                }
                if(k==7){var collider=g.AddComponent<MeshCollider>();collider.sharedMesh=m;phys++;continue;}
                g.AddComponent<MeshFilter>().sharedMesh=m;
                var r=g.AddComponent<MeshRenderer>();
                r.sharedMaterial=k==3?glass:k==4?lake:k==5||k==6?leaves:opaque;
                // Opaque water participates in camera depth so submerged
                // parts of the boat don't shadow the air above the surface.
                r.shadowCastingMode=(k==3||k==8||k==22||k==24||k==6)?ShadowCastingMode.Off:ShadowCastingMode.On;
                r.receiveShadows=k!=3&&k!=4;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            }
        }
        }
        if(panels.Count!=174)throw new InvalidDataException("Expected 87 blackboard pairs");
        if(nodes<1800||phys<20)throw new InvalidDataException("Missing geometry");
        SportsBoundary.Install(parents[7]);Swan.Populate(birds,opaque);
        DistantGround.Install(root,opaque);
        var sun=new GameObject("朝晖与落日").AddComponent<Light>();
        sun.type=LightType.Directional;sun.shadows=LightShadows.Soft;sun.intensity=1.326f;sun.transform.rotation=Quaternion.Euler(36,57,0);sun.lightmapBakeType=LightmapBakeType.Realtime;
        RenderSettings.sun=sun;
        var avatar=new GameObject("校园漫游");
        var cc=avatar.AddComponent<CharacterController>();cc.height=1.765f;cc.radius=.236f;cc.center=new Vector3(0,.891f,0);
        cc.slopeLimit=51;cc.stepOffset=.315f;cc.skinWidth=.024f;cc.minMoveDistance=0;
        avatar.transform.position=Walk.Spawn[0]+Vector3.up*.08f;avatar.transform.rotation=Quaternion.Euler(0,88,0);
        var walk=avatar.AddComponent<Walk>();walk.groundCover=blades;
        var walkSource=AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/Scripts/Walk.cs");
        if (!walkSource || walkSource.GetClass()!=typeof(Walk)) throw new InvalidDataException("Walk script unavailable");
        if (MonoScript.FromMonoBehaviour(walk)!=walkSource){
            var binding=new SerializedObject(walk);
            binding.FindProperty("m_Script").objectReferenceValue=walkSource;
            binding.ApplyModifiedPropertiesWithoutUndo();
        }
        if (MonoScript.FromMonoBehaviour(walk)!=walkSource) throw new InvalidDataException("Walk binding not persistent");
        if(grove.Count>0){
            var bark=Make("Branch");bark.enableInstancing=true;
            bark.SetTexture("_Bark",Load<Texture2D>("bark_platanus_diff_1k.jpg"));
            var stand=avatar.AddComponent<Grove>();stand.types=grove.ToArray();stand.canopy=bark;stand.owner=walk;
            Debug.Log("GROVE "+grove.Count+" species, "+grove.Sum(f=>f.trees.Length)+" trees");
        }
        avatar.AddComponent<RoomBoards>().SetPairs(panels.ToArray());
        var hedge=avatar.AddComponent<Boxwood>();
        hedge.beds=beds.Values.ToArray();hedge.walk=walk;hedge.foliage=opaque;
        Debug.Log("BOXWOOD beds="+beds.Count);
        walk.key=sun;walk.azure=Load<Texture2D>("kloofendal_38d_partly_cloudy_puresky.hdr");walk.evening=Load<Texture2D>("spruit_sunrise.hdr");walk.afterglow=Load<Texture2D>("qwantani_dusk_2_puresky_4k.hdr");
        walk.breeze=Load<AudioClip>("Canopy.wav");walk.splash=Load<AudioClip>("Rushes.wav");walk.steps=Load<AudioClip>("Foot.wav");
        var cam=new GameObject("步行视角").AddComponent<Camera>();cam.tag="MainCamera";cam.transform.SetParent(avatar.transform,false);
        cam.transform.localPosition=Vector3.up*1.613f;cam.transform.localRotation=Quaternion.Euler(9,0,0);
        cam.nearClipPlane=.082f;cam.farClipPlane=275;cam.fieldOfView=60;cam.allowMSAA=true;
        cam.clearFlags=CameraClearFlags.Skybox;cam.cullingMask=~(1<<15);cam.renderingPath=RenderingPath.Forward;
        cam.gameObject.AddComponent<AudioListener>();walk.eye=cam;
        var lens=cam.gameObject.AddComponent<Lens>();lens.walker=walk;lens.film=Make("Film");
        Details17.Install(root);
        if(!EditorSceneManager.SaveScene(scene,sceneFile))throw new IOException(sceneFile);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(sceneFile,true)};
        AssetDatabase.SaveAssets();
        Debug.Log("CAMPUS SCENE meshes="+meshCount+" objects="+nodes+" physics="+phys+" birds="+UnityEngine.Object.FindObjectsOfType<Swan>().Length);
    }
    public static void BuildQA(){Assemble();Export(true);}
    public static void RebuildQA(){Export(true);}
    public static void Release(){Export(false);}
    public static void BuildRelease(){Assemble();Export(false);}
    static void Export(bool qa){
        var target=System.Environment.GetEnvironmentVariable("LUMING_QA_PATH");
        if(!qa)target=Environment.GetEnvironmentVariable("LUMING_RELEASE_PATH");
        var path=Path.GetFullPath(string.IsNullOrEmpty(target)?(qa?"TempBuild/LuMing.exe":"../../YCZX-LunMing/LuMing.exe"):target);
        var o=new BuildPlayerOptions { scenes=new[]{sceneFile},locationPathName=path,target=BuildTarget.StandaloneWindows64,
            extraScriptingDefines=qa?new[]{"CAMPUS_QA"}:new string[0],options=BuildOptions.CompressWithLz4|BuildOptions.CleanBuildCache};
        bool oldTiming=PlayerSettings.enableFrameTimingStats;
        BuildReport result;
        try{
            if(qa)PlayerSettings.enableFrameTimingStats=true;
            result=BuildPipeline.BuildPlayer(o);
        }finally{if(qa)PlayerSettings.enableFrameTimingStats=oldTiming;}
        if(result.summary.result!=BuildResult.Succeeded)throw new Exception(result.summary.result+" errors "+result.summary.totalErrors);
        Debug.Log("CAMPUS BUILD "+result.summary.totalSize+" bytes, errors "+result.summary.totalErrors+" warnings "+result.summary.totalWarnings);
    }
}




