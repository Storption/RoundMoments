namespace RoundMoments.Modules
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net;
    using System.Net.Http;
    using System.Runtime.Serialization.Json;
    using System.Security.Cryptography;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Xml;
    using System.Xml.Linq;
    using Exiled.API.Features;

    /// <summary>
    /// Checks GitHub for a newer release of this plugin and, if found, downloads it and restarts
    /// the server once the current round finishes to apply it.
    /// </summary>
    public static class AutoUpdate
    {
        private const string GitHubOwner = "Storption";
        private const string GitHubRepo = "RoundMoments";
        private const string DllFileName = "RoundMoments.dll";

        private static int downloadingFlag;
        private static bool restartPending;

        private static Config Config => Plugin.Instance!.Config;
        private static string CurrentDllPath => Path.Combine(Paths.Plugins, DllFileName);

        public static void RegisterEvents()
        {
            Exiled.Events.Handlers.Server.WaitingForPlayers += OnWaitingForPlayers;
            Exiled.Events.Handlers.Server.RoundStarted += OnRoundStarted;
        }

        public static void UnregisterEvents()
        {
            Exiled.Events.Handlers.Server.WaitingForPlayers -= OnWaitingForPlayers;
            Exiled.Events.Handlers.Server.RoundStarted -= OnRoundStarted;
            restartPending = false;
            Interlocked.Exchange(ref downloadingFlag, 0);
        }

        private static void OnWaitingForPlayers()
        {
            if (!Config.AutoUpdateEnabled)
                return;

            Config config = Config;
            Version currentVersion = Plugin.Instance!.Version;
            SynchronizationContext? mainContext = SynchronizationContext.Current;

            _ = Task.Run(() => CheckAsync(config, currentVersion, mainContext));
        }

        private static async Task CheckAsync(Config config, Version currentVersion, SynchronizationContext? mainContext)
        {
            Log.Info("[AutoUpdate] Checking for a newer release...");

            using HttpClient client = new();
            client.DefaultRequestHeaders.UserAgent.ParseAdd($"{GitHubRepo}-AutoUpdate");

            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            List<Release> releases;
            try
            {
                releases = await GetReleasesAsync(client);
            }
            catch (Exception ex)
            {
                Log.Error($"[AutoUpdate] Failed to check for updates - {ex.Message}");
                return;
            }

            if (releases.Count == 0)
            {
                if (config.Debug)
                    Log.Debug("[AutoUpdate] Could not find a release with a matching .dll asset.");

                return;
            }

            string? installedSha256 = GetInstalledSha256();
            Release? installed = installedSha256 is null ? null : releases.Find(release => string.Equals(release.Sha256, installedSha256, StringComparison.OrdinalIgnoreCase));
            Release current = installed ?? new Release(currentVersion);
            Release newest = releases[0];
            Release? latest = config.AutoUpdatePrereleases ? newest : releases.Find(release => !release.IsPrerelease);

            if (latest is null || latest.CompareTo(current) <= 0)
            {
                if (installed is not null && installed.Version > currentVersion)
                    Log.Warn($"[AutoUpdate] The {installed} release's .dll is already installed, but the loaded plugin reports v{currentVersion}. Restart the server if it hasn't restarted since the update; otherwise the release was built before its version was bumped and needs re-uploading.");
                else if (newest.CompareTo(current) > 0)
                    Log.Info($"[AutoUpdate] No update to install (current={current}, latest={newest}). {newest} is a pre-release and auto_update_prereleases is off.");
                else
                    Log.Info($"[AutoUpdate] Already up to date (current={current}, latest={newest}).");

                return;
            }

            if (latest.Sha256 is null)
            {
                Log.Warn($"[AutoUpdate] {latest} is available but the release has no SHA-256 digest to verify against - skipping the update.");
                return;
            }

            Log.Info($"[AutoUpdate] Newer release found - {current} -> {latest}. Downloading...");

            if (Interlocked.CompareExchange(ref downloadingFlag, 1, 0) != 0)
                return;

            try
            {
                byte[] newDllBytes = await client.GetByteArrayAsync(latest.DownloadUrl);

                if (!string.Equals(ComputeSha256(newDllBytes), latest.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    Log.Error("[AutoUpdate] The downloaded file failed its SHA-256 check - update aborted.");
                    return;
                }

                if (config.AutoUpdateBackup && File.Exists(CurrentDllPath))
                    File.Copy(CurrentDllPath, CurrentDllPath + ".backup", overwrite: true);

                File.WriteAllBytes(CurrentDllPath, newDllBytes);

                Log.Info("[AutoUpdate] Update downloaded and applied to disk.");

                if (config.AutoUpdateRestart)
                    ScheduleRestart(mainContext);
            }
            catch (Exception ex)
            {
                Log.Error($"[AutoUpdate] Failed to download or apply the update - {ex.Message}");
            }
            finally
            {
                Interlocked.Exchange(ref downloadingFlag, 0);
            }
        }

        private static void ScheduleRestart(SynchronizationContext? mainContext)
        {
            if (mainContext is null)
                RestartAfterRound();
            else
                mainContext.Post(_ => RestartAfterRound(), null);
        }

        private static void RestartAfterRound()
        {
            if (ServerStatic.StopNextRound != ServerStatic.NextRoundAction.DoNothing)
            {
                Log.Info("[AutoUpdate] A restart or shutdown is already scheduled - the update will load on the next start.");
                return;
            }

            Log.Info("[AutoUpdate] Restarting after this round to load the new version...");
            Server.ExecuteCommand("rnr");

            if (Round.IsStarted)
                AnnounceRestart();
            else
                restartPending = true;
        }

        private static void OnRoundStarted()
        {
            if (!restartPending)
                return;

            restartPending = false;
            AnnounceRestart();
        }

        private static void AnnounceRestart()
        {
            if (Plugin.Instance is null)
                return;

            string message = Plugin.Instance.Translation.AutoUpdateRestartBroadcast;
            if (string.IsNullOrWhiteSpace(message))
                return;

            Map.Broadcast(15, string.Format(message, GitHubRepo));
        }

        private static async Task<List<Release>> GetReleasesAsync(HttpClient client)
        {
            return ParseReleases(await client.GetByteArrayAsync($"https://api.github.com/repos/{GitHubOwner}/{GitHubRepo}/releases"));
        }

        private static List<Release> ParseReleases(byte[] json)
        {
            XElement root;
            using (XmlDictionaryReader reader = JsonReaderWriterFactory.CreateJsonReader(json, XmlDictionaryReaderQuotas.Max))
                root = XElement.Load(reader);

            List<Release> releases = new();
            foreach (XElement element in root.Elements())
            {
                if (element.Element("draft")?.Value != "true" && ParseRelease(element) is Release release)
                    releases.Add(release);
            }

            releases.Sort((left, right) => right.CompareTo(left));
            return releases;
        }

        private static Release? ParseRelease(XElement element)
        {
            XElement? asset = element.Element("assets")?.Elements()
                .FirstOrDefault(a => string.Equals(a.Element("name")?.Value, DllFileName, StringComparison.OrdinalIgnoreCase));

            string? downloadUrl = asset?.Element("browser_download_url")?.Value;
            string[] tag = (element.Element("tag_name")?.Value ?? string.Empty).TrimStart('v', 'V').Split(new[] { '-' }, 2);
            if (string.IsNullOrWhiteSpace(downloadUrl) || !Version.TryParse(tag[0], out Version? version))
                return null;

            string label = tag.Length > 1 ? tag[1] : string.Empty;
            string? digest = asset!.Element("digest")?.Value;

            return new Release(version, label)
            {
                IsPrerelease = label.Length > 0 || element.Element("prerelease")?.Value == "true",
                DownloadUrl = downloadUrl!,
                Sha256 = digest is not null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)
                    ? digest.Substring("sha256:".Length)
                    : null,
            };
        }

        // Null when the file can't be read, so the update still goes ahead.
        private static string? GetInstalledSha256()
        {
            try
            {
                return File.Exists(CurrentDllPath) ? ComputeSha256(File.ReadAllBytes(CurrentDllPath)) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static string ComputeSha256(byte[] bytes)
        {
            using SHA256 sha256 = SHA256.Create();
            return BitConverter.ToString(sha256.ComputeHash(bytes)).Replace("-", string.Empty);
        }

        private sealed class Release
        {
            private readonly string label;

            public Release(Version version, string label = "")
            {
                Version = version;
                this.label = label;
            }

            public Version Version { get; }

            public bool IsPrerelease { get; set; }

            public string DownloadUrl { get; set; } = string.Empty;

            public string? Sha256 { get; set; }

            public int CompareTo(Release other)
            {
                int result = Version.CompareTo(other.Version);
                if (result != 0)
                    return result;

                // A final release comes after its own pre-releases.
                if (label.Length == 0 || other.label.Length == 0)
                    return other.label.Length.CompareTo(label.Length);

                string[] parts = label.Split('.');
                string[] otherParts = other.label.Split('.');
                for (int i = 0; i < Math.Min(parts.Length, otherParts.Length) && result == 0; i++)
                {
                    result = int.TryParse(parts[i], out int number) && int.TryParse(otherParts[i], out int otherNumber)
                        ? number.CompareTo(otherNumber)
                        : string.CompareOrdinal(parts[i], otherParts[i]);
                }

                return result != 0 ? result : parts.Length.CompareTo(otherParts.Length);
            }

            public override string ToString() => label.Length == 0 ? $"v{Version}" : $"v{Version}-{label}";
        }
    }
}