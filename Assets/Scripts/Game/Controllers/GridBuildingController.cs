using System;
using NightHotel.Game.Models;
using NightHotel.Framework;
using NightHotel.Game.Views;
using UnityEngine;

namespace NightHotel.Game.Controllers
{
    public sealed class GridBuildingController : GameSceneView
    {
        [SerializeField] private BuildingView nailTurretPrefab;
        [SerializeField] private BuildingView coldLampPrefab;
        [SerializeField] private BuildingView repairBoxPrefab;
        [SerializeField] private BuildingView amplifierPrefab;
        private GameController game;
        private GridCellView[] cells;
        private GridCellModel selectedCell;
        private GridCellView selectedCellView;

        public override void OnGameReady(GameController gameController)
        {
            game = gameController;
            cells = GetComponentsInChildren<GridCellView>(true);
            foreach (var cell in cells)
            {
                cell.Bind(new GridCellModel(SlotType.Interior));
                cell.Clicked += HandleCellClicked;
            }
        }

        private void Update()
        {
            if (cells == null) return;
            foreach (var cell in cells)
                if (cell != null && cell.Model?.Building != null)
                    cell.Model.Building.Advance(Time.deltaTime);
        }

        private void HandleCellClicked(GridCellModel model)
        {
            if (!model.IsEmpty) return;
            selectedCell = model;
            selectedCellView = null;
            foreach (var cell in cells)
                if (cell != null && ReferenceEquals(cell.Model, model)) { selectedCellView = cell; break; }
            if (selectedCellView == null) return;
            game.UI.ShowBuildSelectionPanel(selectedCellView.transform, PlaceSelected, CancelSelection);
        }

        private bool PlaceSelected(BuildingType type)
        {
            var prefab = type == BuildingType.NailTurret ? nailTurretPrefab :
                type == BuildingType.ColdLamp ? coldLampPrefab :
                type == BuildingType.RepairBox ? repairBoxPrefab :
                type == BuildingType.Amplifier ? amplifierPrefab : null;
            if (selectedCell == null || selectedCellView == null || !selectedCellView.TryPlace(type, prefab)) return false;
            selectedCell = null;
            selectedCellView = null;
            return true;
        }

        private void CancelSelection()
        {
            selectedCell = null;
            selectedCellView = null;
        }

        private void OnDestroy()
        {
            if (game != null && game.UI != null) game.UI.CloseBuildSelectionPanel(PlaceSelected);
            if (cells == null) return;
            foreach (var cell in cells)
            {
                if (cell == null) continue;
                cell.Clicked -= HandleCellClicked;
                cell.Unbind();
            }
        }
    }
}
