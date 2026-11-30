using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace NightHotel.Framework
{
    public sealed class GameController : MonoBehaviour
    {
        public static GameController Instance { get; private set; }
        public GameModel Model { get; private set; }
        public GameConfig Config => config;
        public SaveController Saves { get; private set; }
        public AssetBundleController Assets { get; private set; }
        public UIController UI { get; private set; }
        public AudioController Audio { get; private set; }
        public SceneController Scenes { get; private set; }
        public event Action GameStarted;
        private Task startup;
        private bool ownsConfig;
        private GameConfig config;
        private bool alive;
        private bool saveReady;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Instance = null; UIController.ResetInstance(); }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance == null) new GameObject(nameof(GameController)).AddComponent<GameController>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this; alive = true; DontDestroyOnLoad(gameObject);
            Model = new GameModel();
            gameObject.AddComponent<StartupView>().Bind(Model);
        }

        private async void Start()
        {
            if (Instance != this) return;
            // RunAsync 内部捕获并展示启动异常；所有调用者共享一次启动。
            await BeginAsync();
        }

        public Task BeginAsync() => startup ?? (startup = RunAsync());

        private async Task RunAsync()
        {
            try
            {
                Model.SetStage(GameStage.Initializing, 0);
                config = Resources.Load<GameConfig>("GameConfig");
                if (config == null)
                {
                    config = ScriptableObject.CreateInstance<GameConfig>(); ownsConfig = true;
                    Debug.LogWarning("未找到 GameConfig，使用当前场景演示模式；AB 加载已显式跳过。");
                }
                ValidateConfig();
                Saves = new SaveController(Application.persistentDataPath);
                Assets = new AssetBundleController();
                Scenes = new SceneController(Assets);
                UI = new UIController(transform, Assets, Model);
                Audio = new AudioController(transform, Assets);
                Model.SetStage(GameStage.LoadingSave, 0.15f);
                Model.Restore(Saves.LoadOrCreate()); saveReady = true;
                Audio.SetVolume(Model.Data.musicVolume, Model.Data.soundVolume);
                Model.SetStage(GameStage.LoadingBundles, 0.3f);
                if (config.useAssetBundles)
                {
                    await Assets.InitializeAsync(config.bundleDirectory); EnsureAlive();
                    var bundles = config.preloadBundles ?? Array.Empty<string>();
                    for (var i = 0; i < bundles.Length; i++)
                    {
                        await Assets.LoadBundleAsync(bundles[i]); EnsureAlive();
                        Model.SetStage(GameStage.LoadingBundles, 0.3f + 0.35f * (i + 1) / bundles.Length);
                    }
                }
                Model.SetStage(GameStage.LoadingScene, 0.7f);
                await Scenes.EnterAsync(config.entryScene, config.sceneBundle); EnsureAlive();
                EnsureEventSystem();
                if (!string.IsNullOrWhiteSpace(config.firstPanelAsset))
                    await UI.ShowPanel<UIView>(config.firstPanelBundle, config.firstPanelAsset);
                EnsureAlive();
                if (!string.IsNullOrWhiteSpace(config.musicAsset))
                    await Audio.PlayMusicAsync(config.musicBundle, config.musicAsset);
                EnsureAlive();
                // 场景物体已经就绪后注入上下文；全部成功才进入 Playing。
                foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                    foreach (var view in root.GetComponentsInChildren<GameSceneView>(true)) view.OnGameReady(this);
                Model.SetStage(GameStage.Playing, 1);
                Debug.Log("NightHotel：初始化 → 存档 → AB → 场景 → 游戏，启动完成。");
                GameStarted?.Invoke();
            }
            catch (Exception exception)
            {
                if (!alive) return;
                Model.SetStage(GameStage.Failed, Model.Progress, exception.Message);
                Debug.LogException(exception);
            }
        }

        private void ValidateConfig()
        {
            if (!config.useAssetBundles && (!string.IsNullOrWhiteSpace(config.sceneBundle) ||
                !string.IsNullOrWhiteSpace(config.firstPanelAsset) || !string.IsNullOrWhiteSpace(config.musicAsset) ||
                (config.preloadBundles != null && config.preloadBundles.Length > 0)))
                throw new InvalidOperationException("配置了 AB 资源，但未开启 useAssetBundles。");
        }

        private void EnsureAlive()
        {
            if (!alive) throw new ObjectDisposedException(nameof(GameController));
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            // 场景切换后重新检查，不让场景自带 EventSystem 与常驻节点冲突。
            SceneManager.MoveGameObjectToScene(events, SceneManager.GetActiveScene());
        }

        public void SetVolume(float music, float sound)
        {
            if (!saveReady) throw new InvalidOperationException("存档尚未初始化。");
            Model.Data.musicVolume = Mathf.Clamp01(music);
            Model.Data.soundVolume = Mathf.Clamp01(sound);
            Audio.SetVolume(Model.Data.musicVolume, Model.Data.soundVolume);
            Model.NotifyChanged(); Save();
        }

        public void Save() { if (saveReady) Saves.Save(Model.Data); }
        private void TrySave()
        {
            if (Instance != this || !saveReady) return;
            try { Save(); } catch (Exception exception) { Debug.LogException(exception); }
        }
        private void OnApplicationPause(bool paused) { if (paused) TrySave(); }
        private void OnApplicationQuit() => TrySave();
        private void OnDestroy()
        {
            if (Instance != this) return;
            alive = false; UI?.Dispose(); Audio?.Dispose(); Assets?.Dispose();
            if (ownsConfig && config != null) Destroy(config);
            Instance = null;
        }
    }
}
