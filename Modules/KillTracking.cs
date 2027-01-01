namespace RoundMoments.Modules
{
    using System.Collections.Generic;
    using Exiled.API.Features;
    using Exiled.Events.EventArgs.Player;
    using PlayerRoles;
    using RoundMoments.API;
    using UnityEngine;

    public static class KillTracking
    {
        private static readonly Dictionary<int, int> KillStreaks = new();
        private static readonly Dictionary<int, int> DeathStreaks = new();
        private static readonly Dictionary<int, int> LastKilledBy = new();
        private static readonly Dictionary<int, (int Kills, float LastKill)> MultiKills = new();
        private static bool firstBloodHappened;

        private static Config Config => Plugin.Instance!.Config;
        private static Translation Translation => Plugin.Instance!.Translation;

        public static void RegisterEvents()
        {
            Exiled.Events.Handlers.Player.Died += OnPlayerDied;
            Exiled.Events.Handlers.Player.Left += OnLeft;
            Exiled.Events.Handlers.Server.WaitingForPlayers += OnWaitingForPlayers;
        }

        public static void UnregisterEvents()
        {
            Exiled.Events.Handlers.Player.Died -= OnPlayerDied;
            Exiled.Events.Handlers.Player.Left -= OnLeft;
            Exiled.Events.Handlers.Server.WaitingForPlayers -= OnWaitingForPlayers;
        }

        private static void OnWaitingForPlayers()
        {
            KillStreaks.Clear();
            DeathStreaks.Clear();
            LastKilledBy.Clear();
            MultiKills.Clear();
            firstBloodHappened = false;
        }

        private static void OnPlayerDied(DiedEventArgs ev)
        {
            if (ev.Player is null)
                return;

            int victimId = ev.Player.Id;

            KillStreaks.TryGetValue(victimId, out int endedStreak);
            KillStreaks.Remove(victimId);

            Player? killer = KillCredit.GetKiller(ev, out RoleTypeId killerRole);
            if (killer is null)
                return;

            Player victim = ev.Player;
            int killerId = killer.Id;

            if (!KillCredit.IsEnemyKill(ev, killer, killerRole, out CustomTeam? killerTeam, out CustomTeam? victimTeam))
            {
                if (Config.Debug)
                    Log.Debug($"{killer.Nickname} killed {victim.Nickname} but they aren't enemies - not counted.");

                return;
            }

            if (Config.DeathStreakEnabled)
            {
                DeathStreaks.TryGetValue(victimId, out int currentDeathStreak);
                currentDeathStreak++;
                DeathStreaks[victimId] = currentDeathStreak;

                if (currentDeathStreak >= Config.DeathStreakThreshold)
                {
                    victim.Broadcast((ushort)Math.Ceiling(Config.HintDuration), string.Format(Translation.DeathStreakHint, currentDeathStreak));

                    if (Config.Debug)
                        Log.Debug($"{victim.Nickname} reached a {currentDeathStreak}-death streak.");
                }
            }

            List<string> killerHints = new();

            if (Config.FirstBloodEnabled && !firstBloodHappened)
            {
                firstBloodHappened = true;
                string coloredName = PlayerColor.GetColoredName(killer.Nickname, PlayerColor.Get(killerRole, killerTeam));
                string message = string.Format(Translation.FirstBloodBroadcast, coloredName);
                Map.Broadcast((ushort)Config.FirstBloodBroadcastDuration, message);

                if (Config.Debug)
                    Log.Debug($"First blood: {killer.Nickname} killed {victim.Nickname}.");
            }

            if (Config.KillStreakEnabled)
            {
                KillStreaks.TryGetValue(killerId, out int currentStreak);
                currentStreak++;
                KillStreaks[killerId] = currentStreak;

                if (Config.Debug)
                    Log.Debug($"{killer.Nickname} (id={killerId}) kill streak now {currentStreak} (victim={victim.Nickname}, id={victimId}).");

                if (currentStreak >= Config.KillStreakThreshold)
                {
                    killerHints.Add(string.Format(Translation.KillStreakHint, currentStreak));

                    if (Config.Debug)
                        Log.Debug($"{killer.Nickname} reached a {currentStreak}-kill streak.");
                }
            }

            if (Config.MultiKillEnabled && Translation.MultiKillNames.Count > 0)
            {
                MultiKills.TryGetValue(killerId, out (int Kills, float LastKill) multi);
                int kills = Time.time - multi.LastKill <= Config.MultiKillWindow ? multi.Kills + 1 : 1;
                MultiKills[killerId] = (kills, Time.time);

                if (kills >= 2)
                    killerHints.Add(string.Format(Translation.MultiKillHint, Translation.MultiKillNames[Math.Min(kills - 2, Translation.MultiKillNames.Count - 1)], kills));
            }

            string victimName = PlayerColor.GetColoredName(victim.Nickname, PlayerColor.Get(ev.TargetOldRole, victimTeam));
            if (Config.ShutdownEnabled && endedStreak >= Config.KillStreakThreshold)
            {
                killerHints.Add(string.Format(Translation.ShutdownHint, victimName, endedStreak));

                if (Config.Debug)
                    Log.Debug($"{killer.Nickname} ended {victim.Nickname}'s {endedStreak}-kill streak.");
            }

            DeathStreaks.Remove(killerId);

            if (Config.RevengeKillEnabled && LastKilledBy.TryGetValue(killerId, out int killersLastKillerId) && killersLastKillerId == victimId)
            {
                killerHints.Add(string.Format(Translation.RevengeKillHint, victimName));
                LastKilledBy.Remove(killerId);

                if (Config.Debug)
                    Log.Debug($"{killer.Nickname} got a revenge kill on {victim.Nickname}.");
            }

            LastKilledBy[victimId] = killerId;

            if (Config.ComebackEnabled)
            {
                double killerHealthPercent = killer.MaxHealth > 0 ? killer.Health / killer.MaxHealth * 100.0 : 100.0;
                if (killerHealthPercent <= Config.ComebackHealthThreshold)
                {
                    killerHints.Add(string.Format(Translation.ComebackHint, (int)killer.Health));

                    if (Config.Debug)
                        Log.Debug($"{killer.Nickname} got a comeback kill at {killer.Health} HP ({killerHealthPercent:F1}%).");
                }
            }

            if (killerHints.Count > 0)
                ShowPositionedHint(killer, string.Join("\n", killerHints));
        }

        private static void OnLeft(LeftEventArgs ev)
        {
            int id = ev.Player.Id;
            KillStreaks.Remove(id);
            DeathStreaks.Remove(id);
            LastKilledBy.Remove(id);
            MultiKills.Remove(id);
        }

        private static void ShowPositionedHint(Player player, string message)
        {
            string padding = new('\n', Math.Max(0, Config.HintLinePadding));
            player.ShowHint($"{padding}{message}", Config.HintDuration);
        }
    }
}