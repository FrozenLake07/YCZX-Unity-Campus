using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class CampusPreview {
    const string scenePath="Assets/LuMing.unity";
    static CampusPreview(){
        if(Application.isBatchMode)return;
        EditorApplication.delayCall+=Initialize;
        EditorSceneManager.sceneOpened+=(s,m)=>EditorApplication.delayCall+=Light;
        EditorApplication.playModeStateChanged+=m=>{
            if(m==PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall+=Light;
        };
    }
    static void Initialize(){
        if(EditorApplication.isPlayingOrWillChangePlaymode)return;
        var active=SceneManager.GetActiveScene();
        if(!SessionState.GetBool("LuMing.Opened",false)){
            SessionState.SetBool("LuMing.Opened",true);
            if(SceneManager.sceneCount==1 && active.isLoaded && string.IsNullOrEmpty(active.path)
               && !active.isDirty && active.rootCount<=2 && AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath)){
                EditorSceneManager.OpenScene(scenePath);
            }
        }
        Light();
    }
    static void Light(){
        if(EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().path!=scenePath)return;
        var controller=Object.FindObjectOfType<Walk>();
        if(!controller||!controller.key)return;
        Shader.SetGlobalTexture("_Azure",controller.azure);
        Shader.SetGlobalTexture("_Evening",controller.evening);
        Shader.SetGlobalFloat("_LMRange",352f);
        Shader.SetGlobalFloat("_LMQuality",2f);
        Shader.SetGlobalFloat("_Dusk",0);
        foreach(string arg in new[]{"_LMNight","_LMCloud","_LMMist","_LMWet","_LMSnow","_LMLit"}) Shader.SetGlobalFloat(arg,0);
        Shader.SetGlobalFloat("_LMSeason",1);Shader.SetGlobalFloat("_LMOrb",1);
        Shader.SetGlobalFloat("_MirrorReady",0);
        Shader.SetGlobalVector("_Solar",-controller.key.transform.forward);
        SceneView.RepaintAll();
    }
    [MenuItem("鹿鸣路/打开漫游场景")]
    static void Open(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
        EditorSceneManager.OpenScene(scenePath);Light();
    }
}
