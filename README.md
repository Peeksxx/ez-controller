# EZ-Controller

Use your laptop's keyboard and mouse on your other Windows PCs, approved by a YubiKey.

![EZ-Controller](build/logo.svg)

## Features

- Control up to 8 PCs from one laptop. Every PC keeps its own monitors, so there is no video and nothing to stream.
- Push the pointer into the left or right edge of the screen to open a menu with your other PCs and the laptop. Move toward one and click.
- A line of steps at the top of the window shows where you are and what comes next.
- Your YubiKey approves every connection with its PIN and a touch. One approval covers all the PCs that are online.
- Pairing shows the same 6 digits on the laptop and the PC, so you know you are connecting to the right one. The PC then checks the YubiKey itself, so malware on the laptop can't pair with a fake key.
- Traffic is encrypted with TLS 1.3 and stays on your local network. There is no account and no server.
- A session ends after 15 minutes without use, after 8 hours, or as soon as the laptop locks or sleeps.
- Clicks and keys sent by other programs on the laptop are ignored.
- A PC you control starts EZ-Controller with Windows and waits in the tray. You can end a session there at any time.
- Follows the Windows light or dark theme.

## Install

You need Windows 11 on every computer, a YubiKey with a FIDO2 PIN, and your network set to Private in Windows Settings.

Download `EZ-Controller-Setup-<version>.exe` from [Releases](https://github.com/Peeksxx/ez-controller/releases) and run it on every computer. It needs admin rights once, to install for all users and to open TCP port 39473 to your local network. Open the app itself normally, not as administrator.

Windows may show a SmartScreen warning because the installer is not code signed. Click "More info" and then "Run anyway".

Then set it up:

1. On each PC you want to control, open EZ-Controller and choose Target.
2. On the laptop, choose Controller, plug in your YubiKey and click "Set up key".
3. Click "Add computer" and pick the PC. If both screens show the same code, click "The codes match" on the laptop and "Allow" on the PC. Then plug the YubiKey into the PC, enter its PIN and touch it. You do this once for each PC.
4. Move the YubiKey back to the laptop. Click "Connect", enter the YubiKey PIN and touch the key.

Only connect from a laptop you trust. While a session is open, malware on that laptop can do anything on the connected PCs that you can.

## Uninstall

Open Settings, go to Apps, then Installed apps, find EZ-Controller and choose Uninstall. This also removes the firewall rule, and asks if you want to delete the pairings and keys saved on that computer.

If you lose the YubiKey, open EZ-Controller on each PC and click "Forget" next to the paired laptop.

## Shortcuts

These work while you control another PC.

| Action | Keys |
| --- | --- |
| Return the keyboard and mouse to the laptop | Ctrl+Esc |
| Go to the PC with that number | Ctrl+Alt+1 to Ctrl+Alt+8 |
| Open the menu | Push into the left or right edge |
| Close the menu | Esc or right-click |

## Build from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet publish src/App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o out
```

To build the installer, install [Inno Setup 6](https://jrsoftware.org/isinfo.php) and run:

```
ISCC.exe installer/ez-controller.iss
```

The installer is written to `out/`.

## License

EZ-Controller is source available, not open source. You can read the code, build it and use the app for anything, including work. You can't copy, modify or redistribute the code. See [LICENSE](LICENSE) for the exact terms.
