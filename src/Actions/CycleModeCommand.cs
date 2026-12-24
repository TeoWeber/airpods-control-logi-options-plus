namespace Loupedeck.ListeningModesPlugin
{
    using System;
    using System.Linq;

    // Switches between the modes selected by the user when assigning the action.
    public class CycleModeCommand : ActionEditorCommand
    {
        private static readonly (String Control, String Label, ListeningMode Mode, Boolean Default)[] Options =
        {
            ("NoiseCancellation", "Noise Cancellation", ListeningMode.NoiseCancellation, true),
            ("Adaptive", "Adaptive", ListeningMode.Adaptive, false),
            ("Transparency", "Transparency", ListeningMode.Transparency, true),
        };

        public CycleModeCommand()
        {
            this.Name = this.GetType().FullName;
            this.DisplayName = "Switch Listening Mode";
            this.Description = "Switches between the listening modes you select";
            this.GroupName = "AirPods";

            foreach (var option in Options)
            {
                this.ActionEditor.AddControlEx(new ActionEditorCheckbox(option.Control, option.Label).SetDefaultValue(option.Default));
            }
        }

        protected override Boolean OnLoad()
        {
            AirPodsMonitor.Changed += this.ActionImageChanged;
            return true;
        }

        protected override Boolean OnUnload()
        {
            AirPodsMonitor.Changed -= this.ActionImageChanged;
            return true;
        }

        protected override Boolean RunCommand(ActionEditorActionParameters actionParameters)
        {
            var modes = Options.Where(o => actionParameters.GetBoolean(o.Control, o.Default)).Select(o => o.Mode).ToArray();
            var ok = AirPods.CycleMode(modes);
            AirPodsMonitor.Report($"Switch mode ({String.Join(", ", modes)})", ok);
            return ok;
        }

        protected override String GetCommandDisplayName(ActionEditorActionParameters actionParameters) =>
            AirPodsMonitor.Mode switch
            {
                ListeningMode.NoiseCancellation => "Mode: ANC",
                ListeningMode.Transparency => "Mode: Transparency",
                ListeningMode.Adaptive => "Mode: Adaptive",
                ListeningMode.Off => "Mode: Off",
                _ => "Switch Listening Mode",
            };

        protected override BitmapImage GetCommandImage(ActionEditorActionParameters actionParameters, Int32 imageWidth, Int32 imageHeight) =>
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
