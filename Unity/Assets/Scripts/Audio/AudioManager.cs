using UnityEngine;
using ArcticSledRush.Core;
using ArcticSledRush.Data;

namespace ArcticSledRush.Audio
{
    public enum SfxId
    {
        Turn, Coin, Jump, Land, Crash, Shield, PowerUp, Turbo, Trick, NearMiss, Victory, Defeat, UiClick, Chest, Purchase
    }

    /// <summary>
    /// Section 9: Music loops per biome + menu, 16 SFX, speed-linked snow glide,
    /// combo-rising coin pitch, music ducking on big events, WebGL first-tap audio unlock.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }
        public ArcticGameCatalogSO catalog;

        private AudioSource _musicSource;
        private AudioSource _glideSource;
        private AudioSource _sfxSource;
        private float _duckTimer;
        private float _targetGlideVol;
        private bool _unlocked;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.playOnAwake = false;

            _glideSource = gameObject.AddComponent<AudioSource>();
            _glideSource.loop = true;
            _glideSource.playOnAwake = false;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
        }

        public void UnlockAudio()
        {
            if (_unlocked) return;
            _unlocked = true;
            if (catalog != null)
            {
                if (_glideSource.clip == null && catalog.sfxGlideLoop != null)
                {
                    _glideSource.clip = catalog.sfxGlideLoop;
                    _glideSource.volume = 0f;
                    _glideSource.Play();
                }
                if (!_musicSource.isPlaying && catalog.menuMusic != null)
                    PlayMusic(catalog.menuMusic);
            }
        }

        public void PlayMusic(AudioClip clip)
        {
            if (clip == null || _musicSource.clip == clip) return;
            _musicSource.clip = clip;
            if (_unlocked) _musicSource.Play();
        }

        public void SetGlideVolume(float normalized) => _targetGlideVol = Mathf.Clamp01(normalized);

        public void PlayCoin(int combo)
        {
            if (catalog == null || catalog.sfxCoin == null) return;
            UnlockAudio();
            _sfxSource.pitch = Mathf.Clamp(1.0f + combo * 0.04f, 1.0f, 1.85f);
            _sfxSource.PlayOneShot(catalog.sfxCoin, SaveSystem.Load().sfxVolume * 0.85f);
        }

        public void PlaySfx(SfxId id, float volumeScale = 1f)
        {
            if (catalog == null) return;
            UnlockAudio();
            AudioClip clip = id switch
            {
                SfxId.Turn => catalog.sfxTurn,
                SfxId.Coin => catalog.sfxCoin,
                SfxId.Jump => catalog.sfxJump,
                SfxId.Land => catalog.sfxLand,
                SfxId.Crash => catalog.sfxCrash,
                SfxId.Shield => catalog.sfxShield,
                SfxId.PowerUp => catalog.sfxPowerUp,
                SfxId.Turbo => catalog.sfxTurbo,
                SfxId.Trick => catalog.sfxTrick,
                SfxId.NearMiss => catalog.sfxNearMiss,
                SfxId.Victory => catalog.sfxVictory,
                SfxId.Defeat => catalog.sfxDefeat,
                SfxId.UiClick => catalog.sfxUiClick,
                SfxId.Chest => catalog.sfxChest,
                SfxId.Purchase => catalog.sfxPurchase,
                _ => null
            };
            if (clip == null) return;

            _sfxSource.pitch = 1f;
            _sfxSource.PlayOneShot(clip, SaveSystem.Load().sfxVolume * volumeScale);

            // Light music ducking on major events
            if (id == SfxId.Crash || id == SfxId.Victory || id == SfxId.Defeat || id == SfxId.Turbo || id == SfxId.Chest)
                _duckTimer = 0.75f;
        }

        private void Update()
        {
            var save = SaveSystem.Load();
            float duckMult = 1f;
            if (_duckTimer > 0f)
            {
                _duckTimer -= Time.unscaledDeltaTime;
                duckMult = 0.42f;
            }
            _musicSource.volume = Mathf.Lerp(_musicSource.volume, save.musicVolume * 0.55f * duckMult, Time.unscaledDeltaTime * 6f);
            _glideSource.volume = Mathf.Lerp(_glideSource.volume, _targetGlideVol * save.sfxVolume * 0.45f, Time.unscaledDeltaTime * 8f);
        }
    }
}
