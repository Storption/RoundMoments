<p align="center"><img src="logo.svg" width="160" alt="RoundMoments logo"></p>

<h1 align="center">RoundMoments</h1>

<p align="center">
  <a href="https://github.com/Storption/RoundMoments/releases/latest"><img src="https://img.shields.io/github/downloads/Storption/RoundMoments/total?style=for-the-badge&logo=github&color=blue" alt="Downloads"></a>
  <a href="https://github.com/Storption/RoundMoments/releases/latest"><img src="https://img.shields.io/github/v/release/Storption/RoundMoments?include_prereleases&style=for-the-badge&logo=github&label=Latest%20Release&color=green" alt="Latest release"></a>
  <a href="https://join.storption.com"><img src="https://img.shields.io/discord/1114170053949128817?style=for-the-badge&color=5865F2&logo=discord&label=Discord&logoColor=white" alt="Discord"></a>
</p>

An [EXILED](https://github.com/ExMod-Team/EXILED) plugin for SCP: Secret Laboratory that announces the notable moments of a round - kill streaks, multi kills, first blood, comebacks, revenge kills, team wipes - plus a stats summary at round end.

## How it works

- **Kill streaks** - a hint shown to a player once their consecutive kills reach a configurable threshold, resetting when they die.
- **Shutdowns** - a hint for ending another player's kill streak, once it had reached that threshold.
- **Multi kills** - a hint for several kills in quick succession: double kill, triple kill, quad kill and beyond, each within `multi_kill_window` seconds of the last.
- **Death streaks** - the inverse: a message shown after too many deaths in a row without landing a kill.
- **First blood** - a broadcast to everyone the moment the round's first kill happens.
- **Revenge kills** - a hint when a player kills the specific person who killed them last.
- **Comeback/underdog kills** - a hint when a player gets a kill while at critically low health.
- **Team wipes** - a CASSIE announcement (its words and subtitles in the translation file), alarm and all, when an entire team (SCPs, Class-D, Scientists, Chaos Insurgency, or Foundation Forces) is fully eliminated by death - an escaping player recruited into another team doesn't count as a wipe. Scientists can be left out with `team_wipe_include_scientists`.
- **Last survivor** - a CASSIE announcement when a team is down to its last living member by a death, one of three lines per team picked at random (all editable, and you can add more, in the translation file's `last_survivor_...` lists: CASSIE's words, a `|`, then the subtitles). It waits for CASSIE to finish, and is skipped if the last member dies too in the meantime. Custom teams can give their own lines. Off with `last_survivor_enabled`.
- **Round-end summary** - a broadcast, shown shortly after the round ends, covering the round's first blood, the first SCP killed, the first team wiped out, the first escape, the longest-surviving human, the top human and SCP killers, the biggest "nemesis" pairing (two players who killed each other at least twice), whoever dealt the most damage to SCPs, whoever dealt the most damage to humans, and whoever dealt the most damage without ever landing a kill. It ends with each player's own kills, deaths and damage, which only they see. Any line can be turned off by leaving its translation empty.
- **Colored names** - every player name shown by this plugin uses the color of the role they had at that moment (the role they killed or died as), not whatever they are when the message appears.
- **Auto-update** - checks this plugin's own GitHub repo for a newer release, and if found, downloads and applies it automatically, restarting the server once the current round ends. Pre-releases are only mentioned in the server log, unless `auto_update_prereleases` is on.

*Teamkills don't count towards any kill callout or stat, and a player's side is judged by the role they had when they dealt the damage (or by their custom team, if another plugin registered one) - so a grenade that lands after its thrower died still counts. A death in the Pocket Dimension counts as a kill for the SCP-106 who sent the player there. If one kill triggers several hints, they're shown together as a single hint.*

## Requirements

- [EXILED](https://github.com/ExMod-Team/EXILED) 10.0.0 or later

## Installation

1. Download the latest `RoundMoments.dll` from the [Releases](https://github.com/Storption/RoundMoments/releases) page.
2. Place it in your server's EXILED plugins folder (`%AppData%\EXILED\Plugins` on Windows, `~/.config/EXILED/Plugins` on Linux).
3. Restart your server. A default config will be generated on first load.

## Config

```yaml
# Whether the plugin is enabled.
is_enabled: true
# Whether debug messages are shown.
debug: false
# The number of consecutive kills required to trigger a kill streak announcement.
kill_streak_threshold: 3
# The number of consecutive deaths (without a kill in between) required to trigger a death streak announcement.
death_streak_threshold: 3
# How long, in seconds, hints (and the death streak message) shown to individual players stay visible.
hint_duration: 5
# How many blank lines to pad hints with, controlling their vertical position on screen. More lines pushes the hint higher up.
hint_line_padding: 15
# Whether the kill streak feature is enabled.
kill_streak_enabled: true
# Whether the death streak feature is enabled.
death_streak_enabled: true
# Whether the first blood announcement is enabled.
first_blood_enabled: true
# How long, in seconds, the first blood broadcast stays visible.
first_blood_broadcast_duration: 5
# Whether the revenge kill callout is enabled.
revenge_kill_enabled: true
# Whether the comeback/underdog callout is enabled.
comeback_enabled: true
# The maximum health percentage (0-100) a player can have been at to qualify for a comeback callout after getting a kill.
comeback_health_threshold: 20
# Whether ending another player's kill streak is called out to the killer. The streak has to have reached the kill streak threshold.
shutdown_enabled: true
# Whether several kills in quick succession (double kill, triple kill and so on) are called out to the killer.
multi_kill_enabled: true
# The most time, in seconds, between two kills for them to count towards the same multi kill.
multi_kill_window: 4
# Whether the team wipe announcement is enabled.
team_wipe_enabled: true
# Whether a Scientists team wipe triggers a team wipe announcement too. Only applies while TeamWipeEnabled is on.
team_wipe_include_scientists: true
# Whether CASSIE announces a team down to its last living member, by a death. The lines are in the translation file (last_survivor_...).
last_survivor_enabled: true
# How long, in seconds, the round-end summary broadcast stays visible.
round_summary_duration: 10
# How long, in seconds, to wait after the round ends before showing the round-end summary. Raise it if another plugin's round-end broadcast clears the summary.
round_summary_delay_seconds: 1
# The round-end summary broadcast's text size, as a percentage of the default size.
round_summary_text_size_percent: 65
# Whether to check for and automatically install updates.
auto_update_enabled: true
# Whether to install pre-releases too, as soon as they're out. They can need a newer version of the game or EXILED than this server has. When off, a newer pre-release is only mentioned in the log.
auto_update_prereleases: false
# Whether to keep a backup of the previous .dll before replacing it with an update.
auto_update_backup: false
# Whether to automatically restart the server once the current round ends, to apply a downloaded update. Never restarts mid-round.
auto_update_restart: true
```

All hint and broadcast text is configurable via the generated translation file, including every message's exact wording, and so are the team wipe announcements (from v1.9.0): what CASSIE says (`wipe_cassie_scps`, `wipe_cassie_class_d`, `wipe_cassie_chaos_insurgency`, `wipe_cassie_foundation_forces`, `wipe_cassie_scientists`; empty turns that team's announcement off) and their subtitles (`wipe_subtitle_...`, the same names). CASSIE can only say words in its own vocabulary, so its lines stay English; the subtitles can be in any language.

## For developers

RoundMoments has a small public API for plugins that add their own teams or roles, such as a custom faction made of Tutorials. A registered team:

- decides teamkills: members, and members and their allies, are on one side; any other kill involving a member is an enemy kill. Without a custom team on either side, the game's own rule applies.
- colors its members' names in kill hints and the round summary.
- gets a team-wipe announcement when its last living member dies, and can appear as the round summary's first team wiped out.

Vanilla teams aren't affected: a custom team built on vanilla roles still counts towards its vanilla team's wipe too.

```csharp
using PlayerRoles;
using RoundMoments.API;

CustomTeam team = new(
    "Serpent's Hand",                        // shown in the round summary
    player => IsSerpentsHand(player),         // your own membership check
    "ALL SERPENTS HAND PERSONNEL TERMINATED .", // CASSIE when the team is wiped out, or empty for none
    "All Serpent's Hand personnel terminated.")
{
    Color = "#FF96DE",        // members' names, or null for their role's color
    Allies = Faction.SCP,     // the vanilla faction it fights alongside, or null for none
    TracksWipe = true,        // false for a "team" that's really one role, so its death isn't a wipe
    TracksSurvival = true,    // false for SCPs on a human role, so they can't be the longest survivor
    LastSurvivorLines = new[] // CASSIE when only one member is left: words | subtitles, one picked at random
    {
        "WARNING . LAST SERPENTS HAND INTRUDER DETECTED | Warning. Last Serpent's Hand intruder detected.",
    },
};

CustomTeams.Register(team);   // in OnEnabled
CustomTeams.Unregister(team); // in OnDisabled
```

- The membership check runs while a player is dying, before their role changes, so it can still see them as a member, and for a killer still on the life they killed with. Exceptions it throws are logged and treated as "not a member".
- Available from v1.5.0; `Color`, `Allies` and `TracksWipe` from v1.6.0, `TracksSurvival` from v1.8.0, `LastSurvivorLines` from v1.10.0. To make RoundMoments optional, reference `RoundMoments.dll` without copying it, put every call to `RoundMoments.API` in one class of its own, and only call that class when `Exiled.Loader.Loader.Plugins` contains a new enough RoundMoments. A plugin that requires RoundMoments can call the API directly.
