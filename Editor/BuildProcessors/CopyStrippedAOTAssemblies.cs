// Copyright 2026 Code Philosophy
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using HybridCLR.Utils;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HybridCLR.BuildProcessors
{
    internal class CopyStrippedAOTAssemblies : IPostprocessBuildWithReport, IPreprocessBuildWithReport
    {

        public int callbackOrder => 0;

        public static string GetStripAssembliesDir(BuildTarget target)
        {
            string projectDir = SettingsUtil.ProjectDir;
            string stripAssembliesDir;
            switch (target)
            {
            case BuildTarget.StandaloneWindows:
            case BuildTarget.StandaloneWindows64:
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/WinPlayerBuildProgram/ManagedStripped";
                break;
            case BuildTarget.StandaloneLinux64:
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/LinuxPlayerBuildProgram/ManagedStripped";
                break;
            case BuildTarget.WSAPlayer:
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/UWPPlayerBuildProgram/ManagedStripped";
                break;
            case BuildTarget.Android:
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/Android/ManagedStripped";
                break;
#if TUANJIE_2022_3_OR_NEWER
            case BuildTarget.HMIAndroid:
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/HMIAndroid/ManagedStripped";
                break;
#endif
            case BuildTarget.iOS:
#if UNITY_TVOS
            case BuildTarget.tvOS:
#endif
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/iOS/ManagedStripped";
                break;
#if UNITY_VISIONOS
            case BuildTarget.VisionOS:
#if UNITY_6000_0_OR_NEWER
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/VisionOS/ManagedStripped";
                break;
#else
                    stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/iOS/ManagedStripped";
                    break;
#endif
#endif
            case BuildTarget.WebGL:
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/WebGL/ManagedStripped";
                break;
            case BuildTarget.StandaloneOSX:
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/MacStandalonePlayerBuildProgram/ManagedStripped";
                break;
            case BuildTarget.PS4:
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/PS4PlayerBuildProgram/ManagedStripped";
                break;
            case BuildTarget.PS5:
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/PS5PlayerBuildProgram/ManagedStripped";
                break;
            case BuildTarget.GameCoreXboxOne:
            case BuildTarget.GameCoreXboxSeries:
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/GameCorePlayerBuildProgram/ManagedStripped";
                break;
#if UNITY_WEIXINMINIGAME
            case BuildTarget.WeixinMiniGame:
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/WeixinMiniGame/ManagedStripped";
                break;
#endif
#if UNITY_OPENHARMONY
            case BuildTarget.OpenHarmony:
                stripAssembliesDir = $"{projectDir}/Library/Bee/artifacts/OpenHarmonyPlayerBuildProgram/ManagedStripped";
                break;
#endif
            default:
                return "";
            }
#if UNITY_6000_7_OR_NEWER
            // Unity 6.7 writes linker output to ManagedStripped/{arch.DisplayName}.
            // Discover the actual output instead of duplicating Bee's platform architecture mapping.
            if (!Directory.Exists(stripAssembliesDir))
            {
                return "";
            }
            var architectureDirs = System.Array.FindAll(Directory.GetDirectories(stripAssembliesDir),
                dir => Directory.GetFiles(dir, "*.dll").Length > 0);
            if (architectureDirs.Length == 0)
            {
                return "";
            }
            System.Array.Sort(architectureDirs, System.StringComparer.Ordinal);
            if (architectureDirs.Length > 1)
            {
                Debug.LogWarning($"[CopyStrippedAOTAssemblies] Multiple stripped assembly architectures found for {target}. Using {architectureDirs[0]}");
            }
            return architectureDirs[0];
#else
            return stripAssembliesDir;
#endif
        }

        public static void CopyStripDlls(string srcStripDllPath, BuildTarget target)
        {
            if (!SettingsUtil.Enable)
            {
                Debug.Log($"[CopyStrippedAOTAssemblies] disabled");
                return;
            }
            Debug.Log($"[CopyStrippedAOTAssemblies] CopyScripDlls. src:{srcStripDllPath} target:{target}");

            var dstPath = SettingsUtil.GetAssembliesPostIl2CppStripDir(target);

            Directory.CreateDirectory(dstPath);

            foreach (var fileFullPath in Directory.GetFiles(srcStripDllPath, "*.dll"))
            {
                var file = Path.GetFileName(fileFullPath);
                Debug.Log($"[CopyStrippedAOTAssemblies] copy strip dll {fileFullPath} ==> {dstPath}/{file}");
                File.Copy($"{fileFullPath}", $"{dstPath}/{file}", true);
            }
        }

        public void OnPostprocessBuild(BuildReport report)
        {
            BuildTarget target = report.summary.platform;
            string srcStripDllPath = GetStripAssembliesDir(target);
            if (!string.IsNullOrEmpty(srcStripDllPath) && Directory.Exists(srcStripDllPath))
            {
                CopyStripDlls(srcStripDllPath, target);
            }
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            BuildTarget target = report.summary.platform;
            var dstPath = SettingsUtil.GetAssembliesPostIl2CppStripDir(target);
            DirectoryUtil.RecreateDir(dstPath);
        }
    }
}
