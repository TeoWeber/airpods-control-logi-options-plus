namespace Loupedeck.ListeningModesPlugin
{
    using System;
    using System.Reflection;

    // Reads the icons embedded in the plugin assembly.
    internal static class PluginResources
    {
        private static Assembly _assembly;

        public static void Init(Assembly assembly)
        {
            assembly.CheckNullArgument(nameof(assembly));
            PluginResources._assembly = assembly;
        }

        // Reads an action icon from the Icons folder. Icons are embedded, not packaged in "actionicons",
        // because files in that folder take precedence over images that change with the state.
        public static BitmapImage ReadIcon(String name) =>
            BitmapImage.FromResource(PluginResources._assembly, $"Loupedeck.ListeningModesPlugin.Icons.{name}.svg");

        // Without AirPods every action shows the same icon, so that it is clear why it does nothing.
        public static BitmapImage ReadStateIcon(String name) =>
            PluginResources.ReadIcon(AirPodsMonitor.Connected ? name : "disconnected");
    }
}
