using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers
{
    public enum MatchState
    {
        Playing,
        Ended
    }

    public enum MatchResult
    {
        Victory,
        Defeat,
        Draw
    }

    /// <summary>
    /// Match state, timer and win/lose rules.
    /// - Fortress destroyed  -> match ends immediately.
    /// - Time is up          -> more destroyed enemy towers wins, then more total HP, otherwise draw.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        /// <summary>Shortcut used by every gameplay system to pause itself when the match is over.</summary>
        public static bool IsPlaying => Instance != null && Instance.State == MatchState.Playing;

        [SerializeField] private float matchDuration = 240f;      // 4 minutes
        [SerializeField] private float finalPhaseDuration = 60f;  // last minute: double energy regen

        public MatchState State { get; private set; }
        public float TimeRemaining { get; private set; }
        public bool IsFinalMinute => TimeRemaining <= finalPhaseDuration;
        public MatchResult Result { get; private set; }

        public event System.Action FinalMinuteStarted;
        public event System.Action<MatchResult> MatchEnded;

        private bool finalMinuteAnnounced;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            TimeRemaining = matchDuration;
            State = MatchState.Playing;
        }

        private void OnEnable() => Tower.AnyDestroyed += OnTowerDestroyed;
        private void OnDisable() => Tower.AnyDestroyed -= OnTowerDestroyed;

        private void Update()
        {
            if (State != MatchState.Playing) return;

            TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);

            if (!finalMinuteAnnounced && IsFinalMinute)
            {
                finalMinuteAnnounced = true;
                FinalMinuteStarted?.Invoke();
            }

            if (TimeRemaining <= 0f)
                EndMatch(ResultByTime());
        }

        private void OnTowerDestroyed(Tower tower)
        {
            if (State != MatchState.Playing || !tower.IsFortress) return;
            EndMatch(tower.Team == Team.Enemy ? MatchResult.Victory : MatchResult.Defeat);
        }

        private static MatchResult ResultByTime()
        {
            // Towers destroyed BY the player are enemy towers, and vice versa.
            int playerScore = Tower.CountDestroyed(Team.Enemy);
            int enemyScore = Tower.CountDestroyed(Team.Player);
            if (playerScore != enemyScore)
                return playerScore > enemyScore ? MatchResult.Victory : MatchResult.Defeat;

            int playerHp = Tower.TotalHp(Team.Player);
            int enemyHp = Tower.TotalHp(Team.Enemy);
            if (playerHp != enemyHp)
                return playerHp > enemyHp ? MatchResult.Victory : MatchResult.Defeat;

            return MatchResult.Draw;
        }

        private void EndMatch(MatchResult result)
        {
            State = MatchState.Ended;
            Result = result;
            MatchEnded?.Invoke(result);
        }

        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
