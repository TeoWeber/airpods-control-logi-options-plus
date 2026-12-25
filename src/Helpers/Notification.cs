namespace Loupedeck.ListeningModesPlugin
{
    using System;
    using System.Diagnostics;
    using System.Threading.Tasks;

    // Shows a macOS notification. The Actions Ring closes on click, so a message on the action would go unseen.
    internal static class Notification
    {
        private const String Script =
            "on run argv\ndisplay notification (item 2 of argv) with title (item 1 of argv)\nend run";

        // Replaced in the tests.
        internal static Action<String, String> Sender { get; set; } = Send;

        public static void Show(String title, String message) => Sender(title, message);

        private static void Send(String title, String message) => Task.Run(() =>
        {
            try
            {
                var info = new ProcessStartInfo("/usr/bin/osascript") { UseShellExecute = false };
                foreach (var arg in new[] { "-e", Script, title, message })
                {
                    info.ArgumentList.Add(arg);
                }
                using var process = Process.Start(info);
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    PluginLog.Warning($"Notification failed with code {process.ExitCode}");
                }
            }
            catch (Exception ex)
            {
                PluginLog.Warning(ex, "Could not show the notification");
            }
        });
    }
}
