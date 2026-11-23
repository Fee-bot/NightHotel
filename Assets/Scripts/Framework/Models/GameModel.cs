using System;

namespace NightHotel.Framework
{
    public enum GameStage { None, Initializing, LoadingSave, LoadingBundles, LoadingScene, Playing, Failed }

    [Serializable]
    public sealed class SaveData
    {
        public int version = 1;
        public int day = 1;
        public float musicVolume = 0.8f;
        public float soundVolume = 1f;
    }

    // Model 只保存状态与通知，不访问场景、UI 或磁盘。
    public sealed class GameModel
    {
        public SaveData Data { get; private set; } = new SaveData();
        public GameStage Stage { get; private set; }
        public float Progress { get; private set; }
        public string Error { get; private set; }
        public event Action Changed;

        internal void Restore(SaveData data) { Data = data; Changed?.Invoke(); }
        internal void SetStage(GameStage stage, float progress, string error = null)
        {
            Stage = stage; Progress = progress; Error = error; Changed?.Invoke();
        }
        internal void NotifyChanged() => Changed?.Invoke();
    }
}
