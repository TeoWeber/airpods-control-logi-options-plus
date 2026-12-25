# AirPods Control for Logi Options+

A Logi Options+ plugin for macOS that controls AirPods from the Actions Ring.
In Logi Options+ it appears as **Listening Modes for AirPods**.

Independent project, not affiliated with or endorsed by Apple or Logitech. AirPods is a trademark of Apple Inc.

## Actions

- **Listening Mode**: Noise Cancellation, Adaptive or Transparency (one action each)
- **Switch Listening Mode**: switches between the modes of the cycle you pick (ANC / Transparency, ANC / Adaptive, Adaptive / Transparency or all three)
- **Mute Microphone**: mutes or unmutes the AirPods microphone
- **Listen on AirPods**: makes the connected AirPods the sound output of the Mac
- **Battery**: left, right and case; click to refresh

Icons change with the state: current mode, muted microphone, active output and battery level.
Without AirPods connected, every action shows headphones with an X.

## Requirements

- A Logitech device that supports the Actions Ring
- macOS and Logi Options+ with Logi Plugin Service 6.4 or later
- AirPods. **Tested only with AirPods Pro 3 on macOS 27.2**

## Models

The plugin asks macOS what the connected AirPods support. Except for AirPods Pro 3, this is what to
expect, not a test result. Reports about other models are welcome in the issues.

| Model | Listening modes | Microphone, output and battery |
|---|---|---|
| AirPods Pro 3 | All (tested) | Yes (tested) |
| AirPods Pro 2, AirPods 4 with ANC | All | Yes |
| AirPods Pro 1, AirPods Max | Noise Cancellation and Transparency | Yes |
| Other AirPods | None | Yes |

## Install

1. Double-click the `.lplug4` file and confirm the installation.
2. In Logi Options+, open the Actions Ring customization and find **Listening Modes for AirPods**.
3. Drag the actions you want to the ring.

## FAQ

**How do I choose the modes for Switch Listening Mode?** Each combination is a separate action in
the Switch Listening Mode group. Add the one you want to the ring.

**An action does nothing.** Check that the AirPods are connected to this Mac and that the model has that mode.

**The mode does not change and a notification says "Wear both AirPods".** macOS refuses some modes, such as
Noise Cancellation, while an AirPod is out of the ear. Wear both, or allow noise cancellation with one
AirPod in the Accessibility settings.

**Does it work on Windows?** No, only on macOS.

**Does it collect data?** No. It reads the AirPods state locally and sends nothing anywhere.

## Build

Requires the .NET 10 SDK and `LogiPluginTool` (`dotnet tool install --global LogiPluginTool`).

```sh
dotnet build -c Release    # builds, creates the .link file and reloads the plugin
logiplugintool pack ./bin/Release ./bin/ListeningModes_1_0.lplug4
logiplugintool verify ./bin/ListeningModes_1_0.lplug4
```

The `.link` file points to `bin/Release`, so keep that folder while using a development build.
`dotnet clean -c Release` removes the plugin.

## Tests

```sh
dotnet test tests
```

They use a simulated Mac and a stand-in for the Logi API, so they need no AirPods and do not reload the
plugin. The command also fails if less than 85% of the plugin lines are covered. GitHub runs them on every
push and pull request, and builds the plugin with the real API.

To check real AirPods, for example after a macOS update, wear both and run the command below. It changes
the mode and the microphone for a few seconds and then restores them.

```sh
AIRPODS_TESTS=1 dotnet test tests -p:CollectCoverage=false --filter RealAirPods --logger "console;verbosity=detailed"
```

## Limitations

- Listening modes use `lstm` and `lsms`, CoreAudio properties that Apple does not document.
  A macOS update may remove them.
- Switch Listening Mode does not follow the cycle chosen in the macOS AirPods settings, which regular
  apps cannot read. Pick the matching action instead.
- Conversation Awareness is not included: Apple's API requires a private entitlement.
- Off is not included: AirPods reject it unless it is allowed in their settings.

## License

[MIT](LICENSE). See also the [EULA](EULA.md).
