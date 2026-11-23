using System;
using System.IO;
using NightHotel.Framework;
using UnityEditor;
using UnityEngine;

namespace NightHotel.Editor
{
    public static class FrameworkValidationController
    {
        private static double deadline;
        private static bool observedPlaying;

        [MenuItem("NightHotel/Validate Framework")]
        public static void Validate()
        {
            var directory = Path.GetFullPath(Path.Combine("Temp", "FrameworkValidation-" + Guid.NewGuid().ToString("N")));
            try
            {
                var saves = new SaveController(directory);
                var data = saves.LoadOrCreate();
                Check(data.day == 1, "新档默认值");
                data.day = 3; saves.Save(data);
                Check(saves.LoadOrCreate().day == 3, "保存与读取");
                var path = Path.Combine(directory, "save.json");
                File.WriteAllText(path, "broken");
                Check(saves.LoadOrCreate().day == 1 && File.Exists(path + ".corrupt"), "备份恢复及损坏档保留");
                File.WriteAllText(path, "{}");
                File.WriteAllText(path + ".bak", "{}");
                var rejected = false;
                try { saves.LoadOrCreate(); } catch (InvalidDataException) { rejected = true; }
                Check(rejected && File.ReadAllText(path) == "{}", "双档损坏不覆盖");
                data.version = 2;
                rejected = false;
                try { saves.Save(data); } catch (InvalidDataException) { rejected = true; }
                Check(rejected, "未知版本拒绝保存");
                Debug.Log("FRAMEWORK_SAVE_VALIDATION_PASSED");
            }
            finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        }

        // 命令行 -executeMethod 入口，不搭配 -quit；由验证完成回调退出。
        public static void RunBatch()
        {
            try
            {
                Validate();
                deadline = EditorApplication.timeSinceStartup + 60;
                EditorApplication.update += CheckStartup;
                EditorApplication.isPlaying = true;
            }
            catch (Exception exception) { Debug.LogException(exception); EditorApplication.Exit(1); }
        }

        private static void CheckStartup()
        {
            try
            {
                // Play 的域重载会清空静态字段和回调，由下方 InitializeOnLoadMethod 重连。
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("启动验证超时");
                var game = GameController.Instance;
                if (game == null || game.Model == null) return;
                if (game.Model.Stage == GameStage.Failed) throw new InvalidOperationException(game.Model.Error);
                if (game.Model.Stage != GameStage.Playing) return;
                Check(ReferenceEquals(game.BeginAsync(), game.BeginAsync()), "重复启动共享任务");
                observedPlaying = true;
                Debug.Log("FRAMEWORK_STARTUP_VALIDATION_PASSED");
                EditorApplication.update -= CheckStartup;
                EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception); EditorApplication.update -= CheckStartup; EditorApplication.Exit(1);
            }
        }

        [InitializeOnLoadMethod]
        private static void ResumeBatchValidation()
        {
            if (!Application.isBatchMode || Array.IndexOf(Environment.GetCommandLineArgs(), "NightHotel.Editor.FrameworkValidationController.RunBatch") < 0) return;
            deadline = EditorApplication.timeSinceStartup + 60;
            if (!observedPlaying)
            {
                EditorApplication.update -= CheckStartup;
                EditorApplication.update += CheckStartup;
            }
        }

        private static void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("框架验证失败：" + label);
        }
    }
}
