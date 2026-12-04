namespace RoundMoments.Modules
{
    using System.Collections.Generic;
    using Exiled.API.Features;
    using Exiled.Events.EventArgs.Player;
    using MEC;
    using PlayerRoles;
    using RoundMoments.API;
    using UnityEngine;

    // CASSIE announces a team down to its last living member, by a death, with one of the team's lines picked at random.
    public static class LastSurvivor
    {
        private const string CoroutineTag = "RoundMoments.LastSurvivor";

        // The game announces an SCP's termination, and a second death can finish the team off, in the moment after.
        private const float Delay = 1f;
        private const float MaxCassieWait = 15f;

        private static readonly Dictionary<string, int> LastPicked = new();

        private static Config Config => Plugin.Instance!.Config;
        private static Translation Translation => Plugin.Instance!.Translation;

        public static void RegisterEvents()
        {
            Exiled.Events.Handlers.Player.ChangingRole += OnChangingRole;
            Exiled.Events.Handlers.Player.Dying += OnDying;
            Exiled.Events.Handlers.Server.WaitingForPlayers += OnWaitingForPlayers;
        }

        public static void UnregisterEvents()
        {
            Exiled.Events.Handlers.Player.ChangingRole -= OnChangingRole;
            Exiled.Events.Handlers.Player.Dying -= OnDying;
            Exiled.Events.Handlers.Server.WaitingForPlayers -= OnWaitingForPlayers;

            Timing.KillCoroutines(CoroutineTag);
        }

        private static void OnWaitingForPlayers()
        {
            Timing.KillCoroutines(CoroutineTag);
            LastPicked.Clear();
        }

        // Only a death counts, as for team wipes: escaping or being recruited changes team without anyone dying.
        private static void OnChangingRole(ChangingRoleEventArgs ev)
        {
            if (!Config.LastSurvivorEnabled || !ev.IsAllowed || ev.NewRole != RoleTypeId.Spectator)
                return;

            Team team = ev.Player.Role.Team;
            if (team == Team.Dead || Lines(team) is not { Count: > 0 } lines)
                return;

            if (Alive(team, ev.Player) != 1)
                return;

            if (Config.Debug)
                Log.Debug($"{team} is down to its last member.");

            Timing.RunCoroutine(Announce(team.ToString(), lines, () => Alive(team, null) == 1), CoroutineTag);
        }

        // Custom teams are judged on Dying, while the dying player's role is still intact, as TeamWipe does.
        private static void OnDying(DyingEventArgs ev)
        {
            if (!Config.LastSurvivorEnabled || !ev.IsAllowed || CustomTeams.Get(ev.Player) is not CustomTeam { TracksWipe: true } team || team.LastSurvivorLines.Count == 0)
                return;

            if (Members(team, ev.Player) != 1)
                return;

            if (Config.Debug)
                Log.Debug($"The custom team {team.Name} is down to its last member.");

            Timing.RunCoroutine(Announce(team.Name, team.LastSurvivorLines, () => Members(team, null) == 1), CoroutineTag);
        }

        private static IEnumerator<float> Announce(string key, IReadOnlyList<string> lines, System.Func<bool> stillLast)
        {
            yield return Timing.WaitForSeconds(Delay);

            float waited = 0f;
            while (Cassie.IsSpeaking && waited < MaxCassieWait)
            {
                yield return Timing.WaitForSeconds(0.5f);
                waited += 0.5f;
            }

            if (!Round.InProgress || !stillLast())
                yield break;

            string line = lines[Pick(key, lines.Count)];
            int split = line.IndexOf('|');
            string words = split < 0 ? line : line.Substring(0, split);
            string subtitles = split < 0 ? string.Empty : line.Substring(split + 1);
            if (!string.IsNullOrWhiteSpace(words))
                Cassie.MessageTranslated(words.Trim(), subtitles.Trim(), true);
        }

        // A different line from the team's last one when it has more than one.
        private static int Pick(string key, int count)
        {
            int index = Random.Range(0, count);
            if (count > 1 && LastPicked.TryGetValue(key, out int last) && index == last)
                index = (index + 1) % count;

            LastPicked[key] = index;
            return index;
        }

        private static int Alive(Team team, Player? leaving)
        {
            int count = 0;
            foreach (Player player in Player.Dictionary.Values)
            {
                if (player != leaving && player.IsAlive && player.Role.Team == team)
                    count++;
            }

            return count;
        }

        private static int Members(CustomTeam team, Player? leaving)
        {
            int count = 0;
            foreach (Player player in Player.Dictionary.Values)
            {
                if (player != leaving && player.IsAlive && CustomTeams.IsMember(team, player))
                    count++;
            }

            return count;
        }

        private static List<string>? Lines(Team team) => team switch
        {
            Team.SCPs => Translation.LastSurvivorScps,
            Team.ClassD => Translation.LastSurvivorClassD,
            Team.ChaosInsurgency => Translation.LastSurvivorChaosInsurgency,
            Team.FoundationForces => Translation.LastSurvivorFoundationForces,
            Team.Scientists => Translation.LastSurvivorScientists,
            _ => null,
        };
    }
}
