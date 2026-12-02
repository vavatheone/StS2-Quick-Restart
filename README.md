# Quick Restart

Adds **Restart Room** to the pause menu in single-player Slay the Spire 2. It reloads the last autosave, so actions since that save are lost. The button is available when an active run has a save. It supports English and Simplified Chinese.

## Install

1. In Steam, open Slay the Spire 2's **Manage → Browse local files**.
2. Extract the `QuickRestart` folder from the zip into the game's `mods` folder. Create `mods` if it is missing. The folder should contain `QuickRestart.dll` and `QuickRestart.json`.
3. If you have another Quick Restart installation, remove its old files from `mods` or disable its Workshop entry. Enable Quick Restart in the game's Mods menu and restart when prompted.

The mod targets the v0.111.1 main release and uses only the libraries shipped with the game.

## Build

Use the .NET 9 SDK and your Steam installation of Slay the Spire 2.

```sh
dotnet build QuickRestart.csproj -c Release
```

If Steam is installed in a custom location, set `-p:Sts2Path="/path/to/Slay the Spire 2"`. You can also set `-p:Sts2DataDir="/path/to/data_sts2_windows_x86_64"` (use the platform-specific folder containing `sts2.dll`). Copy `QuickRestart.dll` and `QuickRestart.json` from `bin/Release/net9.0/` to `mods/QuickRestart/`.
