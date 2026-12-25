namespace Loupedeck.ListeningModesPlugin
{
    using System;

    public class MicrophoneCommand : AirPodsCommand
    {
        public MicrophoneCommand()
            : base("Mute Microphone", "Mutes or unmutes the AirPods microphone")
        {
        }

        protected override void RunCommand(String actionParameter) => AirPodsMonitor.Report("Microphone", AirPods.ToggleMicrophone());

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) =>
            AirPodsMonitor.MicrophoneMuted switch
            {
                true => "Unmute Microphone",
                false => "Mute Microphone",
                null => "Microphone (not connected)",
            };

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) =>
            PluginResources.ReadStateIcon(AirPodsMonitor.MicrophoneMuted == true ? "mic-muted" : "mic-on");
    }
}
