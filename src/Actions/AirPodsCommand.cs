namespace Loupedeck.ListeningModesPlugin
{
    using System;

    // Base action: redraws when the state changes, including changes made outside the plugin.
    public abstract class AirPodsCommand : PluginDynamicCommand
    {
        protected AirPodsCommand()
            : base()
        {
        }

        protected AirPodsCommand(String displayName, String description)
            : base(displayName, description, "AirPods")
        {
        }

        protected override Boolean OnLoad()
        {
            AirPodsMonitor.Changed += this.Redraw;
            return true;
        }

        protected override Boolean OnUnload()
        {
            AirPodsMonitor.Changed -= this.Redraw;
            return true;
        }

        protected virtual void Redraw() => this.ActionImageChanged();

        // Reports a mode change and tells the user why it did not happen.
        protected static void ReportMode(String action, Boolean ok, params ListeningMode[] modes)
        {
            AirPodsMonitor.Report(action, ok);
            if (ok)
            {
                return;
            }
            Notification.Show("Listening mode not changed",
                !AirPodsMonitor.Connected ? "Connect your AirPods to this Mac."
                : !AirPods.CanSwitchTo(modes) ? "These AirPods do not have this mode."
                : AirPods.IsOneMissingFromEar() ? "Wear both AirPods to use this mode."
                : "This mode is not available right now.");
        }
    }
}
