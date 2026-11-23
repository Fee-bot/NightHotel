using System;
using NightHotel.Game.Models;

namespace NightHotel.Game.Tests
{
    public static class UnitModelTests
    {
        public static void Run()
        {
            var cell = new GridCellModel();
            var other = new GridCellModel();
            Check(cell.IsEmpty && other.IsEmpty, "槽位独立创建且默认不预置");
            Check(cell.TryPlace(BuildingType.NailTurret), "单槽放置");
            Check(!cell.TryPlace(BuildingType.ColdLamp) && other.IsEmpty, "一个槽只容纳一个建筑且不影响其他槽");
            var turret = cell.Building;
            var notifications = 0; cell.Changed += () => notifications++;
            Check(turret.EffectiveStats.Damage == 0 && !turret.TryBeginUpgrade(), "施工不生效");
            for (var i = 0; i < 30; i++) turret.Advance(.1f);
            Check(turret.Level == 1 && turret.EffectiveStats.Damage == 12, "固定步长三秒完成");
            Check(turret.TryBeginUpgrade() && turret.EffectiveStats.Damage == 12, "升级保留旧效果");
            Check(!turret.TryBeginUpgrade() && !cell.TryDemolish(out _), "施工不叠加");
            Check(turret.TryCancelUpgrade(out var refund) && refund == 45, "取消升级全额退费");
            turret.TryBeginUpgrade(); turret.Advance(2);
            Check(turret.Level == 2 && turret.EffectiveStats.Damage == 22, "升级完成");
            Check(cell.TryDemolish(out refund) && refund == 42 && cell.IsEmpty, "拆除退累计投入一半并清槽");
            var oldNotifications = notifications; turret.Heal(10);
            Check(notifications == oldNotifications && turret.State == BuildingState.Destroyed, "清槽解除旧事件");
            Check(cell.TryPlace(BuildingType.NailTurret), "清槽后可重建");
            Check(cell.TryCancelConstruction(out refund) && refund == 40 && cell.IsEmpty, "取消施工清槽");
            Check(!cell.TryCancelConstruction(out _), "不能重复退款");
            Check(!cell.TryPlace(BuildingType.Workbench), "工作台只允许显式预置");
            Check(cell.TryPlace(BuildingType.Workbench, true) && !cell.TryDemolish(out _), "工作台预置不指定位置且不可拆");
            cell.Building.TryBeginUpgrade();
            Check(cell.Building.EffectiveStats.Production == 2, "升级期间旧产量");
            cell.Building.Advance(2);
            Check(cell.Building.EffectiveStats.Production == 3, "升级完成新产量");
            cell.Building.TryBeginUpgrade(); cell.Building.Advance(2);
            Check(!cell.Building.TryBeginUpgrade(), "最高三级");
            Check(cell.Building.TakeDamage(999) == 0, "屋内建筑不受伤");

            var trap = new GridCellModel(SlotType.Trap);
            Check(!trap.TryPlace(BuildingType.NailTurret), "槽位类型检查");
            Check(trap.TryPlace(BuildingType.TalismanTrap) && !trap.TryConsumeTrap(), "施工符阵不可触发");
            trap.Building.Advance(2);
            Check(!trap.Building.TryBeginUpgrade() && trap.TryConsumeTrap() && trap.IsEmpty, "符阵不可升级且消耗清槽");
            Check(trap.TryPlace(BuildingType.TalismanTrap), "符阵可以重铺");

            var doorSlot = new GridCellModel(SlotType.Door);
            Check(doorSlot.TryPlace(BuildingType.Door, true), "独立门槽");
            var door = doorSlot.Building;
            Check(door.Health == 400 && !doorSlot.TryDemolish(out _), "预置门满血不可拆");
            door.TakeDamage(100); door.TryBeginUpgrade(); door.Advance(2);
            Check(door.Health == 600 && door.MaxHealth == 700, "门升级保留伤量");
            Check(door.Heal(999) == 100 && door.Heal(100) == 0, "治疗封顶");
            door.TryBeginUpgrade(); door.TakeDamage(9999); door.Advance(2);
            Check(door.State == BuildingState.Destroyed && door.Health == 0 && door.Heal(100) == 0, "死亡不可被升级或治疗复活");
            var invalidTimeRejected = false;
            try { door.Advance(float.NaN); } catch (ArgumentOutOfRangeException) { invalidTimeRejected = true; }
            Check(invalidTimeRejected, "无效时钟拒绝");
            other.SetSelected(true); other.SetPreviewHighlighted(true);
            Check(other.IsSelected && other.IsPreviewHighlighted, "独立选择和高亮");
        }
        private static void Check(bool condition, string message)
        { if (!condition) throw new InvalidOperationException("模型验证失败：" + message); }
#if NIGHTHOTEL_MODEL_TEST_EXECUTABLE
        public static void Main() { Run(); Console.WriteLine("GRID_BUILDING_MODEL_TESTS_PASSED"); }
#endif
    }
}
