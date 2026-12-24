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
        private String _icon = "battery-empty";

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

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) =>
            PluginResources.ReadIcon(this._icon);

        // Follows the earbud with the lowest charge.
        private static String IconFor(params String[] levels)
        {
            var lowest = 101;
            foreach (var level in levels)
            {
                if (Int32.TryParse(level.TrimEnd('%'), out var value) && value < lowest)
                {
                    lowest = value;
                }
            }
            return lowest switch
            {
                > 100 or <= 10 => "battery-empty",
                <= 35 => "battery-low",
                <= 70 => "battery-medium",
                _ => "battery-full",
            };
        }

        private void Update()
        {
            if (Interlocked.Exchange(ref this._busy, 1) == 1)
            {
                return;
            }
            try
            {
                if (AirPods.ReadBattery() is var (left, right, box))
                {
                    this._text = $"L {left} R {right}{Environment.NewLine}Case {box}";
                    this._icon = IconFor(left, right);
                }
                else
                {
                    this._text = "No AirPods";
                    this._icon = "battery-empty";
                }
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
