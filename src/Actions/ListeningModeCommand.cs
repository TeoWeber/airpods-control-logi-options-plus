namespace Loupedeck.ListeningModesPlugin
{
    using System;
    using System.Collections.Generic;

    // One action per listening mode.
    public class ListeningModeCommand : AirPodsCommand
    {
        internal static readonly Dictionary<String, (ListeningMode Mode, String Name)> Modes = new()
        {
            ["anc"] = (ListeningMode.NoiseCancellation, "Noise Cancellation"),
            ["adaptive"] = (ListeningMode.Adaptive, "Adaptive"),
            ["transparency"] = (ListeningMode.Transparency, "Transparency"),
        };

        public ListeningModeCommand()
            : base()
        {
            foreach (var (key, value) in Modes)
            {
                this.AddParameter(key, value.Name, "Listening Mode");
            }
        }

        protected override void Redraw()
        {
            foreach (var key in Modes.Keys)
            {
                this.ActionImageChanged(key);
            }
        }

        protected override void RunCommand(String actionParameter)
        {
            if (actionParameter != null && Modes.TryGetValue(actionParameter, out var m))
            {
                this.ReportMode(m.Name, AirPods.SetMode(m.Mode), actionParameter);
            }
        }

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) =>
            this.HasNotice(actionParameter) ? this.Notice
            : actionParameter != null && Modes.TryGetValue(actionParameter, out var m)
                ? (AirPodsMonitor.Mode == m.Mode ? "✓ " : "") + m.Name + (AirPodsMonitor.Connected ? "" : " (not connected)")
                : "Listening Mode";

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) =>
            this.HasNotice(actionParameter) ? PluginResources.ReadStateIcon("wear-both")
            : actionParameter != null && Modes.TryGetValue(actionParameter, out var m)
                ? PluginResources.ReadStateIcon($"mode-{actionParameter}{(AirPodsMonitor.Mode == m.Mode ? "-active" : "")}")
                : PluginResources.ReadStateIcon("mode-unknown");
    }
}
