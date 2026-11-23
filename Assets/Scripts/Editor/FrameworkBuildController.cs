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
            var directory = config != null ? config.bundleDirectory : "AssetBundles";
            if (string.IsNullOrWhiteSpace(directory) || directory.Contains("..") || Path.IsPathRooted(directory))
                throw new System.ArgumentException("AB 目录必须是 StreamingAssets 内的相对目录。");
            var output = Path.Combine(Application.streamingAssetsPath, directory);
            Directory.CreateDirectory(output);
            var manifest = BuildPipeline.BuildAssetBundles(output, BuildAssetBundleOptions.ChunkBasedCompression, EditorUserBuildSettings.activeBuildTarget);
            if (manifest == null) throw new System.InvalidOperationException("AB 构建失败，请检查 Console。");
            AssetDatabase.Refresh();
            Debug.Log("AB 构建完成（仅用于当前目标平台）：" + output);
        }
    }
}
