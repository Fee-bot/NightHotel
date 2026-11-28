using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NightHotel.Game.Models;
using NightHotel.Game.Views;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace NightHotel.Framework
{
    public sealed class UIController : IDisposable
    {
        private readonly AssetBundleController assets;
        private readonly GameModel model;
        private readonly GameConfig config;
        private readonly Transform root;
        private readonly Transform staging;
        private readonly Dictionary<string, UIView> panels = new Dictionary<string, UIView>();
        private readonly Dictionary<string, Task<UIView>> pending = new Dictionary<string, Task<UIView>>();
        private readonly HashSet<UIView> scenePanels = new HashSet<UIView>();
        private BuildSelectionPanelView buildSelectionPanel;
        private Transform buildSelectionAnchor;
        private Func<BuildingType, bool> buildingSelected;
        private Action buildSelectionCancelled;
        private int buildSelectionRequest;
        private bool disposed;

        public UIController(Transform parent, AssetBundleController assets, GameModel model, GameConfig config)
        {
            this.assets = assets; this.model = model; this.config = config;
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
        }

        public void ShowBuildSelectionPanel(Transform anchor, Func<BuildingType, bool> onSelected, Action onCancelled)
        {
            if (disposed) throw new ObjectDisposedException(nameof(UIController));
            if (anchor == null) throw new ArgumentNullException(nameof(anchor));
            if (onSelected == null) throw new ArgumentNullException(nameof(onSelected));
            if (string.IsNullOrWhiteSpace(config.buildSelectionPanelBundle) || string.IsNullOrWhiteSpace(config.buildSelectionPanelAsset))
            {
                Debug.LogError("建造选择面板的 AB 包名或资源名未配置。");
                return;
            }
            buildSelectionAnchor = anchor;
            buildingSelected = onSelected;
            buildSelectionCancelled = onCancelled;
            _ = OpenBuildSelectionPanelAsync(++buildSelectionRequest);
        }

        private async Task OpenBuildSelectionPanelAsync(int request)
        {
            try
            {
                await OpenAsync<BuildSelectionPanelView>(config.buildSelectionPanelBundle, config.buildSelectionPanelAsset,
                    panel =>
                    {
                        BindBuildSelectionPanel(panel);
                        panel.SetAnchor(buildSelectionAnchor);
                    },
                    () => !disposed && request == buildSelectionRequest && buildSelectionAnchor != null);
            }
            catch (Exception exception)
            {
                if (!disposed && request == buildSelectionRequest)
                    Debug.LogError($"建造选择面板加载失败，可再次点击格子重试（{config.buildSelectionPanelBundle}/{config.buildSelectionPanelAsset}）：{exception}");
            }
        }

        private void BindBuildSelectionPanel(BuildSelectionPanelView panel)
        {
            if (buildSelectionPanel == panel) return;
            UnbindBuildSelectionPanel();
            buildSelectionPanel = panel;
            panel.BuildingSelected += HandleBuildingSelected;
            panel.Cancelled += HandleBuildSelectionCancelled;
        }

        private void HandleBuildingSelected(BuildingType type)
        {
            if (buildingSelected != null && buildingSelected(type)) CloseBuildSelectionPanel();
        }

        private void HandleBuildSelectionCancelled()
        {
            var cancelled = buildSelectionCancelled;
            CloseBuildSelectionPanel();
            cancelled?.Invoke();
        }

        public void CloseBuildSelectionPanel(Func<BuildingType, bool> owner = null)
        {
            if (owner != null && buildingSelected != owner) return;
            ++buildSelectionRequest;
            buildSelectionAnchor = null;
            buildingSelected = null;
            buildSelectionCancelled = null;
            if (buildSelectionPanel != null) buildSelectionPanel.Close();
        }

        private void UnbindBuildSelectionPanel()
        {
            if (buildSelectionPanel == null) return;
            buildSelectionPanel.BuildingSelected -= HandleBuildingSelected;
            buildSelectionPanel.Cancelled -= HandleBuildSelectionCancelled;
            buildSelectionPanel = null;
        }

        public async Task<T> OpenAsync<T>(string bundle, string asset, Action<T> beforeShow = null, Func<bool> shouldShow = null) where T : UIView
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

        public void Close(string bundle, string asset)
        {
            if (panels.TryGetValue(bundle + "/" + asset, out var panel) && panel != null) panel.Close();
        }

        public void Close(UIView panel)
        {
            if (!disposed && panel != null && scenePanels.Contains(panel)) panel.Close();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            CloseBuildSelectionPanel();
            UnbindBuildSelectionPanel();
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
        }
    }
}
