using System;
using NightHotel.Game.Models;
using NightHotel.Framework;
using NightHotel.Game.Views;
using UnityEngine;

namespace NightHotel.Game.Controllers
{
    public sealed class GridBuildingController : GameSceneView
    {
        public static GridBuildingController Instance { get; private set; }
        [SerializeField] private BuildingView nailTurretPrefab;
        [SerializeField] private BuildingView coldLampPrefab;
        [SerializeField] private BuildingView repairBoxPrefab;
        [SerializeField] private BuildingView amplifierPrefab;
        private GameController game;
        private GridCellView[] cells;
        private GridCellModel selectedCell;
        private GridCellView selectedCellView;
        private int selectionRequest;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Instance = null; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        public override void OnGameReady(GameController gameController)
        {
            if (Instance != this) return;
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
            if (Instance != this || cells == null) return;
            foreach (var cell in cells)
                if (cell != null && cell.Model?.Building != null)
                    cell.Model.Building.Advance(Time.deltaTime);
        }

        private async void HandleCellClicked(GridCellModel model)
        {
            if (Instance != this) return;
            if (!model.IsEmpty) return;
            selectedCell = model;
            selectedCellView = null;
            foreach (var cell in cells)
                if (cell != null && ReferenceEquals(cell.Model, model)) { selectedCellView = cell; break; }
            if (selectedCellView == null) return;
            var request = ++selectionRequest;
            var ui = UIController.Instance;
            var config = game != null ? game.Config : null;
            if (ui == null || config == null || string.IsNullOrWhiteSpace(config.buildSelectionPanelBundle) ||
                string.IsNullOrWhiteSpace(config.buildSelectionPanelAsset)) return;

            try
            {
                await ui.ShowPanel<BuildSelectionPanelView>(config.buildSelectionPanelBundle, config.buildSelectionPanelAsset,
                    panel =>
                    {
                        panel.SetAnchor(selectedCellView.transform);
                        panel.BuildingSelected -= HandleBuildingSelected;
                        panel.BuildingSelected += HandleBuildingSelected;
                        panel.Cancelled -= HandleBuildSelectionCancelled;
                        panel.Cancelled += HandleBuildSelectionCancelled;
                    },
                    () => Instance == this && request == selectionRequest && selectedCell != null && selectedCellView != null);
            }
            catch (Exception exception)
            {
                if (Instance == this && request == selectionRequest)
                    Debug.LogError($"建造选择面板加载失败，可再次点击格子重试（{config.buildSelectionPanelBundle}/{config.buildSelectionPanelAsset}）：{exception}");
            }
        }

        private void HandleBuildingSelected(BuildingType type)
        {
            if (Instance != this || !PlaceSelected(type)) return;
            ++selectionRequest;
            var config = game != null ? game.Config : null;
            if (config != null) UIController.Instance?.ClosePanel(config.buildSelectionPanelBundle, config.buildSelectionPanelAsset);
        }

        private void HandleBuildSelectionCancelled()
        {
            CancelSelection();
            ++selectionRequest;
            var config = game != null ? game.Config : null;
            if (config != null) UIController.Instance?.ClosePanel(config.buildSelectionPanelBundle, config.buildSelectionPanelAsset);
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
            if (Instance != this) return;
            Instance = null;
            ++selectionRequest;
            var config = game != null ? game.Config : null;
            if (config != null) UIController.Instance?.ClosePanel(config.buildSelectionPanelBundle, config.buildSelectionPanelAsset);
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
