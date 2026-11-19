using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SkipRun.EditorTools
{
    // WebGL ビルド(T-22、02_design 6.7「配布先ごとのビルド」)。
    // メニューか、バッチモードの -executeMethod で使う。出力先は環境変数 BUILD_OUT で変えられる
    public static class SkipRunBuild
    {
        // YouTube Playables 用(itch.io でも使える):圧縮なし、専用テンプレート
        [MenuItem("SkipRun/Build WebGL")]
        public static void BuildWebGL()
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // Playables は Unity の圧縮に未対応
            PlayerSettings.WebGL.template = "PROJECT:FlipRun";                       // ウィンドウいっぱいに表示する(NFR-11)
            Build("Builds/WebGL");
        }

        // unityroom 用:unityroom の必須要件で Gzip 圧縮。ページは unityroom が用意する
        // スコアランキングの送信を入れる(RANK-02)。キーのファイルがなければビルドしない(RANK-03)
        [MenuItem("SkipRun/Build WebGL (unityroom)")]
        public static void BuildUnityroom()
        {
            const string keyPath = "Assets/_Project/Resources/unityroom_hmac.txt";
            if (!File.Exists(keyPath) || string.IsNullOrWhiteSpace(File.ReadAllText(keyPath)))
            {
                Debug.LogError($"[Build] unityroom の HMAC 認証用キーがありません。unityroom の「APIキー」画面のキーを {keyPath} に保存してください");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.template = "PROJECT:FlipRun";
            Build("Builds/unityroom", "UNITYROOM");
        }

        static void Build(string defaultOutput, params string[] defines)
        {
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.nameFilesAsHashes = false;                          // ファイル名は英数字と . - _ だけ(ST-9)
            PlayerSettings.WebGL.dataCaching = false;                                // IndexedDB にキャッシュしない(NFR-12)
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL, ManagedStrippingLevel.High); // サイズを減らす(R5)
            PlayerSettings.productName = "FLIP RUN";
            // Unity Personal では起動時のロゴを消せない(リスク R3)。紙の色の背景に暗いロゴにして、世界観から浮かないようにする
            PlayerSettings.SplashScreen.backgroundColor = new Color(0xFB / 255f, 0xF7 / 255f, 0xEE / 255f);
            PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.DarkOnLight;

            string output = System.Environment.GetEnvironmentVariable("BUILD_OUT");
            if (string.IsNullOrEmpty(output)) output = Path.GetFullPath(defaultOutput);

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None, // Development Build はオフ
                extraScriptingDefines = defines,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"[Build] {summary.result} {summary.totalSize / 1024f / 1024f:F1} MB, {summary.totalTime.TotalSeconds:F0} 秒 → {output}");

            if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
