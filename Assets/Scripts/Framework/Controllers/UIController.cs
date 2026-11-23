using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NightHotel.Framework
{
    public sealed class UIController : IDisposable
    {
        private readonly AssetBundleController assets;
        private readonly GameModel model;
        private readonly Transform root;
        private readonly Dictionary<string, UIView> panels = new Dictionary<string, UIView>();
        private readonly Dictionary<string, Task<UIView>> pending = new Dictionary<string, Task<UIView>>();
        private bool disposed;

        public UIController(Transform parent, AssetBundleController assets, GameModel model)
        {
            this.assets = assets; this.model = model;
            var canvas = new GameObject("UIRoot", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(parent, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 100;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            root = canvas.transform;
        }

        public async Task<T> OpenAsync<T>(string bundle, string asset) where T : UIView
        {
            if (disposed) throw new ObjectDisposedException(nameof(UIController));
            var key = bundle + "/" + asset;
            if (!panels.TryGetValue(key, out var panel) || panel == null)
            {
                if (!pending.TryGetValue(key, out var task))
                {
                    task = CreateAsync<T>(key, bundle, asset);
                    pending.Add(key, task);
                }
                panel = await task;
            }
            if (disposed) throw new ObjectDisposedException(nameof(UIController));
            if (!(panel is T typed)) throw new InvalidOperationException("UI 类型不匹配：" + key);
            panel.gameObject.SetActive(true);
            panel.transform.SetAsLastSibling();
            return typed;
        }

        private async Task<UIView> CreateAsync<T>(string key, string bundle, string asset) where T : UIView
        {
            await Task.Yield();
            GameObject instance = null;
            try
            {
                var prefab = await assets.LoadAssetAsync<GameObject>(bundle, asset);
                if (disposed) throw new ObjectDisposedException(nameof(UIController));
                instance = Object.Instantiate(prefab, root, false);
                var panel = instance.GetComponent<T>();
                if (panel == null) throw new InvalidOperationException("UI 预制体根节点缺少 View：" + asset);
                panel.Bind(model);
                panels[key] = panel;
                return panel;
            }
            catch { if (instance != null) Object.Destroy(instance); throw; }
            finally { pending.Remove(key); }
        }

        public void Close(string bundle, string asset)
        {
            if (panels.TryGetValue(bundle + "/" + asset, out var panel) && panel != null) panel.gameObject.SetActive(false);
        }

        public void Dispose()
        {
            disposed = true;
            panels.Clear();
            if (root != null) Object.Destroy(root.gameObject);
        }
    }
}
