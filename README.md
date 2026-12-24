# Listening Modes for AirPods

A Logi Options+ plugin for macOS that controls AirPods from the Actions Ring.

Independent project, not affiliated with or endorsed by Apple or Logitech. AirPods is a trademark of Apple Inc.

## Actions

- **Listening Mode**: Noise Cancellation, Adaptive or Transparency (one action each)
- **Switch Listening Mode**: switches between Noise Cancellation and Transparency
- **Mute Microphone**: mutes or unmutes the AirPods microphone
- **Listen on AirPods**: makes the connected AirPods the sound output of the Mac
- **Battery**: left, right and case; click to refresh

## Requirements

- macOS and Logi Options+ with Logi Plugin Service 6.4 or later
- AirPods with listening modes. Tested only with AirPods Pro 3 on macOS 27.2

## Build

Requires the .NET 10 SDK and `LogiPluginTool` (`dotnet tool install --global LogiPluginTool`).

```sh
dotnet build -c Release    # builds, creates the .link file and reloads the plugin
logiplugintool pack ./bin/Release ./bin/ListeningModes_1_0.lplug4
logiplugintool verify ./bin/ListeningModes_1_0.lplug4
```

The `.link` file points to `bin/Release`, so keep that folder while using a development build.
`dotnet clean -c Release` removes the plugin.

## Limitations

- Listening modes use `lstm` and `lsms`, CoreAudio properties that Apple does not document.
  A macOS update may remove them.
- Switch Listening Mode does not follow the cycle chosen in the macOS settings, which regular apps
  cannot read. To change it, edit `CycleOrder` in `src/Helpers/AirPods.cs`.
- Conversation Awareness is not included: Apple's API requires a private entitlement.
- Off is not included: in testing, the AirPods rejected it and fell back to Transparency.

## License

[MIT](LICENSE). See also the [EULA](EULA.md).
