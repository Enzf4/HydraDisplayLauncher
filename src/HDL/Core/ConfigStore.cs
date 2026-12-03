using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace HDL.Core
{
    internal enum LoadStatus { Ok, Missing, Corrupt }

    /// <summary>Reads and writes config.json with the BCL serializer (no NuGet).</summary>
    internal sealed class ConfigStore
    {
        public string FilePath { get; }

        public ConfigStore(string filePath) => FilePath = filePath;

        /// <summary>Loads the config. Missing → defaults. Corrupt → renamed to config.bad.json and defaults are written.</summary>
        public LoadStatus Load(out AppConfig config)
        {
            if (!File.Exists(FilePath))
            {
                config = new AppConfig();
                return LoadStatus.Missing;
            }

            try
            {
                config = Deserialize(File.ReadAllText(FilePath, Encoding.UTF8));
                return LoadStatus.Ok;
            }
            catch (Exception ex) when (!(ex is IOException) && !(ex is UnauthorizedAccessException))
            {
                var bad = Path.Combine(Path.GetDirectoryName(FilePath) ?? ".", "config.bad.json");
                Log.Warn($"config.json is invalid ({ex.GetType().Name}: {ex.Message}); moved to {bad} and recreated with defaults");
                if (File.Exists(bad)) File.Delete(bad);
                File.Move(FilePath, bad);
                config = new AppConfig();
                Save(config);
                return LoadStatus.Corrupt;
            }
        }

        /// <summary>Writes atomically: temp file, then replace.</summary>
        public void Save(AppConfig config)
        {
            var dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, Serialize(config), new UTF8Encoding(false));
            if (File.Exists(FilePath)) File.Replace(tmp, FilePath, null);
            else File.Move(tmp, FilePath);
        }

        public static string Serialize(AppConfig config)
        {
            config.Normalize();
            var serializer = new DataContractJsonSerializer(typeof(AppConfig));
            using (var ms = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.UTF8, false, true, "  "))
                {
                    serializer.WriteObject(writer, config);
                }
                // The BCL writer escapes "/" as "\/"; both are valid JSON, the plain form is easier to read.
                return Encoding.UTF8.GetString(ms.ToArray()).Replace("\\/", "/");
            }
        }

        public static AppConfig Deserialize(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("empty file");
            var serializer = new DataContractJsonSerializer(typeof(AppConfig));
            using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                var config = serializer.ReadObject(ms) as AppConfig;
                if (config == null) throw new FormatException("not a config object");
                return config.Normalize();
            }
        }
    }
}
