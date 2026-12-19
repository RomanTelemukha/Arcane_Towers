using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace ArcaneTowers
{
    /// <summary>
    /// Background music + one-shot sound effects.
    /// Any script can call <see cref="PlaySfx"/>; missing clips are simply ignored.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class AudioManager : MonoBehaviour
    {
        private static AudioManager instance;

        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioClip battleMusic;
        [SerializeField] private AudioClip victoryClip;
        [SerializeField] private AudioClip defeatClip;

        private void Awake() => instance = this;

        private void Start()
        {
            if (musicSource != null && battleMusic != null)
            {
                musicSource.clip = battleMusic;
                musicSource.loop = true;
                musicSource.Play();
            }

            if (GameManager.Instance != null) GameManager.Instance.MatchEnded += OnMatchEnded;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null) GameManager.Instance.MatchEnded -= OnMatchEnded;
        }

        public static void PlaySfx(AudioClip clip, float volume = 1f)
        {
            if (instance == null || clip == null || instance.sfxSource == null) return;
            instance.sfxSource.PlayOneShot(clip, volume);
        }

        private void OnMatchEnded(MatchResult result)
        {
            if (musicSource != null) musicSource.Stop();

            if (result == MatchResult.Victory) PlaySfx(victoryClip);
            else if (result == MatchResult.Defeat) PlaySfx(defeatClip);
        }
    }
}
