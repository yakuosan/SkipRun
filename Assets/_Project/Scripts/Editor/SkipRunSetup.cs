using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SkipRun.EditorTools
{
    // メニュー「SkipRun > Setup Project」で WebGL 設定とゲームシーンをまとめて用意する
    public static class SkipRunSetup
    {
        const string ScenePath = "Assets/_Project/Scenes/Game.unity";

        [MenuItem("SkipRun/Setup Project")]
        static void SetupProject()
        {
            ApplyPlayerSettings();
            CreateGameScene();
        }

        [MenuItem("SkipRun/Apply WebGL Settings Only")]
        static void ApplyPlayerSettings()
        {
            // YouTube Playables は Unity の gzip / brotli 圧縮に未対応
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
            PlayerSettings.productName = "FLIP RUN";
            AssetDatabase.SaveAssets();
            Debug.Log("[SkipRun] WebGL 設定を適用しました(圧縮なし / 540x960)");
        }

        static void CreateGameScene()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("SkipRun", "Game シーンは既にあります。作り直しますか?", "作り直す", "やめる"))
            {
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.gameObject.AddComponent<AudioListener>();

            new GameObject("GameManager").AddComponent<GameManager>();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log($"[SkipRun] {ScenePath} を作成し、ビルド対象に設定しました");
        }
    }
}
