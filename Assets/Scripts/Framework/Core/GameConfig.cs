using System;
using UnityEngine;

namespace NightHotel.Framework
{
    [CreateAssetMenu(menuName = "NightHotel/Game Config")]
    public sealed class GameConfig : ScriptableObject
    {
        [Tooltip("关闭仅用于空工程演示；正式接入 AB 后必须开启。")]
        public bool useAssetBundles;
        public string bundleDirectory = "AB";
        public string buildSelectionPanelBundle = "buildselectpanel.u3d";
        public string buildSelectionPanelAsset = "BuildSelectPanel";
        public string[] preloadBundles = Array.Empty<string>();
        [Tooltip("留空使用当前场景。Build Settings 场景使用完整路径；AB 场景必须填写完整路径。")]
        public string entryScene = "";
        public string sceneBundle = "";
        public string firstPanelBundle = "";
        public string firstPanelAsset = "";
        public string musicBundle = "";
        public string musicAsset = "";
    }
}
