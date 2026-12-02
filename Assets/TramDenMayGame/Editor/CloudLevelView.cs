using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class CloudLevelView
{
    const string Level = "Assets/TramDenMayGame/Scenes/DaoNoi.unity";
    const string Shown = "CloudTrail.LevelView.1";
    static CloudLevelView() { EditorApplication.delayCall += ShowOnce; }
    static void ShowOnce()
    {
        if (SessionState.GetBool(Shown,false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        var current=SceneManager.GetActiveScene();
        if (current.path!="" && current.path!=Level && current.path!="Assets/Scenes/SampleScene.unity") return;
        Show();
    }
    [MenuItem("Tools/Tram Den May/Mo man choi")]
    public static void Show()
    {
        var scene=SceneManager.GetSceneByPath(Level);
        if (!scene.isLoaded) {
            bool keep=Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty);
            scene=EditorSceneManager.OpenScene(Level,keep?OpenSceneMode.Additive:OpenSceneMode.Single);
        }
        SceneManager.SetActiveScene(scene);
        var roots=scene.GetRootGameObjects();
        if (!roots.Any(r=>r.name=="Địa hình")) {
            string[] names={"Phong cảnh","Địa hình","Nhân vật","Vật phẩm","Cờ và hải đăng"};
            var groups=names.Select(n=>new GameObject(n).transform).ToArray();
            foreach(var root in roots) {
                var piece=root.GetComponent<CloudPiece>();
                if(!piece) continue;
                int i=0;
                switch(piece.kind) {
                    case CloudPiece.Kind.Island: i=1; break;
                    case CloudPiece.Kind.Fox: i=2; break;
                    case CloudPiece.Kind.Coin: case CloudPiece.Kind.Prism: i=3; break;
                    case CloudPiece.Kind.Flag: case CloudPiece.Kind.Beacon: i=4; break;
                }
                piece.transform.SetParent(groups[i],true);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        if(SceneManager.sceneCount>1) EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(Level);
        var view=SceneView.lastActiveSceneView ?? EditorWindow.GetWindow<SceneView>();
        view.in2DMode=true;
        view.LookAtDirect(new Vector3(4,1,0),Quaternion.identity,8);
        var fox=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<CloudPiece>()).FirstOrDefault(p=>p.kind==CloudPiece.Kind.Fox);
        if(fox) { Selection.activeGameObject=fox.gameObject; EditorGUIUtility.PingObject(fox.gameObject); }
        view.Focus(); view.Repaint();
        SessionState.SetBool(Shown,true);
    }
}
