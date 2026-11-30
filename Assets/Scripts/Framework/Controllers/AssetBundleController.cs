using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Object = UnityEngine.Object;

namespace NightHotel.Framework
{
    // 包按游戏会话持有，统一释放；避免共享依赖被某个窗口提前卸载。
    public sealed class AssetBundleController : IDisposable
    {
        private readonly Dictionary<string, AssetBundle> loaded = new Dictionary<string, AssetBundle>();
        private readonly Dictionary<string, Task<AssetBundle>> pending = new Dictionary<string, Task<AssetBundle>>();
        private readonly Dictionary<string, Object> assets = new Dictionary<string, Object>();
        private readonly Dictionary<string, Task<Object>> pendingAssets = new Dictionary<string, Task<Object>>();
        private string root;
        private AssetBundleManifest manifest;
        private bool disposed;

        public async Task InitializeAsync(string directory)
        {
            var projectRoot = Directory.GetParent(Application.dataPath)?.FullName;
            if (string.IsNullOrWhiteSpace(projectRoot)) throw new InvalidOperationException("无法确定应用数据目录的父目录。");
            if (string.IsNullOrWhiteSpace(directory) || directory.Contains("..") || Path.IsPathRooted(directory))
                throw new ArgumentException("AB 目录必须是项目根目录内的相对目录。");
            root = Path.GetFullPath(Path.Combine(projectRoot, directory));
            var rootPrefix = Path.GetFullPath(projectRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!root.StartsWith(rootPrefix, Application.platform == RuntimePlatform.WindowsEditor || Application.platform == RuntimePlatform.WindowsPlayer ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                throw new ArgumentException("AB 目录必须位于项目根目录内。");
            var bundle = await LoadFileAsync(Path.GetFileName(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)));
            manifest = bundle.LoadAsset<AssetBundleManifest>("AssetBundleManifest");
            if (manifest == null) throw new InvalidDataException("AB 清单不存在。");
        }

        public async Task<AssetBundle> LoadBundleAsync(string name)
        {
            EnsureReady();
            ValidateName(name);
            if (Array.IndexOf(manifest.GetAllAssetBundles(), name) < 0)
                throw new FileNotFoundException("清单内没有 AB：" + name);
            foreach (var dependency in manifest.GetAllDependencies(name)) await LoadFileAsync(dependency);
            return await LoadFileAsync(name);
        }

        public async Task<T> LoadAssetAsync<T>(string bundleName, string assetName) where T : Object
        {
            if (disposed) throw new ObjectDisposedException(nameof(AssetBundleController));
            var key = bundleName + "/" + assetName;
            if (assets.TryGetValue(key, out var cached) && cached != null)
                return RequireType<T>(cached, key);

            if (!pendingAssets.TryGetValue(key, out var task))
            {
                task = LoadAssetObjectAsync(bundleName, assetName, key);
                pendingAssets.Add(key, task);
            }
            return RequireType<T>(await task, key);
        }

        private async Task<Object> LoadAssetObjectAsync(string bundleName, string assetName, string key)
        {
            await Task.Yield();
            try
            {
                var bundle = await LoadBundleAsync(bundleName);
                var request = bundle.LoadAssetAsync<Object>(assetName);
                await UnityAsync.Wait(request);
                if (disposed) throw new ObjectDisposedException(nameof(AssetBundleController));
                if (request.asset == null) throw new FileNotFoundException("资源不存在：" + key);
                assets[key] = request.asset;
                return request.asset;
            }
            finally { pendingAssets.Remove(key); }
        }

        private static T RequireType<T>(Object asset, string key) where T : Object
        {
            if (asset is T typed) return typed;
            throw new InvalidOperationException($"资源类型错误：{key}，请求类型为 {typeof(T).Name}。");
        }

        private Task<AssetBundle> LoadFileAsync(string name)
        {
            if (disposed) throw new ObjectDisposedException(nameof(AssetBundleController));
            ValidateName(name);
            if (loaded.TryGetValue(name, out var bundle)) return Task.FromResult(bundle);
            if (pending.TryGetValue(name, out var task)) return task;
            task = DownloadAsync(name);
            pending.Add(name, task);
            return task;
        }

        private async Task<AssetBundle> DownloadAsync(string name)
        {
            // 先让调用方登记任务，避免同步完成/失败时遗留 pending 项。
            await Task.Yield();
            try
            {
                var location = root + "/" + name;
                var uri = location.Contains("://") ? location : new Uri(location).AbsoluteUri;
                using (var request = UnityWebRequestAssetBundle.GetAssetBundle(uri))
                {
                    request.timeout = 30;
                    await UnityAsync.Wait(request.SendWebRequest());
                    if (request.result != UnityWebRequest.Result.Success) throw new IOException($"AB 加载失败：{name}，{request.error}");
                    var bundle = DownloadHandlerAssetBundle.GetContent(request);
                    if (bundle == null) throw new InvalidDataException("AB 内容为空：" + name);
                    if (disposed) { bundle.Unload(true); throw new ObjectDisposedException(nameof(AssetBundleController)); }
                    loaded.Add(name, bundle);
                    return bundle;
                }
            }
            finally { pending.Remove(name); }
        }

        private static void ValidateName(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Contains("..") || name.Contains(":") || name.StartsWith("/") || name.IndexOf((char)92) >= 0)
                throw new ArgumentException("无效 AB 名称：" + name);
        }

        private void EnsureReady()
        {
            if (disposed) throw new ObjectDisposedException(nameof(AssetBundleController));
            if (manifest == null) throw new InvalidOperationException("请先初始化 AB 清单。");
        }

        public void Dispose()
        {
            disposed = true;
            foreach (var bundle in loaded.Values) bundle.Unload(false);
            loaded.Clear();
            assets.Clear();
            manifest = null;
        }
    }
}
