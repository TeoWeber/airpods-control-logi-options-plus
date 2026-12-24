namespace Loupedeck.ListeningModesPlugin
{
    using System;

    public class CycleModeCommand : AirPodsCommand
    {
        public CycleModeCommand()
            : base("Switch Listening Mode", "Switches between Noise Cancellation and Transparency")
        {
        }

        protected override void RunCommand(String actionParameter) => Report("Switch mode", AirPods.CycleMode());

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) =>
            AirPodsMonitor.Mode switch
            {
                ListeningMode.NoiseCancellation => "Mode: ANC",
                ListeningMode.Transparency => "Mode: Transparency",
                ListeningMode.Adaptive => "Mode: Adaptive",
                ListeningMode.Off => "Mode: Off",
                _ => "Switch Listening Mode",
            };
    }
}
