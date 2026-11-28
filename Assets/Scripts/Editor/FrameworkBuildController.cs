using System.IO;
using NightHotel.Framework;
using UnityEditor;
using UnityEngine;

namespace NightHotel.Editor
{
    public static class FrameworkBuildController
    {
        [MenuItem("NightHotel/Create Game Config")]
        private static void CreateConfig()
        {
            const string path = "Assets/Resources/GameConfig.asset";
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(path);
            if (config == null)
            {
                Directory.CreateDirectory("Assets/Resources");
                AssetDatabase.Refresh();
                config = ScriptableObject.CreateInstance<GameConfig>();
                AssetDatabase.CreateAsset(config, path);
                AssetDatabase.SaveAssets();
            }
            Selection.activeObject = config;
            EditorGUIUtility.PingObject(config);
        }

        [MenuItem("NightHotel/Build AssetBundles (Active Target)")]
        private static void BuildBundles()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Resources/GameConfig.asset");
            var directory = config != null ? config.bundleDirectory : "AB";
            if (string.IsNullOrWhiteSpace(directory) || directory.Contains("..") || Path.IsPathRooted(directory))
            {
                ReportFailure("AB 目录必须是项目根目录内的相对目录。");
                return;
            }
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
            if (string.IsNullOrWhiteSpace(projectRoot))
            {
                ReportFailure("无法确定 Unity 项目根目录。");
                return;
            }
            var output = Path.GetFullPath(Path.Combine(projectRoot, directory));
            var rootPrefix = Path.GetFullPath(projectRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!output.StartsWith(rootPrefix, System.StringComparison.OrdinalIgnoreCase))
            {
                ReportFailure("AB 输出目录必须位于项目根目录内。");
                return;
            }
            var bundleNames = AssetDatabase.GetAllAssetBundleNames();
            if (bundleNames == null || bundleNames.Length == 0)
            {
                ReportFailure("没有已标记 AssetBundle 的资源。请先为面板预制体设置 AB 标签，再重新构建。");
                return;
            }
            try
            {
                if (Directory.Exists(output))
                {
                    try { Directory.Delete(output, true); }
                    catch (System.Exception exception)
                    {
                        throw new System.IOException("无法清理旧 AB 输出目录，已取消构建：" + output + "。" + exception.Message, exception);
                    }
                }
                Directory.CreateDirectory(output);
                var manifest = BuildPipeline.BuildAssetBundles(output, BuildAssetBundleOptions.ChunkBasedCompression, EditorUserBuildSettings.activeBuildTarget);
                if (manifest == null) throw new System.InvalidOperationException("Unity 未生成 AssetBundleManifest；请检查 Console 中的构建错误和资源标签。");
                AssetDatabase.Refresh();
                Debug.Log("AB 构建完成（仅用于当前目标平台）：" + output + "；资源包：" + string.Join(", ", manifest.GetAllAssetBundles()));
                EditorUtility.DisplayDialog("AssetBundle 构建完成", "目标平台：" + EditorUserBuildSettings.activeBuildTarget + "\n输出位置：" + output, "确定");
            }
            catch (System.Exception exception)
            {
                ReportFailure("AssetBundle 构建失败：" + exception.Message);
                Debug.LogException(exception);
            }
        }

        private static void ReportFailure(string message)
        {
            Debug.LogError(message);
            EditorUtility.DisplayDialog("AssetBundle 构建失败", message, "确定");
        }
    }
}
