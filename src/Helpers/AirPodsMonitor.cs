namespace Loupedeck.ListeningModesPlugin
{
    using System;
    using System.Threading;

    // Polls the state. Reads come from CoreAudio's local cache, so they are cheap.
    internal static class AirPodsMonitor
    {
        private static readonly Object Gate = new();
        private static Timer _timer;

        public static event Action Changed;

        public static Boolean Connected { get; private set; }
        public static ListeningMode Mode { get; private set; }
        public static Boolean? MicrophoneMuted { get; private set; }
        public static Boolean IsOutput { get; private set; }

        public static void Start() => _timer = new Timer(_ => Refresh(), null, 0, 2000);

        public static void Stop()
        {
            _timer?.Dispose();
            _timer = null;
        }

        // Logs the result of an action and shows the new state right away.
        public static void Report(String action, Boolean ok)
        {
            if (ok)
            {
                PluginLog.Info($"{action}: ok");
            }
            else
            {
                PluginLog.Warning($"{action}: failed (AirPods not connected or feature not supported)");
            }
            Refresh();
        }

        public static void Refresh()
        {
            try
            {
                lock (Gate)
                {
                    var (connected, mode, muted, output) = (AirPods.IsConnected(), AirPods.GetMode(), AirPods.IsMicrophoneMuted(), AirPods.IsOutput());
                    if (connected == Connected && mode == Mode && muted == MicrophoneMuted && output == IsOutput)
                    {
                        return;
                    }
                    (Connected, Mode, MicrophoneMuted, IsOutput) = (connected, mode, muted, output);
                }
                Changed?.Invoke();
            }
            catch (Exception ex)
            {
                PluginLog.Error(ex, "Could not read the AirPods state");
            }
        }
    }
}
