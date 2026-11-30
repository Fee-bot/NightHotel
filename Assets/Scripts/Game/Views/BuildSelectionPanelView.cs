using System;
using NightHotel.Framework;
using NightHotel.Game.Models;
using UnityEngine;
using UnityEngine.UI;

namespace NightHotel.Game.Views
{
    public sealed class BuildSelectionPanelView : UIView
    {
        [SerializeField] private Button nailTurretButton;
        [SerializeField] private Button coldLampButton;
        [SerializeField] private Button repairBoxButton;
        [SerializeField] private Button amplifierButton;
        [SerializeField] private Button cancelButton;
        [SerializeField] private Vector2 canvasOffset = new Vector2(0, 80);

        public event Action<BuildingType> BuildingSelected;
        public event Action Cancelled;
        private Transform anchorTarget;
        private RectTransform canvasRect;
        private Canvas rootCanvas;

        public void SetAnchor(Transform target) => anchorTarget = target;

        private void Awake()
        {
            if (nailTurretButton != null) nailTurretButton.onClick.AddListener(SelectNailTurret);
            if (coldLampButton != null) coldLampButton.onClick.AddListener(SelectColdLamp);
            if (repairBoxButton != null) repairBoxButton.onClick.AddListener(SelectRepairBox);
            if (amplifierButton != null) amplifierButton.onClick.AddListener(SelectAmplifier);
            if (cancelButton != null) cancelButton.onClick.AddListener(Cancel);
        }

        private void SelectNailTurret() => BuildingSelected?.Invoke(BuildingType.NailTurret);
        private void SelectColdLamp() => BuildingSelected?.Invoke(BuildingType.ColdLamp);
        private void SelectRepairBox() => BuildingSelected?.Invoke(BuildingType.RepairBox);
        private void SelectAmplifier() => BuildingSelected?.Invoke(BuildingType.Amplifier);
        private void Cancel() => Cancelled?.Invoke();

        private void LateUpdate()
        {
            if (anchorTarget == null) return;
            if (rootCanvas == null)
            {
                rootCanvas = GetComponentInParent<Canvas>()?.rootCanvas;
                canvasRect = rootCanvas != null ? rootCanvas.transform as RectTransform : null;
            }
            var worldCamera = Camera.main;
            if (canvasRect == null || worldCamera == null) return;
            var screenPoint = worldCamera.WorldToScreenPoint(anchorTarget.position);
            var eventCamera = rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, eventCamera, out var localPoint))
                transform.position = canvasRect.TransformPoint(localPoint + canvasOffset);
        }

        protected override void OnBeforeClose()
        {
            anchorTarget = null;
            BuildingSelected = null;
            Cancelled = null;
        }

        protected override void Refresh() { }

        protected override void OnDestroy()
        {
            if (nailTurretButton != null) nailTurretButton.onClick.RemoveListener(SelectNailTurret);
            if (coldLampButton != null) coldLampButton.onClick.RemoveListener(SelectColdLamp);
            if (repairBoxButton != null) repairBoxButton.onClick.RemoveListener(SelectRepairBox);
            if (amplifierButton != null) amplifierButton.onClick.RemoveListener(SelectAmplifier);
            if (cancelButton != null) cancelButton.onClick.RemoveListener(Cancel);
            base.OnDestroy();
        }
    }
}
