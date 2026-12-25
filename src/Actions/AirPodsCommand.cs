namespace Loupedeck.ListeningModesPlugin
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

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

        // Explains for a few seconds, on the pressed action, why the mode did not change.
        private String _notice;
        private String _noticeParameter;
        private Int32 _noticeId;

        protected Boolean HasNotice(String actionParameter) => this._notice != null && this._noticeParameter == actionParameter;

        protected String Notice => this._notice;

        protected void ReportMode(String action, Boolean ok, String actionParameter)
        {
            AirPodsMonitor.Report(action, ok);
            var id = Interlocked.Increment(ref this._noticeId);
            this._noticeParameter = actionParameter;
            this._notice = ok || !AirPodsMonitor.Connected ? null
                : AirPods.IsOneMissingFromEar() ? "Wear both AirPods" : "Mode not available";
            this.Redraw();

            if (this._notice != null)
            {
                Task.Delay(4000).ContinueWith(_ =>
                {
                    if (id == this._noticeId)
                    {
                        this._notice = null;
                        this.Redraw();
                    }
                });
            }
        }
    }
}
