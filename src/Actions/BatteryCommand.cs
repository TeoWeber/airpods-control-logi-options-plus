namespace Loupedeck.ListeningModesPlugin
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;

    // Shows the battery. Refreshes every 5 minutes and on click.
    public class BatteryCommand : PluginDynamicCommand
    {
        private Timer _timer;
        private Int32 _busy;
        private String _text = "Battery";

        public BatteryCommand()
            : base("Battery", "Shows the AirPods battery; click to refresh", "AirPods")
        {
        }

        protected override Boolean OnLoad()
        {
            this._timer = new Timer(_ => this.Update(), null, TimeSpan.Zero, TimeSpan.FromMinutes(5));
            return true;
        }

        protected override Boolean OnUnload()
        {
            this._timer?.Dispose();
            return true;
        }

        protected override void RunCommand(String actionParameter) => Task.Run(this.Update);

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => this._text;

        private void Update()
        {
            if (Interlocked.Exchange(ref this._busy, 1) == 1)
            {
                return;
            }
            try
            {
                this._text = AirPods.ReadBattery() is var (left, right, box)
                    ? $"L {left} R {right}{Environment.NewLine}Case {box}"
                    : "No AirPods";
                this.ActionImageChanged();
                PluginLog.Info("Battery refreshed");
            }
            catch (Exception ex)
            {
                PluginLog.Error(ex, "Could not read the battery");
            }
            finally
            {
                Interlocked.Exchange(ref this._busy, 0);
            }
        }
    }
}
