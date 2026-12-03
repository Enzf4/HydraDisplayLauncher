using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;
using HDL.Core;
using HDL.Native;
using HDL.UI;

namespace HDL
{
    internal static class Program
    {
        public static string Version
        {
            get
            {
                var v = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0";
                int plus = v.IndexOf('+'); // drop the "+commit" suffix the SDK adds
                return plus > 0 ? v.Substring(0, plus) : v;
            }
        }

        [STAThread]
        private static int Main(string[] args)
        {
            Log.Init(AppPaths.LogFile, LogLevel.Info);
            var a = args.Select(x => x.Trim().ToLowerInvariant()).ToList();
            CleanupAfterUpdate();

            try
            {
                if (a.Count == 0) return RunUi();

                switch (a[0])
                {
                    case "--startup":
                        return StartupRunner.Run(dryRun: false, forced: null);

                    case "--dry-run":
                        AttachConsoleIfNeeded();
                        Log.EchoToConsole = true;
                        return StartupRunner.Run(dryRun: true, forced: null);

                    case "--list-displays":
                        AttachConsoleIfNeeded();
                        Console.WriteLine();
                        Console.WriteLine(ToJson(new DisplayDetector().GetActive()));
                        return 0;

                    case "--force" when a.Count > 1 && (a[1] == "bigpicture" || a[1] == "desktop"):
                        return StartupRunner.Run(dryRun: false, forced: a[1] == "bigpicture" ? Mode.BigPicture : Mode.Desktop);

                    default:
                        AttachConsoleIfNeeded();
                        Console.WriteLine();
                        Console.WriteLine(Strings.Usage);
                        return 1;
                }
            }
            catch (Exception ex)
            {
                Log.Error("unhandled: " + ex);
                if (a.Count == 0) MessageBox.Show(Strings.ErrorPrefix + "\n\n" + ex.Message, Strings.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        private static int RunUi()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            // Settings live in the installed copy only: anywhere else, HDL offers to install itself.
            Application.Run(AppPaths.IsRunningInstalled ? (Form)new ConfigForm() : new InstallForm());
            return 0;
        }

        /// <summary>
        /// An update leaves the previous exe as HDL.exe.old. Right after an update it is still
        /// running for a moment, so keep trying in the background for a few seconds.
        /// </summary>
        private static void CleanupAfterUpdate()
        {
            if (!AppPaths.IsRunningInstalled || !File.Exists(Updater.OldPath(AppPaths.InstalledExe))) return;
            System.Threading.ThreadPool.QueueUserWorkItem(_ =>
            {
                for (int i = 0; i < 20 && !Updater.CleanupOld(AppPaths.InstalledExe); i++)
                    System.Threading.Thread.Sleep(500);
            });
        }

        /// <summary>
        /// HDL is a GUI-subsystem app, so it has no console of its own. When run from a terminal, write
        /// to the parent's console — unless stdout was redirected (e.g. piped), which already works.
        /// </summary>
        private static void AttachConsoleIfNeeded()
        {
            var handle = User32.GetStdHandle(User32.STD_OUTPUT_HANDLE);
            if (handle == IntPtr.Zero || handle == new IntPtr(-1))
                User32.AttachConsole(User32.ATTACH_PARENT_PROCESS);
        }

        private static string ToJson(IList<DisplayInfo> displays)
        {
            var serializer = new DataContractJsonSerializer(typeof(List<DisplayInfo>));
            using (var ms = new MemoryStream())
            {
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.UTF8, false, true, "  "))
                    serializer.WriteObject(writer, displays.ToList());
                return Encoding.UTF8.GetString(ms.ToArray()).Replace("\\/", "/");
            }
        }
    }
}
