namespace Loupedeck.ListeningModesPlugin.Tests
{
    using System.Runtime.CompilerServices;
    using System.Text.RegularExpressions;
    using System.Xml.Linq;
    using Xunit;

    public class PackageTests
    {
        private static readonly String Root = FindRoot();

        private static readonly PluginDynamicCommand[] Actions = typeof(ListeningModesPlugin).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(PluginDynamicCommand)) && !t.IsAbstract)
            .Select(t => (PluginDynamicCommand)Activator.CreateInstance(t)).ToArray();

        private static String FindRoot([CallerFilePath] String file = null) => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file), ".."));

        private static String Read(String path) => File.ReadAllText(Path.Combine(Root, path));

        private static String Setting(String name) =>
            Regex.Match(Read("src/package/metadata/LoupedeckPackage.yaml"), $@"^{name}:\s*(.+?)\s*$", RegexOptions.Multiline).Groups[1].Value;

        // Rings already configured refer to these names: renaming or removing one breaks the user's button.
        [Fact]
        public void ActionIdentifiersDoNotChange()
        {
            var ids = Actions.SelectMany(a => a.Parameters.Keys.DefaultIfEmpty(null).Select(p => p == null ? a.GetType().FullName : $"{a.GetType().FullName}___{p}"));
            Assert.Equal(new[]
            {
                "Loupedeck.ListeningModesPlugin.BatteryCommand",
                "Loupedeck.ListeningModesPlugin.CycleModeCommand___adaptive-transparency",
                "Loupedeck.ListeningModesPlugin.CycleModeCommand___all",
                "Loupedeck.ListeningModesPlugin.CycleModeCommand___anc-adaptive",
                "Loupedeck.ListeningModesPlugin.CycleModeCommand___anc-transparency",
                "Loupedeck.ListeningModesPlugin.ListeningModeCommand___adaptive",
                "Loupedeck.ListeningModesPlugin.ListeningModeCommand___anc",
                "Loupedeck.ListeningModesPlugin.ListeningModeCommand___transparency",
                "Loupedeck.ListeningModesPlugin.MicrophoneCommand",
                "Loupedeck.ListeningModesPlugin.UseAsOutputCommand",
            }, ids.Order(StringComparer.Ordinal));
        }

        [Fact]
        public void EveryActionHasASymbolAndEverySymbolHasAnAction()
        {
            var symbols = Directory.GetFiles(Path.Combine(Root, "src/package/actionsymbols")).Select(Path.GetFileNameWithoutExtension).ToArray();
            Assert.All(Actions, a => Assert.Contains(a.GetType().FullName, symbols));
            var known = Actions.SelectMany(a => a.Parameters.Keys.Select(p => $"{a.GetType().FullName}___{p}").Append(a.GetType().FullName));
            Assert.Empty(symbols.Except(known));
        }

        // Files in "actionicons" replace the icons that change with the state.
        [Fact]
        public void NoFixedIconsInThePackage() => Assert.False(Directory.Exists(Path.Combine(Root, "src/package/actionicons")));

        [Fact]
        public void EveryIconIsAValidSvg()
        {
            var files = Directory.GetFiles(Path.Combine(Root, "src"), "*.svg", SearchOption.AllDirectories);
            Assert.NotEmpty(files);
            Assert.All(files, f =>
            {
                var svg = XDocument.Load(f).Root;
                Assert.Equal("svg", svg.Name.LocalName);
                Assert.NotNull(svg.Attribute("viewBox"));
            });
        }

        [Fact]
        public void PackageSettingsMatchTheProject()
        {
            Assert.Equal("ListeningModes", Setting("name"));
            Assert.Contains($"<PluginShortName>{Setting("name")}</PluginShortName>", Read("src/ListeningModesPlugin.csproj"));
            Assert.Equal("ListeningModesPlugin.dll", Setting("pluginFileName"));
            Assert.Equal("bin", Setting("pluginFolderMac"));
            Assert.Contains($"ListeningModes_{Setting("version").Replace('.', '_')}.lplug4", Read("README.md"));
            Assert.All(new[] { "licenseUrl", "supportPageUrl", "homePageUrl" }, s => Assert.StartsWith("https://github.com/TeoWeber/airpods-control-logi-options-plus", Setting(s)));
        }
    }
}
