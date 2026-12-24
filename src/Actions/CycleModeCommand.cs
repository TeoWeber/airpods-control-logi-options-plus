namespace Loupedeck.ListeningModesPlugin
{
    using System;

    public class CycleModeCommand : AirPodsCommand
    {
        public CycleModeCommand()
            : base("Switch Listening Mode", "Switches between the listening modes chosen in the AirPods settings")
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

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) =>
            PluginResources.ReadIcon(AirPodsMonitor.Mode switch
            {
                ListeningMode.NoiseCancellation => "mode-anc",
                ListeningMode.Transparency => "mode-transparency",
                ListeningMode.Adaptive => "mode-adaptive",
                ListeningMode.Off => "mode-off",
                _ => "mode-unknown",
            });
    }
}
