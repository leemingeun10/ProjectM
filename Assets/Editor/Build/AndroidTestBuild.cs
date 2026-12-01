using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Game.Editor.Build
{
    // The phone test builds, signed with Unity's debug key, never uploaded to a store:
    // a release APK (no development build, no profiler, no diagnostics) and a development APK
    // (profiler connection on, 설정 > 진단). Output: Builds/Android (outside version control).
    // The build always runs as the player would: no verify save, default profile, development
    // environment (those are editor-only switches; see SaveLocation / OnlineService).
    public static class AndroidTestBuild
    {
        public const string PackageName = "com.mingeunji.geomro";
        public const string OutputDirectory = "Builds/Android";

        // Raise VersionCode by one for every APK handed to a phone, so it installs over the last
        // one (same package, same debug key) and keeps the device save.
        public const string Version = "0.2.0";
        public const int VersionCode = 2;

        public static string LastReport { get; private set; } = "";

        // Player settings for the test build. The minimum API level is left at Unity's default.
        [MenuItem("Tools/Build/안드로이드 테스트 빌드 설정")]
        public static string Configure()
        {
            NamedBuildTarget android = NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(android, PackageName);
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            // Plain Activity entry point. GameActivity pulls in the games-activity prefab package,
            // whose CMake glue step runs a generated batch file that fails on this PC (paths with
            // spaces / a non-ASCII user folder); the game does not need GameActivity.
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
            // Debug-key signing: no keystore of our own.
            PlayerSettings.Android.useCustomKeystore = false;
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.Android.bundleVersionCode = VersionCode;
            AssetDatabase.SaveAssets();
            return Describe();
        }

        public static string Describe()
        {
            NamedBuildTarget android = NamedBuildTarget.Android;
            return $"패키지 {PlayerSettings.GetApplicationIdentifier(android)}, 백엔드 {PlayerSettings.GetScriptingBackend(android)}, "
                + $"아키텍처 {PlayerSettings.Android.targetArchitectures}, 방향 {PlayerSettings.defaultInterfaceOrientation}, "
                + $"최소 API {PlayerSettings.Android.minSdkVersion}, 대상 API {PlayerSettings.Android.targetSdkVersion}, "
                + $"자체 키스토어 {PlayerSettings.Android.useCustomKeystore}, 제품 {PlayerSettings.productName} {PlayerSettings.bundleVersion} (코드 {PlayerSettings.Android.bundleVersionCode})";
        }

        // Gradle keeps its cache under the user's home by default. When the Windows user name is not
        // ASCII (C:\Users\신), the native (prefab/CMake) step writes a batch file that cmd.exe
        // cannot read and the build fails ("'rogram' is not recognized ..."). The cache is moved to
        // an ASCII path for this editor process only; the PC's environment is not changed.
        public const string GradleUserHome = @"D:\ProjectM_Gradle";

        [MenuItem("Tools/Build/안드로이드 APK 만들기 (일반)")]
        public static void BuildRelease() => Build(development: false);

        [MenuItem("Tools/Build/안드로이드 APK 만들기 (개발, 진단 포함)")]
        public static void BuildDevelopment() => Build(development: true);

        // geomro-0.2.0.apk / geomro-0.2.0-dev.apk
        public static string FileNameFor(string version, bool development)
            => $"geomro-{version}{(development ? "-dev" : "")}.apk";

        public static BuildOptions OptionsFor(bool development)
            => development ? BuildOptions.Development | BuildOptions.ConnectWithProfiler : BuildOptions.None;

        public static void Build(bool development)
        {
            Configure();
            string home = Environment.GetEnvironmentVariable("GRADLE_USER_HOME") ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!IsAscii(home))
            {
                Directory.CreateDirectory(GradleUserHome);
                Environment.SetEnvironmentVariable("GRADLE_USER_HOME", GradleUserHome);
                Debug.Log("[Build] GRADLE_USER_HOME=" + GradleUserHome + " (사용자 폴더 경로에 ASCII가 아닌 문자가 있어 옮김)");
            }
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory(OutputDirectory);
            string path = Path.Combine(OutputDirectory, FileNameFor(PlayerSettings.bundleVersion, development));
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = OptionsFor(development),
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            LastReport = (development ? "개발 빌드, " : "일반 빌드, ") + Summarize(report, scenes);
            Debug.Log("[Build] " + LastReport);
        }

        private static bool IsAscii(string s)
        {
            foreach (char c in s)
            {
                if (c > 127)
                    return false;
            }
            return true;
        }

        private static string Summarize(BuildReport report, string[] scenes)
        {
            BuildSummary s = report.summary;
            var sb = new StringBuilder();
            long fileSize = File.Exists(s.outputPath) ? new FileInfo(s.outputPath).Length : -1;
            sb.AppendLine($"결과 {s.result}, 경로 {s.outputPath}, APK 파일 {(fileSize < 0 ? "없음" : (fileSize / 1048576.0).ToString("0.0") + "MB")}, "
                + $"보고서 크기 {s.totalSize / 1048576.0:0.0}MB, 시간 {s.totalTime:hh\\:mm\\:ss}, 경고 {s.totalWarnings}, 오류 {s.totalErrors}");
            sb.AppendLine("씬: " + string.Join(", ", scenes));
            var warnings = new List<string>();
            foreach (BuildStep step in report.steps)
            {
                foreach (BuildStepMessage m in step.messages)
                {
                    if (m.type == LogType.Warning || m.type == LogType.Error)
                        warnings.Add($"[{m.type}] {m.content.Split('\n')[0]}");
                }
            }
            sb.AppendLine($"경고/오류 메시지 {warnings.Count}개:");
            foreach (string w in warnings.Distinct().Take(30))
                sb.AppendLine("  " + w);
            sb.AppendLine("큰 에셋 상위 10개:");
            var assets = report.packedAssets.SelectMany(p => p.contents)
                .GroupBy(c => c.sourceAssetPath)
                .Select(g => (path: g.Key, size: g.Sum(c => (long)c.packedSize)))
                .OrderByDescending(a => a.size).Take(10);
            foreach ((string assetPath, long size) in assets)
                sb.AppendLine($"  {size / 1048576.0:0.00}MB  {assetPath}");
            return sb.ToString();
        }
    }
}
