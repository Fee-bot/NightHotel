using System;
using NightHotel.Game.Models;
using UnityEngine;

namespace NightHotel.Game.Views
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class BuildingView : MonoBehaviour
    {
        [Serializable]
        private sealed class Appearance
        {
            public BuildingType type;
            public Sprite[] levels;
            public Sprite destroyed;
        }

        [SerializeField] private SpriteRenderer body;
        [SerializeField] private Appearance[] appearances = Array.Empty<Appearance>();
        [SerializeField] private Transform progressFill; // 进度条美术原始宽度为满进度。
        [SerializeField] private Transform healthFill;
        [SerializeField] private TextMesh label;
        [SerializeField] private Color constructionTint = new Color(1, 1, 1, .45f);
        [SerializeField] private Color readyTint = Color.white;
        public BuildingModel Model { get; private set; }
        private Vector3 progressScale;
        private Vector3 healthScale;
        private bool initialized;

        private void Awake() => Initialize();
        private void Initialize()
        {
            if (initialized) return;
            initialized = true;
            if (body == null) body = GetComponent<SpriteRenderer>();
            if (progressFill != null) progressScale = progressFill.localScale;
            if (healthFill != null) healthScale = healthFill.localScale;
        }

        public void Bind(BuildingModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));
            Initialize(); Unbind(); Model = model; Model.Changed += Refresh; Refresh();
        }

        private void Refresh()
        {
            var destroyed = Model.State == BuildingState.Destroyed;
            var appearance = Array.Find(appearances, entry => entry != null && entry.type == Model.Type);
            // 无美术时保留预制体上的占位 Sprite，不在 View 中加载资源。
            if (appearance != null)
            {
                if (destroyed && appearance.destroyed != null) body.sprite = appearance.destroyed;
                else if (appearance.levels != null && appearance.levels.Length > 0)
                    body.sprite = appearance.levels[Mathf.Clamp(Math.Max(1, Model.Level) - 1, 0, appearance.levels.Length - 1)];
            }
            body.color = Model.State == BuildingState.Constructing ? constructionTint : readyTint;
            body.enabled = !destroyed || appearance?.destroyed != null;
            SetFill(progressFill, progressScale, Model.Progress, Model.IsUnderConstruction);
            SetFill(healthFill, healthScale, Model.MaxHealth > 0 ? (float)Model.Health / Model.MaxHealth : 0, Model.Type == BuildingType.Door);
            if (label != null)
            {
                var status = destroyed ? "已损毁" : Model.State == BuildingState.Constructing ? "建造中" :
                    Model.State == BuildingState.Upgrading ? "升级中" : "";
                label.text = $"{Model.Definition.DisplayName} Lv.{Math.Max(1, Model.Level)} {status}";
            }
        }

        private static void SetFill(Transform fill, Vector3 scale, float value, bool visible)
        {
            if (fill == null) return;
            fill.gameObject.SetActive(visible);
            fill.localScale = new Vector3(scale.x * Mathf.Clamp01(value), scale.y, scale.z);
        }

        public void Unbind()
        {
            if (Model != null) Model.Changed -= Refresh;
            Model = null;
        }
        private void OnDestroy() => Unbind();
    }
}
