using System;
using NightHotel.Framework;
using UnityEngine;

namespace NightHotel.Game.Controllers
{
    [DisallowMultipleComponent]
    public sealed class EconomyController : GameSceneView
    {
        public static EconomyController Instance { get; private set; }

        [SerializeField, Min(0)] private int startingGold;
        [SerializeField, Min(0)] private int initialGoldPerSecond = 1;
        [SerializeField, Min(0)] private int currentGold;

        private GameModel model;
        private double elapsedSeconds;

        public int CurrentGold => currentGold;
        public int GoldPerSecond { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        public override void OnGameReady(GameController game)
        {
            if (model != null) return;
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("已存在 EconomyController，忽略重复组件。", this);
                Destroy(this);
                return;
            }

            model = game.Model;
            currentGold = Math.Max(0, startingGold);
            GoldPerSecond = Math.Max(0, initialGoldPerSecond);
            Instance = this;
        }

        private void Update()
        {
            if (model == null || model.Stage != GameStage.Playing || Time.timeScale == 0f) return;

            elapsedSeconds += Time.deltaTime;
            var wholeSeconds = Math.Floor(elapsedSeconds);
            if (wholeSeconds < 1) return;

            elapsedSeconds -= wholeSeconds;
            AddGold((int)Math.Min(int.MaxValue, wholeSeconds * GoldPerSecond));
        }

        public void AddGold(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            EnsureInitialized();
            currentGold = (int)Math.Min(int.MaxValue, (long)currentGold + amount);
        }

        public bool TrySpendGold(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            EnsureInitialized();
            if (amount > currentGold) return false;

            currentGold -= amount;
            return true;
        }

        public void SetGoldPerSecond(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            EnsureInitialized();
            GoldPerSecond = amount;
        }

        private void EnsureInitialized()
        {
            if (Instance != this) throw new InvalidOperationException("经济系统尚未初始化。");
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
