using System;
using NightHotel.Game.Models;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NightHotel.Game.Views
{
    [RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
    public sealed class GridCellView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private SpriteRenderer background;
        [SerializeField] private Transform buildingAnchor;
        [SerializeField] private Color emptyColor = new Color(.35f, .4f, .45f);
        [SerializeField] private Color occupiedColor = new Color(.22f, .26f, .3f);
        [SerializeField] private Color selectedColor = new Color(1f, .8f, .3f);
        [SerializeField] private Color previewColor = new Color(.4f, 1f, .6f);
        [SerializeField] private BuildingView buildingPrefab;
        private BuildingView buildingView;
        public GridCellModel Model { get; private set; }
        public event Action<GridCellModel> Clicked;

        // 每个槽位预制体可独立配置建筑表现，不需要整体房间生成器。
        public void Bind(GridCellModel model) => Bind(model, buildingPrefab);

        public void Bind(GridCellModel model, BuildingView prefab)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            Unbind();
            if (background == null) background = GetComponent<SpriteRenderer>();
            buildingPrefab = prefab; Model = model; Model.Changed += Refresh; Refresh();
        }

        private void Refresh()
        {
            background.color = Model.IsSelected ? selectedColor : Model.IsPreviewHighlighted ? previewColor :
                Model.IsEmpty ? emptyColor : occupiedColor;
            if (Model.Building == null) { ClearBuildingView(); return; }
            if (buildingView == null) buildingView = Instantiate(buildingPrefab, buildingAnchor != null ? buildingAnchor : transform, false);
            if (!ReferenceEquals(buildingView.Model, Model.Building)) buildingView.Bind(Model.Building);
        }

        // 只上报输入意图，不在 View 中扣费、建造或推进逻辑时钟。
        public void OnPointerClick(PointerEventData eventData)
        {
            if (Model != null && eventData.button == PointerEventData.InputButton.Left) Clicked?.Invoke(Model);
        }

        private void ClearBuildingView()
        {
            if (buildingView == null) return;
            buildingView.Unbind(); buildingView.gameObject.SetActive(false);
            Destroy(buildingView.gameObject); buildingView = null;
        }
        public void Unbind()
        {
            if (Model != null) Model.Changed -= Refresh;
            Model = null; ClearBuildingView();
        }
        private void OnDestroy() => Unbind();
    }
}
