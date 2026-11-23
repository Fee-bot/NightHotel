using System;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace NightHotel.Framework
{
    public sealed class AudioController : IDisposable
    {
        private readonly AssetBundleController assets;
        private readonly GameObject root;
        private readonly AudioSource music;
        private readonly AudioSource[] sounds = new AudioSource[8];
        private float soundVolume;
        private int musicRequest;
        private bool disposed;

        public AudioController(Transform parent, AssetBundleController assets)
        {
            this.assets = assets;
            root = new GameObject("AudioRoot");
            root.transform.SetParent(parent, false);
            music = AddSource(); music.loop = true;
            for (var i = 0; i < sounds.Length; i++) sounds[i] = AddSource();
        }

        private AudioSource AddSource()
        {
            var source = root.AddComponent<AudioSource>();
            source.playOnAwake = false; source.spatialBlend = 0;
            return source;
        }

        public void SetVolume(float musicValue, float soundValue)
        {
            music.volume = Mathf.Clamp01(musicValue);
            soundVolume = Mathf.Clamp01(soundValue);
            foreach (var source in sounds) source.volume = soundVolume;
        }

        public async Task PlayMusicAsync(string bundle, string asset)
        {
            if (disposed) throw new ObjectDisposedException(nameof(AudioController));
            var request = ++musicRequest;
            var clip = await assets.LoadAssetAsync<AudioClip>(bundle, asset);
            if (disposed || request != musicRequest) return;
            music.clip = clip; music.Play();
        }

        public async Task PlaySoundAsync(string bundle, string asset)
        {
            if (disposed) throw new ObjectDisposedException(nameof(AudioController));
            var clip = await assets.LoadAssetAsync<AudioClip>(bundle, asset);
            if (disposed) return;
            foreach (var source in sounds)
            {
                if (source.isPlaying) continue;
                source.clip = clip; source.volume = soundVolume; source.Play(); return;
            }
            // 并发音效达到上限时丢弃新请求，避免无限增加音源。
        }

        public void StopMusic() { ++musicRequest; music.Stop(); music.clip = null; }
        public void Dispose()
        {
            disposed = true; ++musicRequest;
            if (root != null) Object.Destroy(root);
        }
    }
}
