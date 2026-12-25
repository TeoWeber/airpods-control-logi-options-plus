namespace Loupedeck.ListeningModesPlugin
{
    using System;
    using System.Collections.Generic;

    // One action per combination of modes, so that each user can pick a cycle.
    // Not an ActionEditorCommand with checkboxes: its icon did not follow the state on the Actions Ring.
    public class CycleModeCommand : AirPodsCommand
    {
        private const String DefaultCycle = "anc-transparency";

        private static readonly Dictionary<String, (String Name, ListeningMode[] Modes)> Cycles = new()
        {
            [DefaultCycle] = ("ANC / Transparency", new[] { ListeningMode.NoiseCancellation, ListeningMode.Transparency }),
            ["anc-adaptive"] = ("ANC / Adaptive", new[] { ListeningMode.NoiseCancellation, ListeningMode.Adaptive }),
            ["adaptive-transparency"] = ("Adaptive / Transparency", new[] { ListeningMode.Adaptive, ListeningMode.Transparency }),
            ["all"] = ("ANC / Adaptive / Transparency", new[] { ListeningMode.NoiseCancellation, ListeningMode.Adaptive, ListeningMode.Transparency }),
        };

        public CycleModeCommand()
            : base()
        {
            foreach (var (key, value) in Cycles)
            {
                this.AddParameter(key, value.Name, "Switch Listening Mode");
            }
        }

        protected override void Redraw()
        {
            this.ActionImageChanged();
            foreach (var key in Cycles.Keys)
            {
                this.ActionImageChanged(key);
            }
        }

        protected override void RunCommand(String actionParameter)
        {
            var (name, modes) = actionParameter != null && Cycles.TryGetValue(actionParameter, out var cycle) ? cycle : Cycles[DefaultCycle];
            this.ReportMode($"Switch mode ({name})", AirPods.CycleMode(modes), actionParameter);
        }

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) =>
            this.HasNotice(actionParameter) ? this.Notice : AirPodsMonitor.Mode switch
            {
                ListeningMode.NoiseCancellation => "Mode: ANC",
                ListeningMode.Transparency => "Mode: Transparency",
                ListeningMode.Adaptive => "Mode: Adaptive",
                ListeningMode.Off => "Mode: Off",
                _ => AirPodsMonitor.Connected ? "Switch Listening Mode" : "Switch Mode (not connected)",
            };

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) =>
            PluginResources.ReadStateIcon(this.HasNotice(actionParameter) ? "wear-both" : AirPodsMonitor.Mode switch
            {
                ListeningMode.NoiseCancellation => "mode-anc",
                ListeningMode.Transparency => "mode-transparency",
                ListeningMode.Adaptive => "mode-adaptive",
                ListeningMode.Off => "mode-off",
                _ => "mode-unknown",
            });
    }
}
