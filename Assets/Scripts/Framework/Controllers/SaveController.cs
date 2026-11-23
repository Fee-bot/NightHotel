using System;
using System.IO;
using UnityEngine;

namespace NightHotel.Framework
{
    public sealed class SaveController
    {
        private readonly string path;
        public SaveController(string directory) { path = Path.Combine(directory, "save.json"); }

        public SaveData LoadOrCreate()
        {
            if (!File.Exists(path) && !File.Exists(path + ".bak"))
            {
                var data = new SaveData();
                Save(data);
                return data;
            }
            try { return Read(path); }
            catch (Exception primary) when (primary is IOException || primary is ArgumentException || primary is InvalidDataException)
            {
                Debug.LogWarning("主存档不可用，尝试备份：" + primary.Message);
                // 两份均损坏时向启动流程报错，绝不静默覆盖玩家数据。
                var recovered = Read(path + ".bak");
                if (File.Exists(path)) File.Copy(path, path + ".corrupt", true);
                File.Copy(path + ".bak", path, true);
                return recovered;
            }
        }

        private static SaveData Read(string file)
        {
            var json = File.ReadAllText(file);
            // JsonUtility 会为缺失字段填默认值；先检查版本标记，拒绝空 JSON。
            if (!json.Contains("\"version\"")) throw new InvalidDataException("存档缺少版本标记。");
            var data = JsonUtility.FromJson<SaveData>(json);
            Validate(data);
            return data;
        }

        private static void Validate(SaveData data)
        {
            if (data == null || data.version != 1 || data.day < 1 ||
                !ValidVolume(data.musicVolume) || !ValidVolume(data.soundVolume))
                throw new InvalidDataException("存档版本或字段无效，需要修复或增加迁移逻辑。");
        }

        private static bool ValidVolume(float value) => !float.IsNaN(value) && value >= 0 && value <= 1;

        public void Save(SaveData data)
        {
            Validate(data);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            if (!File.Exists(path)) { File.Move(temp, path); return; }
            try { File.Replace(temp, path, path + ".bak"); }
            catch (PlatformNotSupportedException)
            {
                File.Copy(path, path + ".bak", true);
                File.Copy(temp, path, true);
                File.Delete(temp);
            }
        }
    }
}
