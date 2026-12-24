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

        protected static void Report(String action, Boolean ok)
        {
            if (ok)
            {
                PluginLog.Info($"{action}: ok");
            }
            else
            {
                PluginLog.Warning($"{action}: failed (AirPods not connected or feature not supported)");
            }
            AirPodsMonitor.Refresh();
        }
    }
}
