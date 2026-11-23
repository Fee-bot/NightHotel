using UnityEngine;

namespace NightHotel.Framework
{
    // 场景业务入口。Awake/Start 仅做本地引用缓存，业务从 OnGameReady 开始。
    public class GameSceneView : MonoBehaviour
    {
        public virtual void OnGameReady(GameController game) { }
    }
}
