# Wine DPI

An [Affinity Plugin Loader](https://github.com/noahc3/AffinityPluginLoader) plugin that adds a **Wine DPI** tab to Affinity's Settings. It writes Wine's `LogPixels` values so the whole UI can run above the default 96 DPI.

This is not an official Affinity or Serif plugin. It only does something useful under Wine.

## Requirements

- Affinity v3 launched through **`AffinityHook.exe`** (APL)
- [Affinity Plugin Loader](https://apl.ncuroe.dev/) already extracted into the Affinity install directory
- A Wine prefix (ElementalWarrior / AffinityOnLinux is what this was written against)
- To build: .NET SDK 8+ on Linux (`EnableWindowsTargeting` is set so you do not need a Windows box)

## Install

The plugin is a single DLL. It must sit next to WineFix, not in Affinity's own `Plugins` folder.

Prebuilt `WineDpi.dll` files come from [GitHub Actions](https://github.com/infernalpotat/wine-dpi/actions) (every push) and from [Releases](https://github.com/infernalpotat/wine-dpi/releases) (git tags named `v*`). Copy that DLL into `apl/plugins/` and skip the local build.

1. Confirm APL is installed. You should have these in the Affinity directory:

   ```
   AffinityHook.exe
   AffinityPluginLoader.dll
   apl/plugins/WineFix.dll
   ```

2. Build and copy the plugin (paths below match a typical AffinityOnLinux prefix):

   ```bash
   cd ~/Projects/wine-dpi
   chmod +x deploy.sh
   ./deploy.sh "$HOME/.AffinityLinux/drive_c/Program Files/Affinity/Affinity"
   ```

   Or by hand:

   ```bash
   dotnet build -c Release \
     -p:AffinityDir="$HOME/.AffinityLinux/drive_c/Program Files/Affinity/Affinity"
   cp bin/Release/net48/WineDpi.dll \
     "$HOME/.AffinityLinux/drive_c/Program Files/Affinity/Affinity/apl/plugins/"
   ```

3. Launch Affinity via `AffinityHook.exe`, not `Affinity.exe`. The AffinityOnLinux desktop file already does this.

4. Open **Edit → Settings**. A **Wine DPI** tab should appear with WineFix and APL.

Do not copy `0Harmony.dll` or `AffinityPluginLoader.dll` into `apl/plugins/`. Those already live in the Affinity directory.

## Usage

1. **Edit → Settings → Wine DPI**
2. Set **Interface DPI**
3. Close Settings
4. Restart Affinity

| DPI | Scale |
|-----|--------|
| 96  | 100% |
| 120 | 125% |
| 144 | 150% |
| 168 | 175% |
| 192 | 200% |
| 240 | 250% |
| 288 | 300% |

If the prefix is already at a value that is not in that list, the plugin adds it as an extra option so the first launch does not snap you back to 96.

The current session does not rescale. Wine reads DPI when the wineserver session starts, not when the setting is saved.

## wineserver keeps the old DPI briefly

This is the main quirk.

`LogPixels` exists in two places:

1. **The prefix registry** — the plugin writes this as soon as Settings closes.
2. **wineserver's display session** — Wine reads DPI once for that session and caches it.

Closing Affinity does **not** always stop wineserver. Helpers such as `crashpad_handler`, `explorer.exe`, and Wine services often keep it alive for a few seconds, sometimes longer. The next launch then attaches to that same session and keeps the **old** DPI, even though the registry already has the new value.

That is easy to miss on a downscale (144 → 96 looks like “nothing happened”). After wineserver actually exits, the following launch starts clean and picks up the registry.

If you want the new DPI on the very next start, wait until Affinity is fully closed, then:

```bash
env WINEPREFIX="$HOME/.AffinityLinux" \
  "$HOME/.AffinityLinux/ElementalWarriorWine/bin/wineserver" -k
```

Use the `wineserver` that belongs to this prefix, then launch Affinity again.

You do **not** need `-k` on every launch. Only use it after a DPI change if the first restart still looks the same. A second restart after wineserver has died is usually enough.

Do not run `wineserver -k` while Affinity is still open. That kills the running session.

## How it works

On first load the plugin reads the current `LogPixels` value and uses that as the default, then writes `apl/config/wine-dpi.toml`. After that, the Settings dropdown is the source of truth.

When you change the setting and close the dialog, APL saves the TOML and the plugin writes these three DWORD keys:

| Key | Typical role |
|-----|----------------|
| `HKCU\Software\Wine\Fonts\LogPixels` | What winecfg's Graphics slider uses |
| `HKCU\Control Panel\Desktop\LogPixels` | Desktop / Win32 DPI |
| `HKLM\System\CurrentControlSet\Hardware Profiles\Current\Software\Fonts\LogPixels` | Hardware-profile fallback |

Valid range written to the registry is 72–480.

Plugin id is `wine-dpi` (from the assembly product name `Wine DPI`).

## Overrides

Any APL setting can be overridden for one process:

```bash
APL__WINE-DPI__DPI=144
```

That wins over the TOML and the Settings UI until you launch without the variable.

You can also edit `apl/config/wine-dpi.toml` by hand. The plugin applies it on the next startup (subject to the wineserver cache above).

## Troubleshooting

**No Wine DPI tab.** Affinity was started with `Affinity.exe` instead of `AffinityHook.exe`, or `WineDpi.dll` is not in `apl/plugins/`. APL file logging can be turned on in `apl/config/apl.toml` (`file_logging = true`); logs go to `apl/logs/apl.latest.log`.

**Tab is there but the size did not change.** Registry was probably updated and wineserver still had the old session. See [wineserver keeps the old DPI briefly](#wineserver-keeps-the-old-dpi-briefly).

**Want to confirm the registry by hand** (Affinity / wineserver must be stopped, or the live query will start a short wineserver):

```bash
env WINEPREFIX="$HOME/.AffinityLinux" \
  "$HOME/.AffinityLinux/ElementalWarriorWine/bin/wine" \
  reg query 'HKCU\Software\Wine\Fonts' /v LogPixels
```

`0x60` is 96, `0x78` is 120, `0x90` is 144, `0xc0` is 192.

Do not edit `user.reg` while wineserver is running. It keeps the live registry in memory and can write the old values back on exit.

## Building

```bash
dotnet build -c Release \
  -p:AffinityDir="/path/to/Affinity"
```

`AffinityDir` must contain `AffinityPluginLoader.dll` and `0Harmony.dll`. If you omit it, the project defaults to `~/.AffinityLinux/drive_c/Program Files/Affinity/Affinity`.

The output is only `bin/Release/net48/WineDpi.dll`. Harmony and APL are referenced, not copied.

## CI

GitHub Actions builds the plugin on Linux the same way a local build does. Affinity itself is not in CI. The job downloads [APL v0.3.0](https://github.com/noahc3/AffinityPluginLoader/releases/tag/v0.3.0) and uses only `AffinityPluginLoader.dll` and `0Harmony.dll` as compile-time references.

- Push or pull request: uploads `WineDpi.dll` as a workflow artifact named **WineDpi**
- Tag `v1.0.1` (or any `v*`): also creates a GitHub Release with that DLL attached

```bash
git tag v1.0.1
git push origin v1.0.1
```

Bump `APL_VERSION` in `.github/workflows/build.yml` if you retarget a newer APL. Plugins built against v0.3.0 are not compatible with older loaders.

## Related

- [Affinity Plugin Loader](https://apl.ncuroe.dev/) — loader, Settings API, WineFix
- [AffinityOnLinux](https://github.com/seapear/AffinityOnLinux)
- [ElementalWarrior Wine](https://gitlab.winehq.org/ElementalWarrior/wine)
