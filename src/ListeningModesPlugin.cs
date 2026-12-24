namespace Loupedeck.ListeningModesPlugin
{
    using System;

    // This class contains the plugin-level logic of the Loupedeck plugin.

    public class ListeningModesPlugin : Plugin
    {
        private const String CycleKey = "ListeningModeCycle";

        // Gets a value indicating whether this is an API-only plugin.
        public override Boolean UsesApplicationApiOnly => true;

        // Gets a value indicating whether this is a Universal plugin or an Application plugin.
        public override Boolean HasNoApplication => true;

        // Initializes a new instance of the plugin class.
        public ListeningModesPlugin()
        {
            // Initialize the plugin log.
            PluginLog.Init(this.Log);

            // Initialize the plugin resources.
            PluginResources.Init(this.Assembly);
        }

        // This method is called when the plugin is loaded.
        public override void Load()
        {
            AirPodsMonitor.Start();
            CycleSetting.Changed += this.SaveCycle;
            CycleSetting.Start(this.TryGetPluginSetting(CycleKey, out var saved) && Int32.TryParse(saved, out var mask) ? mask : 0);
        }

        // This method is called when the plugin is unloaded.
        public override void Unload()
        {
            AirPodsMonitor.Stop();
            CycleSetting.Stop();
            CycleSetting.Changed -= this.SaveCycle;
        }

        private void SaveCycle(Int32 mask)
        {
            PluginLog.Info($"Listening mode cycle: {String.Join(", ", CycleSetting.ToModes(mask))}");
            this.SetPluginSetting(CycleKey, mask.ToString(), false);
        }
    }
}
