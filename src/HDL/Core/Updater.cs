using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace HDL.Core
{
    /// <summary>The newest published release, as GitHub describes it.</summary>
    internal sealed class ReleaseInfo
    {
        public Version Version { get; set; }
        public string PageUrl { get; set; }
        public string ZipUrl { get; set; }
        public string ShaUrl { get; set; }
    }

    /// <summary>A failed update, with a message meant for the user.</summary>
    internal sealed class UpdateException : Exception
    {
        public UpdateException(string message, Exception inner = null) : base(message, inner) { }
    }

    /// <summary>
    /// Asks GitHub for the latest release and replaces the installed exe with it. Only the settings
    /// window uses this: the logon flow never touches the network.
    /// </summary>
    internal static class Updater
    {
        private const string Repo = "https://github.com/Enzf4/HydraDisplayLauncher";

        /// <summary>
        /// Redirects to the newest release's page. Unlike api.github.com, it has no hourly limit per
        /// IP address, which shared addresses (offices, carrier NAT) can run out of.
        /// </summary>
        public const string LatestReleaseUrl = Repo + "/releases/latest";

        private static readonly Regex TagPath = new Regex(@"/releases/tag/([^/?#]+)$");

        private static readonly Regex VersionPrefix = new Regex(@"^v?(\d+)\.(\d+)(?:\.(\d+))?", RegexOptions.IgnoreCase);
        private static readonly Regex Sha256Hex = new Regex(@"^[0-9a-fA-F]{64}$");

        // ───────────────────────────── pure parts ─────────────────────────────

        /// <summary>"v1.2.0", "1.3", "v2.0.1-beta" or "1.2.0+abc" → major.minor.build; anything else → null.</summary>
        public static Version ParseVersion(string text)
        {
            var m = VersionPrefix.Match((text ?? "").Trim());
            if (!m.Success) return null;
            int build = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;
            return new Version(int.Parse(m.Groups[1].Value), int.Parse(m.Groups[2].Value), build);
        }

        public static bool IsNewer(Version latest, Version current)
            => latest != null && current != null && Normalize(latest) > Normalize(current);

        private static Version Normalize(Version v) => new Version(v.Major, v.Minor, Math.Max(0, v.Build));

        /// <summary>
        /// Builds the release from where /releases/latest redirects ("…/releases/tag/v1.3.0"). The
        /// asset names are fixed by the release workflow. Null when no release is published.
        /// </summary>
        public static ReleaseInfo FromTagUrl(string location)
        {
            var m = TagPath.Match(location ?? "");
            if (!m.Success) return null;
            var tag = Uri.UnescapeDataString(m.Groups[1].Value);
            var version = ParseVersion(tag);
            if (version == null) return null;

            string zip = $"{Repo}/releases/download/{tag}/HDL-{version.ToString(3)}-win-x64.zip";
            return new ReleaseInfo
            {
                Version = version,
                PageUrl = $"{Repo}/releases/tag/{tag}",
                ZipUrl = zip,
                ShaUrl = zip + ".sha256",
            };
        }

        /// <summary>The hash from a "hash  file name" line, lower case; null when there is none.</summary>
        public static string ParseSha256(string text)
        {
            var first = (text ?? "").Trim().Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            return first != null && Sha256Hex.IsMatch(first) ? first.ToLowerInvariant() : null;
        }

        public static string Sha256Of(string path)
        {
            using (var sha = SHA256.Create())
            using (var stream = File.OpenRead(path))
                return string.Concat(sha.ComputeHash(stream).Select(b => b.ToString("x2")));
        }

        /// <summary>Extracts HDL.exe (in the release folder or at the root) into <paramref name="dir"/>.</summary>
        public static string ExtractExe(string zipPath, string dir)
        {
            using (var zip = ZipFile.OpenRead(zipPath))
            {
                var entry = zip.Entries.FirstOrDefault(e => string.Equals(e.Name, AppPaths.ExeName, StringComparison.OrdinalIgnoreCase))
                    ?? throw new InvalidDataException("HDL.exe is not in the zip");
                Directory.CreateDirectory(dir);
                var target = Path.Combine(dir, AppPaths.ExeName);
                entry.ExtractToFile(target, true);
                return target;
            }
        }

        public static string OldPath(string installedExe) => installedExe + ".old";

        /// <summary>
        /// Moves the installed exe aside (Windows allows renaming a running exe) and copies the new
        /// one in its place. If the copy fails, the installed exe is put back.
        /// </summary>
        public static void Swap(string installedExe, string newExe)
        {
            var old = OldPath(installedExe);
            if (File.Exists(old)) File.Delete(old);
            File.Move(installedExe, old);
            try
            {
                File.Copy(newExe, installedExe);
            }
            catch
            {
                if (File.Exists(installedExe)) File.Delete(installedExe);
                File.Move(old, installedExe);
                throw;
            }
        }

        /// <summary>Deletes the exe an update moved aside. False while it is still running.</summary>
        public static bool CleanupOld(string installedExe)
        {
            var old = OldPath(installedExe);
            try
            {
                if (File.Exists(old)) File.Delete(old);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return false;
            }
        }

        // ───────────────────────────── network ─────────────────────────────

        /// <summary>The latest release, or null when GitHub cannot be reached or answers something unusable.</summary>
        public static ReleaseInfo CheckLatest(int timeoutMs = 8000)
        {
            try
            {
                var request = Request(LatestReleaseUrl, timeoutMs);
                request.Method = "HEAD";
                request.AllowAutoRedirect = false;
                string location;
                using (var response = (HttpWebResponse)request.GetResponse())
                    location = response.Headers[HttpResponseHeader.Location];
                var release = FromTagUrl(location);
                Log.Info(release == null ? "update check: no usable release" : $"update check: latest is {release.Version.ToString(3)}");
                return release;
            }
            catch (Exception ex)
            {
                // Best effort: offline, proxy, timeout or anything else simply means "no update shown".
                Log.Info("update check failed: " + ex.Message);
                return null;
            }
        }

        /// <summary>
        /// Downloads the release zip, checks it against the published SHA-256 and against the version
        /// GitHub announced, and returns the extracted HDL.exe. Nothing installed is touched.
        /// </summary>
        public static string Download(ReleaseInfo release)
        {
            var dir = Path.Combine(Path.GetTempPath(), "HDL-update-" + release.Version.ToString(3));
            try
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.CreateDirectory(dir);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new UpdateException(Strings.UpdateErrDownload, ex);
            }

            var zip = Path.Combine(dir, $"HDL-{release.Version.ToString(3)}-win-x64.zip");
            string expected;
            try
            {
                GetFile(release.ZipUrl, zip);
                expected = ParseSha256(GetString(release.ShaUrl, 15000));
            }
            catch (Exception ex) when (ex is WebException || ex is IOException)
            {
                throw new UpdateException(Strings.UpdateErrDownload, ex);
            }

            var actual = Sha256Of(zip);
            if (expected == null || actual != expected)
            {
                Log.Warn($"update: checksum mismatch (expected {expected ?? "none"}, got {actual})");
                throw new UpdateException(Strings.UpdateErrChecksum);
            }

            string exe;
            try { exe = ExtractExe(zip, Path.Combine(dir, "HDL")); }
            catch (Exception ex) when (ex is InvalidDataException || ex is IOException)
            {
                throw new UpdateException(string.Format(Strings.UpdateErrContent, release.Version.ToString(3)), ex);
            }

            Version inZip;
            try { inZip = AssemblyName.GetAssemblyName(exe).Version; }
            catch (Exception ex) when (ex is BadImageFormatException || ex is FileLoadException || ex is IOException)
            {
                throw new UpdateException(string.Format(Strings.UpdateErrContent, release.Version.ToString(3)), ex);
            }
            if (Normalize(inZip) != Normalize(release.Version))
                throw new UpdateException(string.Format(Strings.UpdateErrContent, release.Version.ToString(3)));

            Log.Info($"update: downloaded and verified {release.Version.ToString(3)} (sha256 {actual})");
            return exe;
        }

        private static HttpWebRequest Request(string url, int timeoutMs)
        {
            // .NET Framework follows the OS TLS defaults; make sure TLS 1.2 is on for older Windows 10 builds.
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.UserAgent = "HydraDisplayLauncher/" + Program.Version;
            request.Accept = "*/*";
            request.Timeout = timeoutMs;
            request.ReadWriteTimeout = timeoutMs;
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            return request;
        }

        private static string GetString(string url, int timeoutMs)
        {
            using (var response = Request(url, timeoutMs).GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
                return reader.ReadToEnd();
        }

        private static void GetFile(string url, string path)
        {
            using (var response = Request(url, 60000).GetResponse())
            using (var input = response.GetResponseStream())
            using (var output = File.Create(path))
                input.CopyTo(output);
        }
    }
}
