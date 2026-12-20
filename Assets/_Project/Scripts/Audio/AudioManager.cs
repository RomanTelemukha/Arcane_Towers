using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Background music + one-shot sound effects with lightweight throttling so dense battles stay clean.
    /// Any script can call <see cref="PlaySfx"/>; missing clips are simply ignored.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class AudioManager : MonoBehaviour
    {
        private static AudioManager instance;

        [Header("Sources & Mix")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.28f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.25f;
        [Tooltip("Minimum seconds between plays of the exact same clip to avoid stacking noise.")]
        [SerializeField] private float sameClipCooldown = 0.12f;

        [Header("Music & Match Events")]
        [SerializeField] private AudioClip battleMusic;
        [SerializeField] private AudioClip victoryClip;
        [SerializeField] private AudioClip defeatClip;
        [SerializeField] private AudioClip finalMinuteClip;

        [Header("UI & World Events")]
        [SerializeField] private AudioClip[] uiClickClips;
        [SerializeField] private AudioClip[] uiErrorClips;
        [SerializeField] private AudioClip[] towerDestroyedClips;

        private readonly Dictionary<AudioClip, float> lastPlayedTimes = new();

        private void Awake() => instance = this;

        private void Start()
        {
            if (musicSource != null && battleMusic != null)
            {
                musicSource.clip = battleMusic;
                musicSource.volume = musicVolume;
                musicSource.loop = true;
                musicSource.Play();
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.MatchEnded += OnMatchEnded;
                GameManager.Instance.FinalMinuteStarted += OnFinalMinuteStarted;
            }

            Tower.AnyDestroyed += OnTowerDestroyed;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.MatchEnded -= OnMatchEnded;
                GameManager.Instance.FinalMinuteStarted -= OnFinalMinuteStarted;
            }

            Tower.AnyDestroyed -= OnTowerDestroyed;
        }

        public static void PlaySfx(AudioClip clip, float volume = 1f)
        {
            if (instance == null || clip == null || instance.sfxSource == null) return;

            float now = Time.unscaledTime;
            if (instance.sameClipCooldown > 0f
                && instance.lastPlayedTimes.TryGetValue(clip, out float lastTime)
                && now - lastTime < instance.sameClipCooldown)
            {
                return;
            }

            instance.lastPlayedTimes[clip] = now;
            instance.sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume) * instance.sfxVolume);
        }

        public static void PlayUiClick() => PlayRandom(instance != null ? instance.uiClickClips : null, 0.45f);
        public static void PlayUiError() => PlayRandom(instance != null ? instance.uiErrorClips : null, 0.50f);

        private static void PlayRandom(AudioClip[] clips, float volume)
        {
            if (clips == null || clips.Length == 0) return;
            PlaySfx(clips[Random.Range(0, clips.Length)], volume);
        }

        private void OnFinalMinuteStarted() => PlaySfx(finalMinuteClip, 0.75f);

        private void OnTowerDestroyed(Tower _) => PlayRandom(towerDestroyedClips, 0.80f);

        private void OnMatchEnded(MatchResult result)
        {
            if (musicSource != null) musicSource.Stop();

            if (result == MatchResult.Victory) PlaySfx(victoryClip, 0.85f);
            else if (result == MatchResult.Defeat) PlaySfx(defeatClip, 0.85f);
        }
    }
}
