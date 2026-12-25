// The part of the Logi Actions SDK that the plugin uses, without the Logi Plugin Service.
// The real API is checked when the plugin itself is built.
namespace Loupedeck
{
    using System;
    using System.Collections.Generic;
    using System.Reflection;

    public enum PluginImageSize { None }

    public static class Extensions
    {
        public static void CheckNullArgument(this Object value, String name) => ArgumentNullException.ThrowIfNull(value, name);
    }

    public sealed class PluginLogFile
    {
        public List<String> Lines { get; } = new();

        private void Add(String line)
        {
            lock (this.Lines)
            {
                this.Lines.Add(line);
            }
        }

        public void Verbose(String text) => this.Add("VERB " + text);
        public void Verbose(Exception ex, String text) => this.Add("VERB " + text);
        public void Info(String text) => this.Add("INFO " + text);
        public void Info(Exception ex, String text) => this.Add("INFO " + text);
        public void Warning(String text) => this.Add("WARN " + text);
        public void Warning(Exception ex, String text) => this.Add("WARN " + text);
        public void Error(String text) => this.Add("ERROR " + text);
        public void Error(Exception ex, String text) => this.Add("ERROR " + text);
    }

    public sealed class BitmapImage
    {
        public String Resource { get; private init; }

        // Fails like the real one when the icon is not embedded.
        public static BitmapImage FromResource(Assembly assembly, String name) =>
            assembly.GetManifestResourceInfo(name) != null
                ? new BitmapImage { Resource = name }
                : throw new ArgumentException($"Missing icon: {name}");
    }

    public abstract class Plugin
    {
        public PluginLogFile Log { get; } = new();
        public Assembly Assembly => this.GetType().Assembly;
        public virtual Boolean UsesApplicationApiOnly => false;
        public virtual Boolean HasNoApplication => false;
        public virtual void Load() { }
        public virtual void Unload() { }
    }

    public abstract class PluginDynamicCommand
    {
        protected PluginDynamicCommand() { }

        protected PluginDynamicCommand(String displayName, String description, String groupName) => this.DisplayName = displayName;

        public String DisplayName { get; }
        public Dictionary<String, String> Parameters { get; } = new();
        public List<String> Redraws { get; } = new();

        protected void AddParameter(String name, String displayName, String groupName) => this.Parameters.Add(name, displayName);
        protected void ActionImageChanged() => this.ActionImageChanged(null);

        protected void ActionImageChanged(String actionParameter)
        {
            lock (this.Redraws)
            {
                this.Redraws.Add(actionParameter);
            }
        }

        protected virtual Boolean OnLoad() => true;
        protected virtual Boolean OnUnload() => true;
        protected virtual void RunCommand(String actionParameter) { }
        protected virtual String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) => null;
        protected virtual BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) => null;

        // What Logi Options+ does with an action.
        public void Load() => this.OnLoad();
        public void Unload() => this.OnUnload();
        public void Click(String parameter = null) => this.RunCommand(parameter);
        public String Text(String parameter = null) => this.GetCommandDisplayName(parameter, PluginImageSize.None);
        public String Icon(String parameter = null) => this.GetCommandImage(parameter, PluginImageSize.None).Resource.Split('.')[^2];
    }
}
