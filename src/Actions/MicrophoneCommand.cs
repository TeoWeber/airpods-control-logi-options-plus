namespace Loupedeck.ListeningModesPlugin
{
    using System;

    public class MicrophoneCommand : AirPodsCommand
    {
        public MicrophoneCommand()
            : base("Mute Microphone", "Mutes or unmutes the AirPods microphone")
        {
        }

        protected override void RunCommand(String actionParameter) => Report("Microphone", AirPods.ToggleMicrophone());

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) =>
            AirPodsMonitor.MicrophoneMuted switch
            {
                true => "Microphone Muted",
                false => "Mute Microphone",
                null => "Microphone",
            };
    }
}
