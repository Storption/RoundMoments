namespace RoundMoments.Modules
{
    using Exiled.API.Features;
    using PlayerRoles;
    using RoundMoments.API;

    public static class TeamCount
    {
        public static int Alive(Team team, Player? except = null)
        {
            int count = 0;
            foreach (Player player in Player.Dictionary.Values)
            {
                if (player != except && player.IsAlive && player.Role.Team == team)
                    count++;
            }

            return count;
        }

        public static int Alive(CustomTeam team, Player? except = null)
        {
            int count = 0;
            foreach (Player player in Player.Dictionary.Values)
            {
                if (player != except && player.IsAlive && CustomTeams.IsMember(team, player))
                    count++;
            }

            return count;
        }
    }
}
