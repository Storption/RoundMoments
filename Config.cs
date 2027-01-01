namespace RoundMoments
{
    using System.ComponentModel;
    using Exiled.API.Interfaces;

    public class Config : IConfig
    {
        [Description("Whether the plugin is enabled.")]
        public bool IsEnabled { get; set; } = true;

        [Description("Whether debug messages are shown.")]
        public bool Debug { get; set; } = false;

        [Description("The number of consecutive kills required to trigger a kill streak announcement.")]
        public int KillStreakThreshold { get; set; } = 3;

        [Description("The number of consecutive deaths (without a kill in between) required to trigger a death streak announcement.")]
        public int DeathStreakThreshold { get; set; } = 3;

        [Description("How long, in seconds, hints (and the death streak message) shown to individual players stay visible.")]
        public float HintDuration { get; set; } = 5;

        [Description("How many blank lines to pad hints with, controlling their vertical position on screen. More lines pushes the hint higher up.")]
        public int HintLinePadding { get; set; } = 15;

        [Description("Whether the kill streak feature is enabled.")]
        public bool KillStreakEnabled { get; set; } = true;

        [Description("Whether the death streak feature is enabled.")]
        public bool DeathStreakEnabled { get; set; } = true;

        [Description("Whether the first blood announcement is enabled.")]
        public bool FirstBloodEnabled { get; set; } = true;

        [Description("How long, in seconds, the first blood broadcast stays visible.")]
        public int FirstBloodBroadcastDuration { get; set; } = 5;

        [Description("Whether the revenge kill callout is enabled.")]
        public bool RevengeKillEnabled { get; set; } = true;

        [Description("Whether the comeback/underdog callout is enabled.")]
        public bool ComebackEnabled { get; set; } = true;

        [Description("The maximum health percentage (0-100) a player can have been at to qualify for a comeback callout after getting a kill.")]
        public int ComebackHealthThreshold { get; set; } = 20;

        [Description("Whether ending another player's kill streak is called out to the killer. The streak has to have reached the kill streak threshold.")]
        public bool ShutdownEnabled { get; set; } = true;

        [Description("Whether several kills in quick succession (double kill, triple kill and so on) are called out to the killer.")]
        public bool MultiKillEnabled { get; set; } = true;

        [Description("The most time, in seconds, between two kills for them to count towards the same multi kill.")]
        public float MultiKillWindow { get; set; } = 4;

        [Description("Whether the team wipe announcement is enabled.")]
        public bool TeamWipeEnabled { get; set; } = true;

        [Description("Whether a Scientists team wipe triggers a team wipe announcement too. Only applies while TeamWipeEnabled is on.")]
        public bool TeamWipeIncludeScientists { get; set; } = true;

        [Description("Whether CASSIE announces a team down to its last living member, by a death. The lines are in the translation file (last_survivor_...).")]
        public bool LastSurvivorEnabled { get; set; } = true;

        [Description("How long, in seconds, the round-end summary broadcast stays visible.")]
        public int RoundSummaryDuration { get; set; } = 10;

        [Description("How long, in seconds, to wait after the round ends before showing the round-end summary. Raise it if another plugin's round-end broadcast clears the summary.")]
        public int RoundSummaryDelaySeconds { get; set; } = 1;

        [Description("The round-end summary broadcast's text size, as a percentage of the default size.")]
        public int RoundSummaryTextSizePercent { get; set; } = 65;

        [Description("Whether to check for and automatically install updates.")]
        public bool AutoUpdateEnabled { get; set; } = true;

        [Description("Whether to install pre-releases too, as soon as they're out. They can need a newer version of the game or EXILED than this server has. When off, a newer pre-release is only mentioned in the log.")]
        public bool AutoUpdatePrereleases { get; set; } = false;

        [Description("Whether to keep a backup of the previous .dll before replacing it with an update.")]
        public bool AutoUpdateBackup { get; set; } = false;

        [Description("Whether to automatically restart the server once the current round ends, to apply a downloaded update. Never restarts mid-round.")]
        public bool AutoUpdateRestart { get; set; } = true;
    }
}