# AppLayout

[日本語](README.md) · **English** · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [한국어](README.ko.md) · [Español](README.es.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Português (Brasil)](README.pt.md)

AppLayout saves the position and size of Windows application windows and restores your saved layouts. It supports multiple monitors and maximized windows.

Open About to rate the app in Microsoft Store, request a feature or report a bug on GitHub.

## Download

[Download the latest release](https://github.com/nekomimiyks/AppLayout/releases/latest)

Run `AppLayout-Setup.exe`, then open AppLayout from the Start menu. Use **Back up settings** and **Restore from backup** to migrate your settings as a JSON file.
The installer can create a desktop shortcut. Turn on automatic update checks in settings to get notified about new GitHub releases. The update button starts the installer.

## Getting started

1. Move and resize the window you want to save.
2. Turn its row **ON** in AppLayout to save the layout.
3. Click **Apply layout** to restore the saved positions. Keep **Enable layouts** on for automatic restoration.

Turn a row **OFF** to remove its saved layout. Use **Edit** to adjust the position or matching rule, and select **Open settings** to choose the display language.

Save layouts separately for each display setup. After connecting or disconnecting a monitor, wait for the display setup to update, arrange your windows, and turn the relevant rows **ON**. AppLayout selects those saved layouts when the same setup returns. Automatic restoration follows **Enable layouts**. Backups include all setups. Existing layouts move to the first setup detected after upgrading.

In Edit, enter the launch path or choose an EXE with Browse. If the running app uses a different path, choose Use current path. Confirm to save. At sign-in, AppLayout arranges open windows first. About 10 seconds after the first layout check, it starts registered apps that are still missing.

At startup, AppLayout restores minimized registered windows to their saved positions and sizes once. Turn on “Keep minimized at startup” in Settings to leave them minimized. Windows you minimize later stay minimized.

## Grid layout

Arrange apps on a grid of up to 18 columns and 18 rows. When you reopen Grid layout after a restart, each monitor shows its saved apps.

![Grid layout](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/en/split.png)

1. Open Grid layout from the main window or the tray. Press Ctrl + Alt + Z to start with the active app selected.
2. Choose a monitor. Pick rows on the left and columns along the bottom. Two rows and four columns give you eight zones.
3. Drag from inside one cell across others to merge them. Drag an app from the list into a zone to move its window immediately.
4. Dividers are locked by default. Turn on Drag dividers to adjust widths and heights with the mouse.
5. Select an app in the list to highlight its zone. Selecting it leaves the window in place.
6. To shrink a merged zone, drag across the cells you want to keep. In the example above, drag the code editor’s right edge to the left of the dotted line to keep just the left cell.
7. Move the app to another zone or choose Unassign. The empty zone splits back into its original cells. The app stays registered in the main window.
8. Choose Place and save. If none of the apps are registered, you can also choose Place once. Ctrl + Z undoes one edit. Esc restores the original layout.

## Back up and restore settings

On the old PC, open settings and choose **Back up settings**. Copy the JSON file to the new PC and select **Restore from backup**. Check the monitor layout before turning automatic layout back on.

## Screenshots

![Main window in dark mode](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/en/main-dark.png)

![Main window in light mode](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/en/main-light.png)

![Settings and backup](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/en/settings-backup.png)

Select About AppLayout in the lower-right corner to see the running version and links to the developer’s published apps. If the Microsoft Store app cannot open, the link opens in your default browser.


## Build from source

Run the following command in PowerShell on Windows. The Windows .NET Framework compiler generates `AppLayout.exe`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## License

[MIT License](LICENSE) · [Privacy Policy](docs/PRIVACY.md)
