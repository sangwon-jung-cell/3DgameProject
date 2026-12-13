using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Allike.EditorTools
{
    /// <summary>
    /// 웹(WebGL) 빌드 메뉴: Allike → Build → WebGL. 결과는 프로젝트 폴더의 Builds/WebGL (git에 안 들어감).
    /// 웹 설정(창을 꽉 채우는 FullWindow 템플릿, Gzip 압축 + 압축 풀기 대비책)을 맞춘 뒤 빌드 설정의 씬(Title, Forest)을 빌드한다.
    /// 압축 풀기 대비책(decompressionFallback)이 켜져 있어 어떤 웹 서버(itch.io, 로컬 python 서버)에 올려도 열린다.
    /// 로컬에서 보려면 Builds/WebGL 폴더에서 `python3 -m http.server 8765` 후 http://localhost:8765 (파일을 직접 열면 안 됨).
    /// </summary>
    public static class WebBuildMenu
    {
        private const string OutputFolder = "Builds/WebGL";
        private const string TemplateName = "PROJECT:FullWindow";

        [MenuItem("Allike/Build/WebGL")]
        public static void BuildWebGL()
        {
            ApplyWebSettings();

            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
            {
                Debug.LogError("[WebBuild] 빌드 설정에 켜진 씬이 없습니다.");
                return;
            }

            Directory.CreateDirectory(OutputFolder);
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputFolder,
                target = BuildTarget.WebGL,
                targetGroup = BuildTargetGroup.WebGL,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"[WebBuild] {summary.result} — {summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0}초, 경고 {summary.totalWarnings} 오류 {summary.totalErrors} → {Path.GetFullPath(OutputFolder)}");
        }

        /// <summary>웹 빌드용 플레이어 설정. 빌드할 때마다 같은 값으로 맞춘다.</summary>
        private static void ApplyWebSettings()
        {
            PlayerSettings.WebGL.template = TemplateName;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.runInBackground = true;
        }
    }
}
