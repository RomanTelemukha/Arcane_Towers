namespace ArcaneTowers
{
    /// <summary>The two sides of the match.</summary>
    public enum Team
    {
        Player,
        Enemy
    }

    public static class TeamExtensions
    {
        public static Team Opponent(this Team team) => team == Team.Player ? Team.Enemy : Team.Player;
    }
}
