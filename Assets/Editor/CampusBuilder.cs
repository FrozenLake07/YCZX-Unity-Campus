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
    // Packed linear data. RG is a pair of signed slopes, not a swizzled
    // DXT5nm normal. A is reflectance variation and must not be premultiplied.
    // The atlas is linear BC7. The addressing table must retain every integer channel.
    static void LinkFinish(Material material, string label, bool lut){
        string path=art+"Relief/LM177_"+label+".png";
        string key="_LM177"+label;
        var t=AssetImporter.GetAtPath(path) as TextureImporter;
        if(!t||!material.HasProperty(key))throw new InvalidDataException(path);
        t.textureType=TextureImporterType.Default;
        t.alphaSource=TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency=false;t.sRGBTexture=false;
        t.mipmapEnabled=!lut;t.mipMapsPreserveCoverage=false;
        t.npotScale=TextureImporterNPOTScale.None;t.wrapMode=TextureWrapMode.Clamp;
        t.filterMode=lut?FilterMode.Point:FilterMode.Trilinear;t.anisoLevel=lut?0:8;
        t.textureCompression=lut?TextureImporterCompression.Uncompressed:TextureImporterCompression.CompressedHQ;
        var options=t.GetPlatformTextureSettings("Standalone");
        options.format=lut?TextureImporterFormat.RGBA32:TextureImporterFormat.BC7;
        options.maxTextureSize=lut?512:4096; options.overridden=true;t.SetPlatformTextureSettings(options);
        if(AssetDatabase.WriteImportSettingsIfDirty(path))AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
        var img=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!img||img.width!=(lut?512:4096)||img.height!=(lut?512:2048)||
           img.mipmapCount!=(lut?1:13)||img.isDataSRGB||img.format!=(lut?TextureFormat.RGBA32:TextureFormat.BC7))
            throw new InvalidDataException("Finish channels "+path);
        if(lut){
            bool original=t.isReadable;
            try{
                if(!original){t.isReadable=true;t.SaveAndReimport();}
                img=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                var bytes=img.GetPixelData<Color32>(0);
                if(bytes[120*512+220].r!=1||bytes[87*512+193].r!=2||
                   bytes[28*512+241].r!=5||bytes[57*512+274].r!=4||
                   bytes[307*512+231].r!=19||bytes[509*512+183].r!=13||
                   bytes[13].r!=13||bytes[8].r!=0)
                    throw new InvalidDataException("Surface response keys changed "+path);
                Debug.Log("LM177 surface response keys and orientation verified");
            }finally{
                if(!original){t.isReadable=false;t.SaveAndReimport();}
            }
            img=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        material.SetTexture(key,img);
        EditorUtility.SetDirty(material);
    }
    static void LinkMinerals(Material opaque){
        // Thirty-one linear 1K slices share one texture slot. Copy each BC7 mip
        // without re-encoding or depending on GPU readback in batch mode.
        const string store=art+"LM177Layers.asset";
        var layers=new[]{"Lime","Glaze","Inlay","Macadam","Wash","Honed","Contour","Quartz","Spray","Hedge","Gneiss","Erosion","Pick","PoreWood","Brush","Oxide","Peel","Loom","Pulp","Mould","Gum","Film","179Binder","179Road","179Flame","179Ribbon","179Brush","179PinBed","179PlazaBed","179LakeBed","179Trace"};
        var result=AssetDatabase.LoadAssetAtPath<Texture2DArray>(store);
        if(result!=null && result.depth!=layers.Length){
            // Rebuild the generated array in place so existing material references keep their GUID.
            var replacement=new Texture2DArray(1024,1024,layers.Length,TextureFormat.BC7,true,true);
            replacement.name="LM177Layers";
            EditorUtility.CopySerialized(replacement,result);
            UnityEngine.Object.DestroyImmediate(replacement);
        }
        if(result==null){
            result=new Texture2DArray(1024,1024,layers.Length,TextureFormat.BC7,true,true);
            result.name="LM177Layers";
            AssetDatabase.CreateAsset(result,store);
        }
        if(!opaque.HasProperty("_LM177Layers")||result.depth!=layers.Length ||
            result.format!=TextureFormat.BC7 || result.mipmapCount!=11 || result.isDataSRGB ||
            result.width!=1024 || result.height!=1024) throw new InvalidDataException(store);
        result.wrapMode=TextureWrapMode.Repeat;
        result.anisoLevel=8;
        result.filterMode=FilterMode.Trilinear;
        long packed=0;
        foreach(var label in new[]{"Lime","Glaze","Inlay","Macadam","Wash","Honed","Contour","Quartz","Spray","Hedge","Gneiss","Erosion","Pick","PoreWood","Brush","Oxide","Peel","Loom","Pulp","Mould","Gum","Film","Habitat","Litter","Apron","179Binder","179Road","179Flame","179Ribbon","179Brush","179PinBed","179PlazaBed","179LakeBed","179Trace"}){
            int slice=Array.IndexOf(layers,label);
            var key="_LM177"+label;
            string path=art+"Relief/"+(label.StartsWith("179",StringComparison.Ordinal)
                ?"LM179_"+label.Substring(3):"LM177_"+label)+".png";
            var t=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!t||(slice<0&&!opaque.HasProperty(key)))throw new InvalidDataException(path);
            t.textureType=TextureImporterType.Default;
            t.alphaSource=TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency=false;t.sRGBTexture=false;
            t.mipmapEnabled=true;t.mipMapsPreserveCoverage=false;
            t.npotScale=TextureImporterNPOTScale.None;t.filterMode=FilterMode.Trilinear;
            t.wrapMode=TextureWrapMode.Repeat;t.anisoLevel=8;
            t.textureCompression=TextureImporterCompression.CompressedHQ;
            var standalone=t.GetPlatformTextureSettings("Standalone");
            standalone.format=TextureImporterFormat.BC7;standalone.maxTextureSize=slice<0?2048:1024;
            standalone.overridden=true;t.SetPlatformTextureSettings(standalone);
            if(AssetDatabase.WriteImportSettingsIfDirty(path))AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            int size=slice>=0?1024:2048;
            if(!tex||tex.width!=size||tex.height!=size||tex.mipmapCount!=(slice>=0?11:12)||
               tex.isDataSRGB||tex.format!=TextureFormat.BC7)
                throw new InvalidDataException("Packed surface data "+path);
            if(slice<0){opaque.SetTexture(key,tex);continue;}
            bool readable=t.isReadable;
            try{
                if(!readable){t.isReadable=true;t.SaveAndReimport();}
                tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                for(int mip=0;mip<tex.mipmapCount;mip++){
                    var raw=tex.GetPixelData<byte>(mip);
                    result.SetPixelData(raw,mip,slice);
                    packed+=raw.Length;
                }
            } finally{
                if(!readable){t.isReadable=false;t.SaveAndReimport();}
            }
        }
        result.Apply(false,false);
        EditorUtility.SetDirty(result);
        opaque.SetTexture("_LM177Layers",result);
        Debug.Log("MINERAL ARRAY "+result.depth+" BC7 layers, "+packed+" bytes");
        EditorUtility.SetDirty(opaque);
    }
    // Coverage-preserving, two data planes, 8 x 8 views. Only the pigment is sRGB.
    static void LinkUnderstory(Material leaves){
        foreach(string suffix in new[]{"PlantColour","PlantFrame"}){
            var key="_LM177"+suffix;
            string path=art+"Relief/LM177_"+suffix+".png";
            var t=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!t || !leaves.HasProperty(key))throw new InvalidDataException(path);
            bool colour=suffix=="PlantColour";
            t.textureType=TextureImporterType.Default;
            t.sRGBTexture=colour;t.alphaSource=TextureImporterAlphaSource.FromInput;
            t.alphaIsTransparency=true;t.mipmapEnabled=true;t.mipMapsPreserveCoverage=true;
            t.alphaTestReferenceValue=.312f;t.npotScale=TextureImporterNPOTScale.None;
            t.wrapMode=TextureWrapMode.Clamp;t.anisoLevel=4;t.filterMode=FilterMode.Trilinear;
            t.textureCompression=TextureImporterCompression.CompressedHQ;
            var platform=t.GetPlatformTextureSettings("Standalone");
            platform.format=TextureImporterFormat.BC7;platform.maxTextureSize=4096;
            platform.overridden=true;t.SetPlatformTextureSettings(platform);
            if(AssetDatabase.WriteImportSettingsIfDirty(path))AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!tex||tex.mipmapCount!=13||tex.isDataSRGB!=colour||tex.format!=TextureFormat.BC7)
                throw new InvalidDataException("Botanical projection "+path);
            leaves.SetTexture(key,tex);
        }
        EditorUtility.SetDirty(leaves);
    }
    static Material[] Lakeside178(){
        string path=art+"Relief/LM178Tissue.png";
        var t=AssetImporter.GetAtPath(path) as TextureImporter;
        if(!t)throw new InvalidDataException(path);
        t.textureType=TextureImporterType.Default;
        t.alphaSource=TextureImporterAlphaSource.FromInput;
        t.alphaIsTransparency=false;t.sRGBTexture=false;
        t.mipmapEnabled=true;t.mipMapsPreserveCoverage=false;
        t.npotScale=TextureImporterNPOTScale.None;t.wrapMode=TextureWrapMode.Clamp;
        t.filterMode=FilterMode.Trilinear;t.anisoLevel=8;t.maxTextureSize=2048;
        t.textureCompression=TextureImporterCompression.Uncompressed;
        t.SaveAndReimport();
        var image=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!image||image.width!=1280||image.height!=1280||image.isDataSRGB||image.mipmapCount<11)
            throw new InvalidDataException("Unverified tissue atlas");
        string barkPath=art+"Relief/LM178Lenticel.png";
        var ta=AssetImporter.GetAtPath(barkPath) as TextureImporter;
        if(!ta)throw new InvalidDataException(barkPath);
        ta.textureType=TextureImporterType.Default;
        ta.alphaSource=TextureImporterAlphaSource.FromInput;
        ta.alphaIsTransparency=false;ta.sRGBTexture=false;
        ta.mipmapEnabled=true;ta.mipMapsPreserveCoverage=false;
        ta.wrapMode=TextureWrapMode.Repeat;ta.filterMode=FilterMode.Trilinear;
        ta.anisoLevel=8;ta.maxTextureSize=1024;
        ta.textureCompression=TextureImporterCompression.Uncompressed;
        ta.SaveAndReimport();
        var bark=AssetDatabase.LoadAssetAtPath<Texture2D>(barkPath);
        if(!bark||bark.width!=1024||bark.height!=1024||bark.isDataSRGB||bark.mipmapCount<11)
            throw new InvalidDataException("Unverified periderm");
        var willow=Make("Blades178");
        willow.shaderKeywords=Array.Empty<string>();
        var mats=new Material[]{willow,null,null,null,null,null};
        var words=new[]{"", "LM_ACER_178", "LM_PAD_178", "LM_PRUNUS_178","LM_BARK_178","LM_SAKURA_179"};
        var names=new[]{"Willow", "Maple", "Nelumbo", "Prunus", "Periderm", "PrunusWest"};
        for(int j=1;j<mats.Length;j++){
            string location=art+names[j]+"178.mat";
            Material species=AssetDatabase.LoadAssetAtPath<Material>(location);
            if(!species){
                species=new Material(willow);
                AssetDatabase.CreateAsset(species,location);
            }
            species.shader=willow.shader;
            species.CopyPropertiesFromMaterial(willow);
            species.EnableKeyword(words[j]);
            if(j==2)species.SetTexture("_LM178Tissue",image);
            if(j==4)species.SetTexture("_LM178Bark",bark);
            if(j==5){
                string flowerPath=art+"Relief/LM179_Sakura.png";
                var flowerImporter=(TextureImporter)AssetImporter.GetAtPath(flowerPath);
                if(!flowerImporter)throw new InvalidDataException(flowerPath);
                flowerImporter.textureType=TextureImporterType.Default;
                flowerImporter.alphaSource=TextureImporterAlphaSource.FromInput;
                flowerImporter.sRGBTexture=false;flowerImporter.alphaIsTransparency=false;
                flowerImporter.npotScale=TextureImporterNPOTScale.None;
                flowerImporter.mipmapEnabled=true;flowerImporter.mipMapsPreserveCoverage=false;
                flowerImporter.filterMode=FilterMode.Trilinear;flowerImporter.anisoLevel=8;
                flowerImporter.wrapMode=TextureWrapMode.Clamp;
                flowerImporter.textureCompression=TextureImporterCompression.Uncompressed;
                var fmt=flowerImporter.GetPlatformTextureSettings("Standalone");
                fmt.format=TextureImporterFormat.RGBA32;fmt.maxTextureSize=1024;fmt.overridden=true;
                flowerImporter.SetPlatformTextureSettings(fmt);
                if(AssetDatabase.WriteImportSettingsIfDirty(flowerPath))AssetDatabase.ImportAsset(flowerPath,ImportAssetOptions.ForceSynchronousImport);
                var atlas=AssetDatabase.LoadAssetAtPath<Texture2D>(flowerPath);
                if(!atlas||atlas.isDataSRGB||atlas.width!=1024||atlas.height!=1024||atlas.mipmapCount!=11 ||
                   atlas.format!=TextureFormat.RGBA32||!species.HasProperty("_LM179Spray"))
                   throw new InvalidDataException(flowerPath);
                species.SetTexture("_LM179Spray",atlas);
            }
            EditorUtility.SetDirty(species);
            mats[j]=species;
        }
        return mats;
    }
    static int BedFamily178(Color32 code){
        // The old leaf palette ends at 242. D02 reserves the last twelve
        // blue codes for three light levels times four sculpted sprays.
        byte tag=code.a;
        if(tag==198 && code.b>=244)return 5;
        switch(tag){
            case 187:return 0;
            case 183:return 1;
            case 185:return 2;
            case 197:case 198:case 200:return 3;
            case 199:return 4;
            default:return -1;
        }
    }
    static void ImportTextures(){
        foreach(string path in Directory.GetFiles(art).Where(p=>p.EndsWith(".hdr")||p.EndsWith(".png")||p.EndsWith(".jpg"))){
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            // These are packed scalar fields, not colour or alpha coverage.
            // In particular the independent night-light channel cannot be
            // bled into the RGB transport by alpha-to-transparency processing.
            if(path.EndsWith("LM1710Light.png")||path.EndsWith("LM1710Porcelain.png")){
                bool day=path.EndsWith("LM1710Light.png");
                var sample=AssetDatabase.LoadAssetAtPath<Texture2D>(path.Replace((char)92,'/'));
                if(t.sRGBTexture || t.alphaIsTransparency || t.mipMapsPreserveCoverage ||
                   t.mipmapEnabled==day || !sample || sample.isDataSRGB || sample.format!=TextureFormat.BC7 ||
                   sample.width!=(day?4096:1024) || sample.mipmapCount!=(day?1:11) ||
                   sample.wrapMode!=(day?TextureWrapMode.Clamp:TextureWrapMode.Repeat))
                    throw new InvalidDataException("End-bay linear texture settings: "+path);
                Debug.Log("LM1710 linear "+sample.name+" "+sample.format+" mip "+sample.mipmapCount);
                continue;
            }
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
        PlayerSettings.bundleVersion="17.10";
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
        var fountain=Make("Fountain177");
        long waterFaces=0;
        LinkMinerals(opaque);
        LinkFinish(opaque,"Finish",true);LinkFinish(opaque,"Engraving",false);
        var lakemats=Lakeside178();
        long[] familyCount=new long[lakemats.Length];
        var raceme=Make("Raceme");
        string budPath=art+"Relief/LM177_Corolla.png";
        var bloom=AssetDatabase.LoadAssetAtPath<Texture2D>(budPath);
        if(bloom==null || bloom.isDataSRGB || bloom.mipmapCount!=11 || bloom.width!=1024 || bloom.height!=1024 || bloom.format!=TextureFormat.BC7)
            throw new InvalidDataException(budPath);
        raceme.SetTexture("_LM177Corolla",bloom);
        EditorUtility.SetDirty(raceme);
        long flowerFaces=0;
        var drift=Make("Drift");
        drift.SetTexture("_LM177Layers",opaque.GetTexture("_LM177Layers"));
        drift.enableInstancing=true;
        EditorUtility.SetDirty(drift);
        var mixed=new[]{opaque,drift};
        int splitCount=0,driftCount=0;
        long driftFaces=0;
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
        lakemats[4].SetTexture("_Chips",opaque.GetTexture("_Chips"));
        EditorUtility.SetDirty(lakemats[4]);
        var blades=Make("Meadow");blades.enableInstancing=true;
        var leaves=Make("Canopy");
        leaves.SetTexture("_LM177Layers",opaque.GetTexture("_LM177Layers"));
        leaves.SetTexture("_MainTex",Load<Texture2D>("Arboretum.png"));
        LinkUnderstory(leaves);
        var glass=Make("Glazing");var lake=Make("Lake");
        glass.SetTexture("_LM177Layers",opaque.GetTexture("_LM177Layers"));
        EditorUtility.SetDirty(glass);
        RenderSettings.skybox=Make("Light");RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.457f,.534f,.63f);
        RenderSettings.fog=false;RenderSettings.reflectionIntensity=0;
        var rows178=new Dictionary<string,List<MeshRenderer>>();
        string roundPath=art+"Turn178.mat";
        Material stone=AssetDatabase.LoadAssetAtPath<Material>(roundPath);
        if(!stone){stone=new Material(opaque);AssetDatabase.CreateAsset(stone,roundPath);}
        stone.shader=opaque.shader;stone.CopyPropertiesFromMaterial(opaque);
        stone.SetFloat("_LMEdge178",1f);stone.EnableKeyword("LM_ROUND_178");
        EditorUtility.SetDirty(stone);
        string headPath=art+"Head178.mat";
        Material head=AssetDatabase.LoadAssetAtPath<Material>(headPath);
        if(!head){head=new Material(opaque);AssetDatabase.CreateAsset(head,headPath);}
        head.shader=opaque.shader;head.CopyPropertiesFromMaterial(opaque);
        head.SetFloat("_LMEdge178",1f);
        head.DisableKeyword("LM_ROUND_178");head.EnableKeyword("LM_SPHERE_178");
        EditorUtility.SetDirty(head);
        int bodies=0;
        var grove=new List<Grove.Form>();
        var scenery179=new List<Mesh>();
        var solids179=new List<MeshRenderer>();
        var roomBody1710=new Dictionary<Vector3,MeshFilter>();
        var roomDetail1710=new Dictionary<Vector3,MeshFilter>();
        var face1710=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/EndBay1710.mat");
        if(!face1710||!face1710.GetTexture("_RoomFlux")||!face1710.GetTexture("_RoomMicro")||
            face1710.GetTexture("_RoomFlux").width!=4096)
            throw new InvalidDataException("Missing end-bay texture");
        var floors178=new List<Deck178.Slab>();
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
            if(m.vertexCount>=1024 && (k<=3||k==5||k==6||k==8||k>=21&&k<=25||k==27))
                scenery179.Add(m);
            int family=-1;
            bool allDrift=false,allVine=false,hasFountain=false;
            if(k<=2){
                m.GetColors(pigments);
                if(k==1 && m.subMeshCount==1 && pigments.Count>0){
                    int species=BedFamily178(pigments[0]);
                    if(species>=0&&pigments.TrueForAll(q=>BedFamily178(q)==species)){
                        bool good=species>=2 ? m.HasVertexAttribute(VertexAttribute.Normal)
                            : m.HasVertexAttribute(VertexAttribute.TexCoord1);
                        if(good){
                            family=species;
                            familyCount[species]+=m.GetIndexCount(0)/3;
                        }
                    }
                }
                if(k==1 && (pigments[0].a==34 || pigments[0].a==192) && pigments.TrueForAll(q=>q.a==34 || q.a==192)){
                    allVine=true;
                    flowerFaces+=m.GetIndexCount(0)/3;
                }
                if(m.subMeshCount==2 && ((k==1 && pigments.Exists(Weir177.Encoded)) ||
                                              (k==2 && pigments.Exists(CampusImporter.Fountain)))){
                    hasFountain=true;
                    waterFaces+=m.GetIndexCount(1)/3;
                }else if(m.subMeshCount==2){
                    splitCount++;
                    driftFaces+=m.GetIndexCount(1)/3;
                }else if(pigments[0].a==188||pigments[0].a==189){
                    allDrift=true;
                    driftCount++;
                    driftFaces+=m.GetIndexCount(0)/3;
                }
            }
            if(k<=2 && m.bounds.min.y<.75f){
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
            int id=k==27?0:(k>=21?k-12:k);
            transforms.TryGetValue("T"+m.name,out var bytes);
            int count=bytes==null?1:bytes.Length/48;
            bool sphere=k==0&&bytes!=null&&(m.vertexCount==420||m.vertexCount==1345||m.vertexCount==901||m.vertexCount==242)
              && Mathf.Abs(m.bounds.size.x-2)<.03f&&Mathf.Abs(m.bounds.size.z-2)<.03f;
            if(sphere){
                m.GetVertices(verts);
                sphere=verts.TrueForAll(v=>Mathf.Abs(v.sqrMagnitude-1f)<.001f);
                if(sphere)bodies+=count;
            }
            if(k==26){
                if(bytes==null||bytes.Length%48!=0)throw new InvalidDataException("Missing grove transforms");
                var forms=new Matrix4x4[count];
                for(int j=0;j<count;j++){
                    var mat=Matrix4x4.identity;
                    for(int n=0;n<12;n++)mat[n/4,n%4]=BitConverter.ToSingle(bytes,j*48+n*4);
                    forms[j]=mat;
                }
                grove.Add(new Grove.Form{mesh=m,trees=forms,hull178=Volume178.Describe(m)});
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
                if(k==1&&m.name.Contains("~")){
                    string id178=m.name.Split('~')[0];
                    if(!rows178.TryGetValue(id178,out var v178))rows178[id178]=v178=new List<MeshRenderer>();
                    v178.Add(r);
                }
                if(sphere){
                    // The three welded west stones are unit spheres with
                    // their radii on the transform. Keep them on the same
                    // collision layer as the adjacent planter and curb.
                    if(m.vertexCount==242){
                        var shell=new GameObject("WestBollard179_"+j);
                        shell.transform.SetParent(parents[7],false);
                        shell.layer=15;
                        shell.transform.position=g.transform.position;
                        // A smooth sphere lets the capsule auto-step onto this knee-high stone.
                        // Keep the rendered radius and use the tested vertical-sided proxy.
                        float radius=g.transform.lossyScale.x;
                        shell.AddComponent<BoxCollider>().size=new Vector3(.405f,radius*2,.405f);
                        phys++;
                    }
                    r.sharedMaterial=head;
                    r.localBounds=new Bounds(Vector3.zero,Vector3.one*2.06f);
                }else if(k==27){
                    if(!m.HasVertexAttribute(VertexAttribute.TexCoord2))throw new InvalidDataException(m.name+" missing rim");
                    r.sharedMaterial=stone;
                }else if(family>=0)r.sharedMaterial=lakemats[family];
                else if(hasFountain)r.sharedMaterials=new[]{opaque,fountain};
                else if(k<=2 && m.subMeshCount==2)r.sharedMaterials=mixed;
                else r.sharedMaterial=k==3?glass:k==4?lake:k==5||k==6?leaves:allDrift?drift:allVine?raceme:opaque;
                if((k==23||k==24)&&m.HasVertexAttribute(VertexAttribute.TexCoord2)&&
                   m.GetVertexAttributeDimension(VertexAttribute.TexCoord2)==4&&m.HasVertexAttribute(VertexAttribute.Normal)){
                    r.sharedMaterial=face1710;
                    var list1710=k==23?roomBody1710:roomDetail1710;
                    list1710.Add(g.transform.position,g.GetComponent<MeshFilter>());
                }
                // Opaque water participates in camera depth so submerged
                // parts of the boat don't shadow the air above the surface.
                r.shadowCastingMode=(k==3||k==8||k==22||k==24)?ShadowCastingMode.Off:ShadowCastingMode.On;
                if(k==0 && bytes==null && r.sharedMaterial==opaque && m.subMeshCount==1)
                {
                    Deck178.Collect(m,r,floors178);
                    solids179.Add(r);
                }
                r.receiveShadows=k!=3&&k!=4;r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            }
        }
        }
        Debug.Log("LM178 sphere heads="+bodies+" plant beds="+rows178.Count+" clusters="+rows178.Values.Sum(v=>v.Count));
        if(panels.Count!=174)throw new InvalidDataException("Expected 87 blackboard pairs");
        if(nodes<1800||phys<20)throw new InvalidDataException("Missing geometry");
        Debug.Log("RACEME triangles="+flowerFaces);
        Debug.Log("LM178 flower families: "+string.Join(",",familyCount));
        if(familyCount[5]!=12420)throw new InvalidDataException("West cherry sprays: "+familyCount[5]);
        if(familyCount.Any(n=>n==0))Debug.LogWarning("Undispatched plant material family");
        Debug.Log("BASIN transparent faces="+waterFaces);
        if(waterFaces==0)throw new InvalidDataException("Missing fountain partition");
        Debug.Log("DRIFT mixed="+splitCount+" exclusive="+driftCount+" faces="+driftFaces);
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
        walk.SetScenery179(scenery179.ToArray());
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
            bark.SetTexture("_LM177Layers",opaque.GetTexture("_LM177Layers"));
            bark.SetTexture("_Bark",Load<Texture2D>("bark_platanus_diff_1k.jpg"));
            var stand=avatar.AddComponent<Grove>();stand.types=grove.ToArray();
            stand.decks178=floors178.ToArray();stand.solid178=opaque;
            Debug.Log("LM178 solid horizontal panels: "+floors178.Count);
            stand.canopy=bark;stand.owner=walk;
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
        var roomLens=cam.gameObject.AddComponent<RoomLens1710>();
        var commonRooms=roomBody1710.Keys.Where(pt=>roomDetail1710.ContainsKey(pt)).ToArray();
        roomLens.tile=face1710;
        roomLens.walls=commonRooms.Select(pt=>roomBody1710[pt]).ToArray();
        roomLens.fittings=commonRooms.Select(pt=>roomDetail1710[pt]).ToArray();
        Debug.Log("LM1710 end bays "+roomBody1710.Count+"+"+roomDetail1710.Count+" mirrors "+commonRooms.Length);
        var lens=cam.gameObject.AddComponent<Lens>();lens.walker=walk;lens.film=Make("Film");
        lens.depth179=cam.gameObject.AddComponent<Depth179>();
        lens.depth179.Bake(solids179,walk,opaque,Make("Depth179"));
        if(rows178.Count!=0){
            var grid=cam.gameObject.AddComponent<Bed178>();
            grid.rows=rows178.Values.Select(batch=>{
                var b=batch[0].localBounds;
                foreach(var item in batch)b.Encapsulate(item.localBounds);
                return new Bed178.Row{original=b,draws=batch.ToArray(),seasons=batch.Select(item=>int.Parse(item.GetComponent<MeshFilter>().sharedMesh.name.Split('~')[2])).ToArray()};
            }).ToArray();
            lens.islands=grid;
        }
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




