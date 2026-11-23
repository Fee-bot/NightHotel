using System;

namespace NightHotel.Game.Models
{
    public enum BuildingType { Workbench, NailTurret, ColdLamp, RepairBox, Amplifier, Door, TalismanTrap }
    public enum SlotType { Interior, Door, Trap }

    public readonly struct BuildingStats
    {
        public int Cost { get; }
        public int Production { get; }
        public int Damage { get; }
        public int Healing { get; }
        public int MaxHealth { get; }
        public float AttackSlow { get; }
        public float DamageBonus { get; }
        public BuildingStats(int cost, int production = 0, int damage = 0, int healing = 0,
            int maxHealth = 0, float attackSlow = 0, float damageBonus = 0)
        {
            Cost = cost; Production = production; Damage = damage; Healing = healing;
            MaxHealth = maxHealth; AttackSlow = attackSlow; DamageBonus = damageBonus;
        }
    }

    // 策划案 v0.2 第 02/03/05 节初值；集中维护，避免散落在 View。
    public sealed class BuildingDefinition
    {
        private readonly BuildingStats[] levels;
        public BuildingType Type { get; }
        public string DisplayName { get; }
        public SlotType Slot { get; }
        public int UnlockDay { get; }
        public int MaxCount { get; } // 0 表示仅受格位数量限制。
        public bool PresetOnly => Type == BuildingType.Workbench || Type == BuildingType.Door;
        public int MaxLevel => levels.Length;
        public float BuildSeconds => Type == BuildingType.TalismanTrap ? 2f : 3f;
        public float UpgradeSeconds => 2f;
        public float AttackInterval => Type == BuildingType.NailTurret || Type == BuildingType.ColdLamp ? 1f : 0f;
        public float SlowSeconds => Type == BuildingType.ColdLamp ? 2f : 0f;

        private BuildingDefinition(BuildingType type, string name, SlotType slot, int day, int maxCount, params BuildingStats[] levels)
        { Type = type; DisplayName = name; Slot = slot; UnlockDay = day; MaxCount = maxCount; this.levels = levels; }

        public BuildingStats AtLevel(int level)
        {
            if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level));
            return levels[level - 1];
        }

        private static readonly BuildingDefinition[] Definitions =
        {
            new BuildingDefinition(BuildingType.Workbench, "工作台", SlotType.Interior, 1, 1,
                new BuildingStats(0, production: 2), new BuildingStats(40, production: 3), new BuildingStats(60, production: 5)),
            new BuildingDefinition(BuildingType.NailTurret, "钉符炮", SlotType.Interior, 1, 0,
                new BuildingStats(40, damage: 12), new BuildingStats(45, damage: 22), new BuildingStats(80, damage: 38)),
            new BuildingDefinition(BuildingType.ColdLamp, "寒灯", SlotType.Interior, 3, 0,
                new BuildingStats(60, damage: 4, attackSlow: .2f), new BuildingStats(50, damage: 6, attackSlow: .25f), new BuildingStats(80, damage: 9, attackSlow: .3f)),
            new BuildingDefinition(BuildingType.RepairBox, "修门箱", SlotType.Interior, 4, 1,
                new BuildingStats(60, healing: 4), new BuildingStats(60, healing: 7), new BuildingStats(100, healing: 11)),
            new BuildingDefinition(BuildingType.Amplifier, "增幅灯", SlotType.Interior, 7, 1,
                new BuildingStats(60, damageBonus: .25f), new BuildingStats(70, damageBonus: .4f), new BuildingStats(110, damageBonus: .6f)),
            new BuildingDefinition(BuildingType.Door, "房门", SlotType.Door, 1, 1,
                new BuildingStats(0, maxHealth: 400), new BuildingStats(40, maxHealth: 700), new BuildingStats(80, maxHealth: 1100)),
            new BuildingDefinition(BuildingType.TalismanTrap, "门口符阵", SlotType.Trap, 5, 1, new BuildingStats(35, damage: 60))
        };

        public static BuildingDefinition Get(BuildingType type)
        {
            var index = (int)type;
            if (index < 0 || index >= Definitions.Length) throw new ArgumentOutOfRangeException(nameof(type));
            return Definitions[index];
        }
    }
}
