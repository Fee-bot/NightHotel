using System;

namespace NightHotel.Game.Models
{
    public sealed class GridCellModel
    {
        public SlotType Slot { get; }
        public BuildingModel Building { get; private set; }
        public bool IsEmpty => Building == null;
        public bool IsSelected { get; private set; }
        public bool IsPreviewHighlighted { get; private set; }
        public event Action Changed;

        // 单个槽位不持有房间尺寸、坐标或邻接关系，由外部布局决定位置。
        public GridCellModel(SlotType slot = SlotType.Interior)
        {
            Slot = slot;
        }

        public void SetSelected(bool value)
        {
            if (IsSelected == value) return; IsSelected = value; Changed?.Invoke();
        }
        public void SetPreviewHighlighted(bool value)
        {
            if (IsPreviewHighlighted == value) return; IsPreviewHighlighted = value; Changed?.Invoke();
        }

        // Controller 先校验费用、阶段、解锁和全局数量；槽位只负责类型与唯一占用。
        public bool TryPlace(BuildingType type, bool preset = false)
        {
            var definition = BuildingDefinition.Get(type);
            if (!IsEmpty || definition.Slot != Slot || definition.PresetOnly != preset) return false;
            Building = new BuildingModel(type, preset);
            Building.Changed += OnBuildingChanged; 
            Changed?.Invoke();
            return true;
        }

        // 先由 Controller 验证昼夜状态；成功后统一返还 refund。
        public bool TryCancelConstruction(out int refund)
        {
            refund = 0;
            if (Building == null || Building.State != BuildingState.Constructing) return false;
            refund = Building.PendingCost; Clear(); return true;
        }
        public bool TryDemolish(out int refund)
        {
            refund = 0;
            if (Building == null || !Building.CanDemolish) return false;
            refund = Building.DemolitionRefund; Clear(); return true;
        }
        public bool TryConsumeTrap()
        {
            if (Building == null || Building.Type != BuildingType.TalismanTrap || !Building.IsWorking) return false;
            Clear(); return true;
        }

        private void Clear()
        {
            var removed = Building; removed.Changed -= OnBuildingChanged; Building = null;
            removed.Remove(); Changed?.Invoke();
        }
        private void OnBuildingChanged() => Changed?.Invoke();
    }
}
