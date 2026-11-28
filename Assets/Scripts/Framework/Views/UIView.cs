using System;
using UnityEngine;

namespace NightHotel.Framework
{
    public abstract class UIView : MonoBehaviour
    {
        protected GameModel Model { get; private set; }
        public bool IsShown { get; private set; }
        private bool transitioning;
        public void Bind(GameModel model)
        {
            if (model == null) throw new ArgumentNullException(nameof(model));
            Unbind();
            Model = model;
            Model.Changed += Refresh;
            Refresh();
        }

        // 生命周期由 Show/Close 驱动，子类只重写对应钩子。
        // 展示：OnBeforeShow → 激活 → Refresh → OnShow。
        public void Show()
        {
            if (IsShown || transitioning) return;
            if (Model == null) throw new InvalidOperationException("UI 必须先绑定 Model。");
            transitioning = true;
            try
            {
                OnBeforeShow();
                gameObject.SetActive(true);
                IsShown = true;
                Refresh();
                OnShow();
            }
            finally { transitioning = false; }
        }

        // 关闭：OnBeforeClose → 隐藏 → OnClose；窗口保留在缓存中。
        public void Close()
        {
            if (!IsShown || transitioning) return;
            transitioning = true;
            try
            {
                OnBeforeClose();
                gameObject.SetActive(false);
                IsShown = false;
                OnClose();
            }
            finally { transitioning = false; }
        }

        protected virtual void OnBeforeShow() { }
        protected virtual void OnShow() { }
        protected virtual void OnBeforeClose() { }
        protected virtual void OnClose() { }
        protected abstract void Refresh();
        protected virtual void OnDestroy() => Unbind();
        private void Unbind()
        {
            if (Model != null) Model.Changed -= Refresh;
            Model = null;
        }
    }
}
