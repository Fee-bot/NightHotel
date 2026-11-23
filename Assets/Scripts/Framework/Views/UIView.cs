using UnityEngine;

namespace NightHotel.Framework
{
    public abstract class UIView : MonoBehaviour
    {
        protected GameModel Model { get; private set; }
        public void Bind(GameModel model)
        {
            Unbind();
            Model = model;
            Model.Changed += Refresh;
            Refresh();
        }
        protected abstract void Refresh();
        protected virtual void OnDestroy() => Unbind();
        private void Unbind()
        {
            if (Model != null) Model.Changed -= Refresh;
            Model = null;
        }
    }
}
