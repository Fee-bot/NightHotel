using System;

namespace NightHotel.Game.Models
{
    public enum BuildingState { Constructing, Ready, Upgrading, Destroyed }

    public sealed class BuildingModel
    {
        public BuildingDefinition Definition { get; }
        public BuildingType Type => Definition.Type;
        public int Level { get; private set; }
        public BuildingState State { get; private set; }
        public float RemainingSeconds { get; private set; }
        public float ProjectSeconds { get; private set; }
        public int PendingCost { get; private set; }
        public int TotalInvestment { get; private set; }
        public int Health { get; private set; }
        public bool IsWorking => State == BuildingState.Ready || State == BuildingState.Upgrading;
        public bool IsUnderConstruction => State == BuildingState.Constructing || State == BuildingState.Upgrading;
        public float Progress => IsUnderConstruction ? 1f - RemainingSeconds / ProjectSeconds : 1f;
        // 升级中仍然返回旧等级数值；新建/销毁中返回全零。
        public BuildingStats EffectiveStats => IsWorking ? Definition.AtLevel(Level) : default;
        public int MaxHealth => Type == BuildingType.Door && Level > 0 ? Definition.AtLevel(Level).MaxHealth : 0;
        public int DemolitionRefund => TotalInvestment / 2;
        public bool CanDemolish => State == BuildingState.Ready && !Definition.PresetOnly;
        public event Action Changed;

        internal BuildingModel(BuildingType type, bool preset)
        {
            Definition = BuildingDefinition.Get(type);
            if (preset)
            {
                if (!Definition.PresetOnly) throw new ArgumentException("只有工作台和房门可预置。");
                Level = 1; State = BuildingState.Ready; Health = MaxHealth;
            }
            else
            {
                if (Definition.PresetOnly) throw new ArgumentException("预置设施不可新建。");
                State = BuildingState.Constructing; PendingCost = Definition.AtLevel(1).Cost;
                RemainingSeconds = ProjectSeconds = Definition.BuildSeconds;
            }
        }

        // 由统一游戏时钟推进；不在 View.Update 中读 deltaTime。暂停时不调用。
        public void Advance(float seconds)
        {
            if (float.IsNaN(seconds) || float.IsInfinity(seconds) || seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (!IsUnderConstruction || seconds == 0) return;
            RemainingSeconds = Math.Max(0, RemainingSeconds - seconds);
            // 固定 0.1 秒步进的浮点尾差不应让 3 秒施工多等一个逻辑步。
            if (RemainingSeconds < 0.00001f) RemainingSeconds = 0;
            if (RemainingSeconds == 0)
            {
                var previousMax = MaxHealth;
                Level++; TotalInvestment += PendingCost; PendingCost = 0; State = BuildingState.Ready;
                if (Type == BuildingType.Door) Health += MaxHealth - previousMax;
            }
            Changed?.Invoke();
        }

        public bool TryBeginUpgrade()
        {
            if (State != BuildingState.Ready || Level >= Definition.MaxLevel) return false;
            PendingCost = Definition.AtLevel(Level + 1).Cost;
            RemainingSeconds = ProjectSeconds = Definition.UpgradeSeconds;
            State = BuildingState.Upgrading; Changed?.Invoke(); return true;
        }

        // 仅取消升级；新建取消由所属格子释放占位。阶段和退款由 Controller 处理。
        public bool TryCancelUpgrade(out int refund)
        {
            refund = 0;
            if (State != BuildingState.Upgrading) return false;
            refund = PendingCost; PendingCost = 0; RemainingSeconds = 0;
            State = BuildingState.Ready; Changed?.Invoke(); return true;
        }

        public int TakeDamage(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (Type != BuildingType.Door || !IsWorking || amount == 0) return 0;
            var applied = Math.Min(Health, amount); Health -= applied;
            if (Health == 0) { State = BuildingState.Destroyed; RemainingSeconds = 0; PendingCost = 0; }
            Changed?.Invoke(); return applied;
        }

        public int Heal(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            if (Type != BuildingType.Door || !IsWorking || amount == 0) return 0;
            var applied = Math.Min(MaxHealth - Health, amount);
            if (applied > 0) { Health += applied; Changed?.Invoke(); }
            return applied;
        }

        internal void Remove()
        {
            State = BuildingState.Destroyed; RemainingSeconds = 0; PendingCost = 0; Changed?.Invoke();
        }
    }
}
