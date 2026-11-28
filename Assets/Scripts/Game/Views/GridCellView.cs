using System;
using NightHotel.Game.Models;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NightHotel.Game.Views
{
    [RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
    public sealed class GridCellView : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private Transform buildingAnchor;
        [SerializeField] private BuildingView buildingPrefab;
        private BuildingView buildingView;
        public GridCellModel Model { get; private set; }
        public event Action<GridCellModel> Clicked;

        // 每个槽位预制体可独立配置建筑表现，不需要整体房间生成器。
        public void Bind(GridCellModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));
            Unbind(); Model = model; Model.Changed += Refresh; Refresh();
        }

        public void Bind(GridCellModel model, BuildingView prefab)
        {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            buildingPrefab = prefab; Bind(model);
        }

        public bool TryPlace(BuildingType type, BuildingView prefab)
        {
            if (Model == null || prefab == null) return false;
            buildingPrefab = prefab;
            return Model.TryPlace(type);
        }

        private void Refresh()
        {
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
