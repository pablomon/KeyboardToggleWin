# KeyboardToggleWin

A Windows 10/11 system tray app that **instantly** disables and re-enables your laptop's built-in keyboard — no reboot needed — while external keyboards keep working.

Handy when you put an external keyboard on top of your laptop, or want to stop accidental key presses.

It uses the [Interception](https://github.com/oblitum/Interception) filter driver (included).

## Download

Grab the latest version from [Releases](../../releases):

- **`KeyboardToggleWin.exe`**: a single file, nothing else to install. Recommended.
- **`KeyboardToggleWin-vX.Y.Z-win-x64.zip`**: a smaller build that requires the [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0).

## Setup (one time only)

1. Run `KeyboardToggleWin.exe`. It asks for administrator rights.
2. The first time, it offers to **install the Interception driver**. Accept and **restart** Windows.
3. Open the app again and **press any key on the built-in keyboard** so it can identify it.
   The ID should start with `ACPI\…`. If it starts with `HID\VID_…`, you pressed an external keyboard.

## Usage

- Toggle with **Ctrl+Alt+K** (from the external keyboard) or **double-click** the tray icon.
  Green = enabled, red = disabled.
- When the app exits, or closes for any reason, the built-in keyboard works again.

### Tray menu options

- **Start with Windows**: creates a Task Scheduler task that launches the app at logon with administrator rights and no UAC prompt.
- **Disable keyboard when the app starts**: blocks the built-in keyboard as soon as the app opens. Combined with the option above, the keyboard is disabled from the moment you log in.
- **Identify internal keyboard…**: identify the keyboard again.
- **Uninstall Interception driver…**: removes the driver (and start-with-Windows), then restart.

## How it works

Interception is a kernel filter driver that sits between keyboards and Windows. The app asks it to intercept only the built-in keyboard (matched by hardware ID) and drops its keystrokes. Other keyboards are never intercepted, so they keep working even if the app crashes.

Simply disabling the device with `pnputil`/Device Manager doesn't work on most laptops: the internal PS/2 keyboard can't be stopped without a reboot.

## Build

Requires the .NET 10 SDK (it can be built from macOS/Linux too).

Framework-dependent build:

```
dotnet publish -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

Single self-contained `.exe`:

```
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish-single
```

## License

KeyboardToggleWin is released under the [MIT](LICENSE) license.

### Interception

Includes Interception v1.0.1 (`interception.dll`, `install-interception.exe`), free for non-commercial use (LGPL 3.0, see `third_party/interception/LICENSE-LGPL-3.0.txt`). Commercial use requires a license from its author.
