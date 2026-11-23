using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightHotel.Framework
{
    public sealed class SceneController
    {
        private readonly AssetBundleController assets;
        private bool loading;
        public SceneController(AssetBundleController assets) { this.assets = assets; }

        public async Task EnterAsync(string scenePath, string bundle = "")
        {
            if (loading) throw new InvalidOperationException("场景切换正在进行。");
            loading = true;
            try
            {
                if (!string.IsNullOrWhiteSpace(bundle))
                {
                    var sceneBundle = await assets.LoadBundleAsync(bundle);
                    if (!sceneBundle.GetAllScenePaths().Contains(scenePath))
                        throw new InvalidOperationException("AB 不包含场景：" + scenePath);
                }
                if (string.IsNullOrWhiteSpace(scenePath)) return;
                if (!string.IsNullOrWhiteSpace(bundle) || SceneManager.GetActiveScene().path != scenePath)
                    await UnityAsync.Wait(SceneManager.LoadSceneAsync(scenePath, LoadSceneMode.Single));
            }
            finally { loading = false; }
        }
    }
}
