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
    }
}
