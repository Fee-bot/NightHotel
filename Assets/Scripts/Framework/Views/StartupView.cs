using UnityEngine;

namespace NightHotel.Framework
{
    // 零资源启动提示；美术 UI 到位后可替换成订阅同一 Model 的加载界面。
    public sealed class StartupView : MonoBehaviour
    {
        private GameModel model;
        public void Bind(GameModel value) { model = value; }
        private void OnGUI()
        {
            if (model == null || model.Stage == GameStage.Playing) return;
            var message = model.Stage == GameStage.Failed ? "启动失败：" + model.Error : $"{model.Stage}  {model.Progress:P0}";
            GUI.Box(new Rect(20, 20, Mathf.Max(240, Screen.width - 40), 90), message);
        }
    }
}
