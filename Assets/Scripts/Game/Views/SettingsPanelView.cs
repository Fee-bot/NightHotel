using UnityEngine;
using UnityEngine.UI;
using NightHotel.Framework;

namespace NightHotel.Game.Views
{
    public sealed class SettingsPanelView : UIView
    {
        [SerializeField] private Button closeButton;

        private void OnEnable()
        {
            if (closeButton == null)
            {
                Debug.LogError("SettingsPanelView 未配置关闭按钮。", this);
                return;
            }
            closeButton.onClick.AddListener(HandleCloseClicked);
        }

        private void OnDisable()
        {
            if (closeButton != null) closeButton.onClick.RemoveListener(HandleCloseClicked);
        }

        private void HandleCloseClicked() => UIController.Instance?.ClosePanel(this);

        protected override void Refresh() { }
    }
}
