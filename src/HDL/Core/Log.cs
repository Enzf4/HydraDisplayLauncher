using System;
using System.IO;
using System.Text;

namespace HDL.Core
{
    internal enum LogLevel { Debug, Info, Warn, Error }

    /// <summary>Tiny append-only log with a single rotation (hdl.log → hdl.1.log at 256 KB).</summary>
    internal static class Log
    {
        private const long MaxBytes = 256 * 1024;
        private static readonly object Gate = new object();
        private static string _path;
        private static LogLevel _min = LogLevel.Info;

        /// <summary>Also write each line to stdout (used by --dry-run).</summary>
        public static bool EchoToConsole { get; set; }

        public static void Init(string path, LogLevel min)
        {
            _path = path;
            _min = min;
        }

        public static LogLevel ParseLevel(string value)
            => Enum.TryParse(value, true, out LogLevel l) ? l : LogLevel.Info;

        public static void Debug(string message) => Write(LogLevel.Debug, message);
        public static void Info(string message) => Write(LogLevel.Info, message);
        public static void Warn(string message) => Write(LogLevel.Warn, message);
        public static void Error(string message) => Write(LogLevel.Error, message);

        private static void Write(LogLevel level, string message)
        {
            if (level < _min) return;
            var line = $"{DateTimeOffset.Now:yyyy-MM-ddTHH:mm:ss.fffzzz} {level.ToString().ToUpperInvariant(),-5} {message}";
            if (EchoToConsole) Console.WriteLine(line);
            if (_path == null) return;

            lock (Gate)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(_path));
                    var file = new FileInfo(_path);
                    if (file.Exists && file.Length > MaxBytes)
                    {
                        var old = Path.Combine(file.DirectoryName, Path.GetFileNameWithoutExtension(_path) + ".1" + file.Extension);
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(_path, old);
                    }
                    File.AppendAllText(_path, line + Environment.NewLine, Encoding.UTF8);
                }
                catch
                {
                    // Logging must never break the launcher.
                }
            }
        }
    }
}
