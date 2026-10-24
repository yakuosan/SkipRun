using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SkipRun.EditorTools
{
    // WebGL ビルド(T-22)。メニュー「SkipRun > Build WebGL」か、バッチモードの -executeMethod で使う。
    // 出力先は Builds/WebGL(環境変数 BUILD_OUT で変えられる)
    public static class SkipRunBuild
    {
        [MenuItem("SkipRun/Build WebGL")]
        public static void BuildWebGL()
        {
            // YouTube Playables の要件に合わせる(02_design、04_platform_requirements)
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; // Unity の圧縮は未対応
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.nameFilesAsHashes = false;                          // ファイル名は英数字と . - _ だけ(ST-9)
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.WebGL, ManagedStrippingLevel.High); // サイズを減らす(R5)
            PlayerSettings.productName = "FLIP RUN";
            PlayerSettings.WebGL.template = "PROJECT:FlipRun";                       // ウィンドウいっぱいに表示する(NFR-11)
            PlayerSettings.WebGL.dataCaching = false;                                // IndexedDB にキャッシュしない(NFR-12)
            // Unity Personal では起動時のロゴを消せない(リスク R3)。紙の色の背景に暗いロゴにして、世界観から浮かないようにする
            PlayerSettings.SplashScreen.backgroundColor = new Color(0xFB / 255f, 0xF7 / 255f, 0xEE / 255f);
            PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.DarkOnLight;

            string output = System.Environment.GetEnvironmentVariable("BUILD_OUT");
            if (string.IsNullOrEmpty(output)) output = Path.GetFullPath("Builds/WebGL");

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"[Build] {summary.result} {summary.totalSize / 1024f / 1024f:F1} MB, {summary.totalTime.TotalSeconds:F0} 秒 → {output}");

            if (Application.isBatchMode) EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
