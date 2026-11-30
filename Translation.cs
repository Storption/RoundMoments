namespace RoundMoments
{
    using System.ComponentModel;
    using Exiled.API.Interfaces;

    public class Translation : ITranslation
    {
        [Description("The hint shown to a player when they reach a kill streak. {0} is the streak count.")]
        public string KillStreakHint { get; set; } = "<color=#FFA500>You're on a {0}-kill streak!</color>";

        [Description("The line in the round-end summary naming who drew first blood. {0} is the player's name. Leave any summary line empty to leave it out.")]
        public string FirstBloodLine { get; set; } = "<color=#FF0000>First blood:</color> {0}";

        [Description("The line in the round-end summary naming who killed an SCP first (SCP-049-2s don't count). {0} is the player's name.")]
        public string FirstScpKillLine { get; set; } = "<color=#FF0000>First SCP down:</color> {0}";

        [Description("The line in the round-end summary naming who escaped first. {0} is the player's name, {1} is minutes into the round, {2} is seconds.")]
        public string FirstEscapeLine { get; set; } = "<color=#00FF00>First escape:</color> {0} <color=yellow>({1}m {2}s)</color>";

        [Description("The line in the round-end summary naming who killed the most enemies as a human. {0} is the player's name, {1} is the kill count.")]
        public string MostHumanKillsLine { get; set; } = "<color=#00FF00>Top human killer:</color> {0} <color=yellow>({1} kills)</color>";

        [Description("The line in the round-end summary naming who killed the most as an SCP. {0} is the player's name, {1} is the kill count.")]
        public string MostScpKillsLine { get; set; } = "<color=#FF0000>Top SCP killer:</color> {0} <color=yellow>({1} kills)</color>";

        [Description("The line in the round-end summary naming who dealt the most damage to SCPs. {0} is the player's name, {1} is the damage amount.")]
        public string MostScpDamageLine { get; set; } = "<color=#00FFFF>Most damage to SCPs:</color> {0} <color=yellow>({1})</color>";

        [Description("The line in the round-end summary naming who dealt the most damage to humans, as an SCP or a human. {0} is the player's name, {1} is the damage amount.")]
        public string MostHumanDamageLine { get; set; } = "<color=#FFA500>Most damage to humans:</color> {0} <color=yellow>({1})</color>";

        [Description("The line in the round-end summary naming which team was wiped out first. {0} is the team name.")]
        public string FirstTeamWipeLine { get; set; } = "<color=#FF0000>First team wiped out:</color> <color=yellow>{0}</color>";

        [Description("The message shown to a player when they reach a death streak. Sent as a broadcast so it doesn't clash with other plugins' hints. {0} is the death count.")]
        public string DeathStreakHint { get; set; } = "<color=#FF0000>You've died {0} times in a row without a kill.</color>";

        [Description("The broadcast shown to everyone for the round's first kill. {0} is the killer's name.")]
        public string FirstBloodBroadcast { get; set; } = "<color=#FF0000>First blood!</color> {0} drew first blood this round.";

        [Description("The hint shown to a player who gets a revenge kill. {0} is the name of the player they got revenge on.")]
        public string RevengeKillHint { get; set; } = "<color=#FFA500>Revenge!</color> You got payback on {0}.";

        [Description("The hint shown to a player who gets a kill while at critically low health. {0} is their current health.")]
        public string ComebackHint { get; set; } = "<color=#00FF00>Incredible!</color> You got a kill at only {0} HP.";

        [Description("The line in the round-end summary reporting who survived the longest. {0} is the player's name, {1} is minutes, {2} is seconds.")]
        public string LongestSurvivalLine { get; set; } = "<color=#FFA500>Longest survivor:</color> {0} <color=yellow>({1}m {2}s)</color>";

        [Description("The line in the round-end summary reporting the pair of players who killed each other the most. {0} and {1} are their names, {2} is the combined kill count between them.")]
        public string NemesisLine { get; set; } = "<color=#FF0000>Nemeses of the round:</color> {0} and {1} <color=yellow>({2} kills between them)</color>";

        [Description("The line in the round-end summary reporting who dealt the most damage without getting a kill. {0} is the player's name, {1} is the damage amount.")]
        public string MostDamageWithoutKillLine { get; set; } = "<color=#00FFFF>So close:</color> {0} dealt <color=yellow>{1}</color> damage without a single kill.";

        [Description("The SCP team's name as shown in the round-end summary.")]
        public string TeamNameScps { get; set; } = "SCPs";

        [Description("The Class D team's name as shown in the round-end summary.")]
        public string TeamNameClassD { get; set; } = "Class D";

        [Description("The Chaos Insurgency team's name as shown in the round-end summary.")]
        public string TeamNameChaosInsurgency { get; set; } = "Chaos Insurgency";

        [Description("The Foundation Forces team's name (NTF and Facility Guards) as shown in the round-end summary.")]
        public string TeamNameFoundationForces { get; set; } = "Foundation Forces";

        [Description("The Scientists team's name as shown in the round-end summary.")]
        public string TeamNameScientists { get; set; } = "Scientists";

        [Description("What CASSIE says when every SCP is dead. Only words in CASSIE's own vocabulary are spoken (unknown words are skipped), with its usual tokens like pitch_ and jam_. Leave a team's line empty for no announcement; the wipe still counts for the round summary.")]
        public string WipeCassieScps { get; set; } = "ALL SCPSUBJECTS HAVE BEEN SECURED .";

        [Description("What CASSIE says when every Class D is dead.")]
        public string WipeCassieClassD { get; set; } = "ALL CLASSD PERSONNEL HAVE BEEN SECURED .";

        [Description("What CASSIE says when every Chaos Insurgency member is dead.")]
        public string WipeCassieChaosInsurgency { get; set; } = "ALL CHAOSINSURGENCY PERSONNEL TERMINATED .";

        [Description("What CASSIE says when every member of the Foundation Forces is dead.")]
        public string WipeCassieFoundationForces { get; set; } = "ALL FOUNDATION PERSONNEL TERMINATED .";

        [Description("What CASSIE says when every Scientist is dead.")]
        public string WipeCassieScientists { get; set; } = "ALL SCIENTIST PERSONNEL TERMINATED .";

        [Description("The subtitles of CASSIE's announcement when every SCP is dead. These can be in any language; CASSIE's words above can't.")]
        public string WipeSubtitleScps { get; set; } = "All SCP subjects have been secured.";

        [Description("The subtitles of CASSIE's announcement when every Class D is dead.")]
        public string WipeSubtitleClassD { get; set; } = "All Class D personnel have been secured.";

        [Description("The subtitles of CASSIE's announcement when every Chaos Insurgency member is dead.")]
        public string WipeSubtitleChaosInsurgency { get; set; } = "All Chaos Insurgency personnel terminated.";

        [Description("The subtitles of CASSIE's announcement when every member of the Foundation Forces is dead.")]
        public string WipeSubtitleFoundationForces { get; set; } = "All Foundation personnel terminated.";

        [Description("The subtitles of CASSIE's announcement when every Scientist is dead.")]
        public string WipeSubtitleScientists { get; set; } = "All Scientist personnel terminated.";

        [Description("The broadcast shown to everyone when a plugin update has been installed and the server will restart once the round ends. {0} is the plugin's name. Leave empty to disable.")]
        public string AutoUpdateRestartBroadcast { get; set; } = "<color=orange>[Update]</color> {0} was updated - the server will restart after this round to apply it.";
    }
}