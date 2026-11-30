using System;
using UnityEngine;
using UnityEngine.UI;
using NightHotel.Framework;

namespace NightHotel.Game.Views
{
    public sealed class MainMenuView : UIView
    {
        [SerializeField] private Button settingsButton;
        [SerializeField] private string settingsPanelBundle = "settingpanel.u3d";
        [SerializeField] private string settingsPanelAsset = "SettingPanel";
        private int settingsRequest;

        private void OnEnable()
        {
            if (settingsButton == null)
            {
                Debug.LogError("MainMenuView 未配置设置按钮。", this);
                return;
            }
            settingsButton.onClick.AddListener(OpenSettings);
        }

        private void OnDisable()
        {
            ++settingsRequest;
            if (settingsButton != null) settingsButton.onClick.RemoveListener(OpenSettings);
        }

        private async void OpenSettings()
        {
            var ui = UIController.Instance;
            if (ui == null)
            {
                Debug.LogError("UIController 尚未初始化，无法打开设置面板。", this);
                return;
            }
            if (string.IsNullOrWhiteSpace(settingsPanelBundle) || string.IsNullOrWhiteSpace(settingsPanelAsset))
            {
                Debug.LogError("MainMenuView 未配置设置面板的 AB 包名或资源名。", this);
                return;
            }

            var request = ++settingsRequest;
            try
            {
                await ui.ShowPanel<SettingsPanelView>(settingsPanelBundle, settingsPanelAsset,
                    shouldShow: () => this != null && isActiveAndEnabled && request == settingsRequest);
            }
            catch (Exception exception)
            {
                if (this != null && isActiveAndEnabled && request == settingsRequest)
                    Debug.LogException(exception, this);
            }
        }

        protected override void Refresh() { }
    }
}
