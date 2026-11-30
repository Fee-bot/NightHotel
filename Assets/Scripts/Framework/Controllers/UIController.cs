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
        public static UIController Instance { get; private set; }
        internal static void ResetInstance() { Instance = null; }
        private readonly AssetBundleController assets;
        private readonly GameModel model;
        private readonly Transform root;
        private readonly Transform staging;
        private readonly Dictionary<string, UIView> panels = new Dictionary<string, UIView>();
        private readonly Dictionary<string, Task<UIView>> pending = new Dictionary<string, Task<UIView>>();
        private readonly HashSet<UIView> scenePanels = new HashSet<UIView>();
        private bool disposed;

        public UIController(Transform parent, AssetBundleController assets, GameModel model)
        {
            if (Instance != null) throw new InvalidOperationException("UIController 单例已存在。");
            this.assets = assets; this.model = model;
            var canvas = new GameObject("UIRoot", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(parent, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.GetComponent<Canvas>().sortingOrder = 100;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            root = canvas.transform;
            var inactiveRoot = new GameObject("UICreationRoot");
            inactiveRoot.transform.SetParent(parent, false);
            inactiveRoot.SetActive(false);
            staging = inactiveRoot.transform;
            Instance = this;
        }

        public async Task<T> ShowPanel<T>(string bundle, string asset, Action<T> beforeShow = null, Func<bool> shouldShow = null) where T : UIView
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
            if (shouldShow != null && !shouldShow()) return typed;
            beforeShow?.Invoke(typed);
            if (disposed) throw new ObjectDisposedException(nameof(UIController));
            if (shouldShow != null && !shouldShow()) return typed;
            panel.transform.SetAsLastSibling();
            panel.Show();
            return typed;
        }

        public void Open(UIView panel)
        {
            if (disposed) throw new ObjectDisposedException(nameof(UIController));
            if (panel == null) throw new ArgumentNullException(nameof(panel));
            if (scenePanels.Add(panel)) panel.Bind(model);
            panel.transform.SetAsLastSibling();
            panel.Show();
        }

        private async Task<UIView> CreateAsync<T>(string key, string bundle, string asset) where T : UIView
        {
            await Task.Yield();
            GameObject instance = null;
            try
            {
                var prefab = await assets.LoadAssetAsync<GameObject>(bundle, asset);
                if (disposed) throw new ObjectDisposedException(nameof(UIController));
                // 在未激活父节点下创建，避免预制体提前触发 OnEnable。
                instance = Object.Instantiate(prefab, staging, false);
                instance.SetActive(false);
                instance.transform.SetParent(root, false);
                var panel = instance.GetComponent<T>();
                if (panel == null) throw new InvalidOperationException("UI 预制体根节点缺少 View：" + asset);
                panel.Bind(model);
                panels[key] = panel;
                return panel;
            }
            catch { if (instance != null) Object.Destroy(instance); throw; }
            finally { pending.Remove(key); }
        }

        public void ClosePanel(string bundle, string asset)
        {
            if (disposed || string.IsNullOrWhiteSpace(bundle) || string.IsNullOrWhiteSpace(asset)) return;
            if (panels.TryGetValue(bundle + "/" + asset, out var panel) && panel != null) panel.Close();
        }

        public void ClosePanel(UIView panel)
        {
            if (disposed || panel == null) return;
            if (scenePanels.Contains(panel) || panels.ContainsValue(panel)) panel.Close();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var panel in panels.Values)
            {
                if (panel == null) continue;
                try { panel.Close(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
            foreach (var panel in scenePanels)
            {
                if (panel == null) continue;
                try { panel.Close(); }
                catch (Exception exception) { Debug.LogException(exception); }
            }
            panels.Clear();
            scenePanels.Clear();
            if (root != null) Object.Destroy(root.gameObject);
            if (staging != null) Object.Destroy(staging.gameObject);
            if (Instance == this) Instance = null;
        }
    }
}
