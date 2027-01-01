namespace RoundMoments.Modules
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Exiled.API.Features;
    using Exiled.Events.EventArgs.Player;
    using Exiled.Events.EventArgs.Server;
    using MEC;
    using PlayerRoles;
    using PlayerStatsSystem;
    using RoundMoments.API;

    public static class RoundSummary
    {
        private static readonly Dictionary<int, DateTime> LifeStartTimes = new();
        private static readonly Dictionary<(int, int), int> KillPairs = new();
        private static readonly Dictionary<int, float> DamageDealt = new();
        private static readonly Dictionary<int, int> Kills = new();
        private static readonly Dictionary<int, int> Deaths = new();
        private static readonly Dictionary<int, string> LastAttackColors = new();
        private static readonly Dictionary<int, Score> HumanKills = new();
        private static readonly Dictionary<int, Score> ScpKills = new();
        private static readonly Dictionary<int, Score> DamageToScps = new();
        private static readonly Dictionary<int, Score> DamageToHumans = new();

        private static (string Name, string Color)? bestSurvivor;
        private static TimeSpan bestSurvivalTime;
        private static (string Name, string Color)? firstBlood;
        private static (string Name, string Color)? firstScpKill;
        private static (string Name, string Color, TimeSpan Time)? firstEscape;

        private static Config Config => Plugin.Instance!.Config;
        private static Translation Translation => Plugin.Instance!.Translation;

        private static CoroutineHandle summaryBroadcast;

        public static void RegisterEvents()
        {
            Exiled.Events.Handlers.Player.Spawned += OnSpawned;
            Exiled.Events.Handlers.Player.Left += OnLeft;
            Exiled.Events.Handlers.Player.Died += OnPlayerDied;
            Exiled.Events.Handlers.Player.Hurt += OnPlayerHurt;
            Exiled.Events.Handlers.Player.Escaped += OnEscaped;
            Exiled.Events.Handlers.Server.RoundEnded += OnRoundEnded;
            Exiled.Events.Handlers.Server.WaitingForPlayers += OnWaitingForPlayers;
        }

        public static void UnregisterEvents()
        {
            Exiled.Events.Handlers.Player.Spawned -= OnSpawned;
            Exiled.Events.Handlers.Player.Left -= OnLeft;
            Exiled.Events.Handlers.Player.Died -= OnPlayerDied;
            Exiled.Events.Handlers.Player.Hurt -= OnPlayerHurt;
            Exiled.Events.Handlers.Player.Escaped -= OnEscaped;
            Exiled.Events.Handlers.Server.RoundEnded -= OnRoundEnded;
            Exiled.Events.Handlers.Server.WaitingForPlayers -= OnWaitingForPlayers;

            Timing.KillCoroutines(summaryBroadcast);
        }

        private static void OnWaitingForPlayers()
        {
            Timing.KillCoroutines(summaryBroadcast);

            LifeStartTimes.Clear();
            KillPairs.Clear();
            DamageDealt.Clear();
            Kills.Clear();
            Deaths.Clear();
            LastAttackColors.Clear();
            HumanKills.Clear();
            ScpKills.Clear();
            DamageToScps.Clear();
            DamageToHumans.Clear();
            bestSurvivor = null;
            bestSurvivalTime = TimeSpan.Zero;
            firstBlood = null;
            firstScpKill = null;
            firstEscape = null;
        }

        private static void OnSpawned(SpawnedEventArgs ev)
        {
            // A death also fires Spawned (as Spectator) before Died, which still needs this life's start time.
            if (ev.Player.Role.Team == Team.Dead)
                return;

            // Only human lives count: SCPs tend to live the whole round. A human who becomes an SCP without
            // dying stops their survival time there.
            if (!ev.Player.IsHuman)
            {
                LifeStartTimes.Remove(ev.Player.Id);
                return;
            }

            if (!LifeStartTimes.ContainsKey(ev.Player.Id))
                LifeStartTimes[ev.Player.Id] = DateTime.Now;
        }

        private static void OnLeft(LeftEventArgs ev)
        {
            int id = ev.Player.Id;
            LifeStartTimes.Remove(id);
            DamageDealt.Remove(id);
            Kills.Remove(id);
            Deaths.Remove(id);
            LastAttackColors.Remove(id);
            HumanKills.Remove(id);
            ScpKills.Remove(id);
            DamageToScps.Remove(id);
            DamageToHumans.Remove(id);

            foreach ((int, int) key in KillPairs.Keys.Where(k => k.Item1 == id || k.Item2 == id).ToList())
                KillPairs.Remove(key);
        }

        // Hurt, not Hurting: only damage that really landed, after armour and other plugins.
        private static void OnPlayerHurt(HurtEventArgs ev)
        {
            if (ev.Attacker is null || ev.Player is null || ev.Attacker == ev.Player || ev.DamageHandler.Base is not StandardDamageHandler handler)
                return;

            RoleTypeId attackerRole = KillCredit.GetAttackerRole(ev.DamageHandler, ev.Attacker);
            CustomTeam? attackerTeam = KillCredit.GetAttackerTeam(ev.DamageHandler, ev.Attacker);
            if (!CustomTeams.AreEnemies(attackerRole, attackerTeam, ev.Player.Role.Type, CustomTeams.Get(ev.Player)))
                return;

            int attackerId = ev.Attacker.Id;
            string attackerColor = PlayerColor.Get(attackerRole, attackerTeam);
            DamageDealt.TryGetValue(attackerId, out float currentDamage);
            DamageDealt[attackerId] = currentDamage + handler.TotalDamageDealt;
            LastAttackColors[attackerId] = attackerColor;

            if (ev.Player.Role.Team == Team.SCPs && attackerRole.GetTeam() != Team.SCPs)
                Add(DamageToScps, ev.Attacker, attackerColor, handler.TotalDamageDealt);
            else if (ev.Player.Role.Team != Team.SCPs)
                Add(DamageToHumans, ev.Attacker, attackerColor, handler.TotalDamageDealt);
        }

        private static void OnPlayerDied(DiedEventArgs ev)
        {
            if (ev.Player is null)
                return;

            int victimId = ev.Player.Id;

            // Scripted kills can raise Died for someone already dead.
            if (ev.TargetOldRole.GetTeam() != Team.Dead)
            {
                Deaths.TryGetValue(victimId, out int deaths);
                Deaths[victimId] = deaths + 1;
            }

            if (LifeStartTimes.TryGetValue(victimId, out DateTime lifeStart))
            {
                TimeSpan survived = DateTime.Now - lifeStart;
                LifeStartTimes.Remove(victimId);
                CustomTeam? victimTeam = KillCredit.GetVictimTeam(ev.Player);
                if (victimTeam is not { TracksSurvival: false })
                    RecordSurvival(ev.Player.Nickname, PlayerColor.Get(ev.TargetOldRole, victimTeam), survived);

                if (Config.Debug)
                    Log.Debug($"{ev.Player.Nickname} (id={victimId}) died after surviving {(int)survived.TotalMinutes}m {survived.Seconds}s.");
            }

            Player? killer = KillCredit.GetKiller(ev, out RoleTypeId killerRole);
            if (killer is null || !KillCredit.IsEnemyKill(ev, killer, killerRole, out CustomTeam? killerTeam, out _))
                return;

            int killerId = killer.Id;
            string killerColor = PlayerColor.Get(killerRole, killerTeam);
            firstBlood ??= (killer.Nickname, killerColor);
            Add(killerRole.GetTeam() == Team.SCPs ? ScpKills : HumanKills, killer, killerColor, 1f);

            // SCP-049-2s die easily and often, so the first SCP kill is a real one.
            if (firstScpKill is null && ev.TargetOldRole.GetTeam() == Team.SCPs && ev.TargetOldRole != RoleTypeId.Scp0492)
                firstScpKill = (killer.Nickname, killerColor);

            Kills.TryGetValue(killerId, out int kills);
            Kills[killerId] = kills + 1;
            LastAttackColors[killerId] = killerColor;

            (int, int) pairKey = killerId < victimId ? (killerId, victimId) : (victimId, killerId);

            KillPairs.TryGetValue(pairKey, out int currentPairKills);
            KillPairs[pairKey] = currentPairKills + 1;
        }

        // EscapedEventArgs.EscapeTime is the time in the old role, not in the round.
        private static void OnEscaped(EscapedEventArgs ev)
        {
            if (ev.Player is not null)
                firstEscape ??= (ev.Player.Nickname, PlayerColor.Get(ev.OldRole.Type, null), Round.ElapsedTime);
        }

        private static void OnRoundEnded(RoundEndedEventArgs ev)
        {
            foreach (Player player in Player.List.Where(p => p.IsAlive))
            {
                CustomTeam? team = CustomTeams.Get(player);
                if (LifeStartTimes.TryGetValue(player.Id, out DateTime lifeStart) && team is not { TracksSurvival: false })
                    RecordSurvival(player.Nickname, PlayerColor.Get(player.Role.Type, team), DateTime.Now - lifeStart);
            }

            string text = string.Empty;

            if (firstBlood is { } killer)
                text += Line(Translation.FirstBloodLine, PlayerColor.GetColoredName(killer.Name, killer.Color));

            if (firstScpKill is { } scpKiller)
                text += Line(Translation.FirstScpKillLine, PlayerColor.GetColoredName(scpKiller.Name, scpKiller.Color));

            if (TeamWipe.FirstWipeTeamName is string firstWipeTeamName)
                text += Line(Translation.FirstTeamWipeLine, firstWipeTeamName);

            if (firstEscape is { } escapee)
                text += Line(Translation.FirstEscapeLine, PlayerColor.GetColoredName(escapee.Name, escapee.Color), (int)escapee.Time.TotalMinutes, escapee.Time.Seconds);

            if (bestSurvivor is { } survivor)
                text += Line(Translation.LongestSurvivalLine, PlayerColor.GetColoredName(survivor.Name, survivor.Color), (int)bestSurvivalTime.TotalMinutes, bestSurvivalTime.Seconds);

            if (Best(HumanKills) is { } humanKiller)
                text += Line(Translation.MostHumanKillsLine, PlayerColor.GetColoredName(humanKiller.Name, humanKiller.Color), (int)humanKiller.Value);

            if (Best(ScpKills) is { } scpTopKiller)
                text += Line(Translation.MostScpKillsLine, PlayerColor.GetColoredName(scpTopKiller.Name, scpTopKiller.Color), (int)scpTopKiller.Value);

            KeyValuePair<(int, int), int> topPair = KillPairs.OrderByDescending(kv => kv.Value).FirstOrDefault();
            if (topPair.Value >= 2)
            {
                Player? nemesisPlayer1 = Player.Get(topPair.Key.Item1);
                Player? nemesisPlayer2 = Player.Get(topPair.Key.Item2);
                if (nemesisPlayer1 is not null && nemesisPlayer2 is not null)
                    text += Line(Translation.NemesisLine, GetAttackerName(nemesisPlayer1), GetAttackerName(nemesisPlayer2), topPair.Value);
            }

            if (Best(DamageToScps) is { } scpDamage)
                text += Line(Translation.MostScpDamageLine, PlayerColor.GetColoredName(scpDamage.Name, scpDamage.Color), (int)scpDamage.Value);

            if (Best(DamageToHumans) is { } humanDamage)
                text += Line(Translation.MostHumanDamageLine, PlayerColor.GetColoredName(humanDamage.Name, humanDamage.Color), (int)humanDamage.Value);

            KeyValuePair<int, float> topDamageNoKill = DamageDealt
                .Where(kv => !Kills.ContainsKey(kv.Key))
                .OrderByDescending(kv => kv.Value)
                .FirstOrDefault();

            Player? topDamageNoKillPlayer = topDamageNoKill.Value > 0 ? Player.Get(topDamageNoKill.Key) : null;
            if (topDamageNoKillPlayer is not null)
                text += Line(Translation.MostDamageWithoutKillLine, GetAttackerName(topDamageNoKillPlayer), (int)topDamageNoKill.Value);

            if (Config.Debug)
                Log.Debug($"Round summary: survivor={bestSurvivor?.Name ?? "none"} ({(int)bestSurvivalTime.TotalMinutes}m {bestSurvivalTime.Seconds}s), nemesis pair kills={topPair.Value}, top damage-no-kill={topDamageNoKill.Value}.");

            summaryBroadcast = Timing.CallDelayed(Math.Max(0, Config.RoundSummaryDelaySeconds), () => Show(text));
        }

        private static void Show(string summary)
        {
            ushort duration = (ushort)Config.RoundSummaryDuration;
            foreach (Player player in Player.List)
            {
                string text = summary + PersonalLine(player.Id);
                if (text.Length > 0)
                    player.Broadcast(duration, $"<size={Config.RoundSummaryTextSizePercent}%>{text}</size>", global::Broadcast.BroadcastFlags.Normal, true);
            }
        }

        private static string PersonalLine(int id)
        {
            Kills.TryGetValue(id, out int kills);
            Deaths.TryGetValue(id, out int deaths);
            DamageDealt.TryGetValue(id, out float damage);
            return kills + deaths + damage > 0f ? Line(Translation.PersonalLine, kills, deaths, (int)damage) : string.Empty;
        }

        private static string Line(string format, params object[] args) => string.IsNullOrEmpty(format) ? string.Empty : string.Format(format, args) + "\n";

        // Named as they were when they scored, so a player who left or changed role still reads right.
        private static void Add(Dictionary<int, Score> scores, Player player, string color, float value)
        {
            if (!scores.TryGetValue(player.Id, out Score score))
                scores[player.Id] = score = new Score();

            score.Value += value;
            score.Name = player.Nickname;
            score.Color = color;
        }

        private static Score? Best(Dictionary<int, Score> scores)
        {
            Score? best = null;
            foreach (Score score in scores.Values)
            {
                if (score.Value >= 1f && (best is null || score.Value > best.Value))
                    best = score;
            }

            return best;
        }

        private static void RecordSurvival(string name, string color, TimeSpan survived)
        {
            if (survived <= bestSurvivalTime)
                return;

            bestSurvivalTime = survived;
            bestSurvivor = (name, color);
        }

        // Colored by what they last fought as, since most players are spectators by the time the round ends.
        private static string GetAttackerName(Player player) => PlayerColor.GetColoredName(player.Nickname, LastAttackColors.TryGetValue(player.Id, out string? color) ? color : PlayerColor.Get(player.Role.Type, CustomTeams.Get(player)));

        private sealed class Score
        {
            public float Value { get; set; }

            public string Name { get; set; } = string.Empty;

            public string Color { get; set; } = string.Empty;
        }
    }
}
