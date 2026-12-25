namespace Loupedeck.ListeningModesPlugin
{
    using System;

    public class UseAsOutputCommand : AirPodsCommand
    {
        public UseAsOutputCommand()
            : base("Listen on AirPods", "Makes the connected AirPods the sound output of the Mac")
        {
        }

        protected override void RunCommand(String actionParameter) => AirPodsMonitor.Report("Listen on AirPods", AirPods.UseAsOutput());

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) =>
            (AirPodsMonitor.IsOutput ? "✓ " : "") + "Listen on AirPods" + (AirPodsMonitor.Connected ? "" : " (not connected)");

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) =>
            PluginResources.ReadStateIcon(AirPodsMonitor.IsOutput ? "output-active" : "output");
    }
}
