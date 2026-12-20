![AstraRPC](assets/banner.png)

# AstraRPC

Show your AI coding activity on Discord. Pick which app comes first, design the two lines on your profile, and hide your activity when you step away.

**Created and led by [@DzuulkaKulka](https://github.com/DzuulkaKulka)** · **Co-authored by [@codex](https://github.com/codex)**

Built entirely with GPT-6.3 Astra in Codex.

[Quick install](#quick-install) · [AI installation prompt](#ask-an-ai-assistant-to-install-it) · [Activity studio](#activity-studio) · [Templates](#template-fields) · [Releases](https://github.com/DzuulkaKulka/AstraRPC/releases)

## Quick install

Open Discord Desktop and run one command as your regular user. The release includes the runtime. No separate .NET installation, Git, Discord bot, or token is required.

### Windows x64 · PowerShell

```powershell
irm https://raw.githubusercontent.com/DzuulkaKulka/AstraRPC/main/get.ps1 | iex
```

### macOS · Apple Silicon or Intel

```bash
bash -c "$(curl -fsSL https://raw.githubusercontent.com/DzuulkaKulka/AstraRPC/main/get.sh)"
```

### Linux x64 · systemd user session

```bash
bash -c "$(curl -fsSL https://raw.githubusercontent.com/DzuulkaKulka/AstraRPC/main/get.sh)"
```

These commands run a remote script. You can inspect [get.ps1](get.ps1) or [get.sh](get.sh) first. The script downloads the matching [standalone release](https://github.com/DzuulkaKulka/AstraRPC/releases/latest), checks its SHA-256 digest, and starts the installer. Use a normal desktop session without `sudo`. Linux requires glibc and the standard system libraries used by .NET. On macOS and Linux, keep the terminal open until you save.

On Windows, the command opens a native three-step installer. Keep PowerShell open, pick your app order and activity layout, then choose **Start with Windows** under **Privacy & login**. It starts off on a new installation and reflects your current choice when upgrading. Click **Install AstraRPC** to apply your choices. Closing the wizard before that leaves the installed version unchanged.

AstraRPC starts immediately after installation. With **Start with Windows** enabled, it runs in the tray each time you sign in. Otherwise, open **AstraRPC** from Start whenever you want it. The Windows app uses no browser or local web server. To update, save any open drafts and run the same command again.

![Windows setup wizard with app priority and sharing options](assets/setup.png)

If your system blocks a script, inspect the release and your device policy before proceeding. Downloading the archive manually also lets you run `Install.ps1` or `bash install.sh` from the extracted directory. Use `-SkipClaude` on Windows or `--skip-claude` on Unix to leave Claude Code settings untouched.

## Ask an AI assistant to install it

Copy this into an assistant that can run commands on your computer.

```text
Install AstraRPC from https://github.com/DzuulkaKulka/AstraRPC on this computer.
Detect my OS and CPU. Review the installer and use the matching standalone
release. Verify its SHA-256 checksum. Do not install an SDK or request a Discord
token. Open Activity studio for me and keep project names private. After I save,
check that the background app starts at login and Discord accepts the activity.
Show me how to reopen the editor and pause sharing.
```

## Activity studio

![Activity studio showing the two-line editor and a sample Discord profile](assets/activity-studio.png)

| Platform | Reopen the editor |
| --- | --- |
| Windows | Open AstraRPC from Start, double-click the purple tray icon, or right-click it → **Activity studio** |
| macOS and Linux | Run `~/.local/bin/astrarpc --settings` in Terminal |

The preview uses sample data. On Windows, closing Activity studio leaves the tray app running. On Linux and macOS, the installer configures a login service and the editor opens in your browser on a temporary local address. That session closes after saving or after 30 minutes. Settings take effect within about eight seconds.

1. **App priority** — Move apps up or down. The highest available app wins. Turn off **Use this order** for automatic selection. On Windows, **Priority override** selects an app until you choose **Use saved order** or change the order in the editor.
2. **Activity editor** — Pick an app or the combined Codex + Claude card. Edit either line, insert fields at the cursor and preview the result. Discord controls the app title and icon. **Reset this card** restores the built-in layout.
3. **Privacy & login** on Windows or **Privacy & idle** on Unix — Toggle project names, five-hour usage, idle hiding, or pause all activity. New installations hide project names. Upgrades keep your previous choices.

**Hide when idle** is off by default. Choose 1–240 minutes without keyboard or pointer input. Activity returns on the next scan after you resume. Windows and macOS use native idle timers. Linux uses GNOME Mutter over `gdbus` or `xprintidle` on X11. If your desktop does not report idle time, use **Pause all activity** instead.

When both Codex and Claude Code are running, **Show Codex and Claude together** can put both lines on one Codex card. **Separate cards** sends two requests, but Discord may display only one. A successful IPC response confirms receipt by the desktop client. Your Discord privacy settings determine who can see it.

## Template fields

| Field | Example | Meaning |
| --- | --- | --- |
| `{app}` | Codex | App name |
| `{model}` | GPT 6.3 Astra | Last reported model |
| `{project}` | Orbit | Folder name, if sharing is enabled |
| `{limit}` | 42% | Five-hour quota used |
| `{remaining}` | 58% | Five-hour quota left |
| `{reset}` | 1h 24m | Time until the reported reset |
| `{default}` | Varies | Built-in text for this line |

Example for a single card

```text
{model} · {project}
{limit} used · Resets in {reset}
```

Example for a combined card

```text
{codex.model} · {codex.remaining} left
{claude.model} · {claude.limit} used
```

Missing or disabled fields expand to empty text. Surrounding words you type are still public. For automatic handling of missing data, use `{default}`. A blank second line is hidden. Each line is capped at 128 UTF-8 bytes.

## App support

| App | Data source | Available information |
| --- | --- | --- |
| Codex | Local session logs | Project, model, five-hour usage and reset |
| Claude Code | Session records, logs and [status line](https://code.claude.com/docs/en/statusline) | Project, model and usage when supplied |
| Cursor and Antigravity | Running process, Windows window title | App name, project on Windows when the title includes it |
| ChatGPT | Desktop process | App name |
| OpenBot | Desktop process and local usage metadata | Up to three recent AI models |

Select **OpenBot** in Activity studio and use `{model}` for the model list. To give it priority over Codex and Claude Code, move it to the top and enable **Use this order**. Existing priority lists keep their order and add OpenBot last.

While OpenBot is open, AstraRPC queries only agent IDs, model IDs and timestamps in the two usage tables of OpenBot's local `openbot.db` through the system SQLite library in read-only mode. It shows the latest recognized model per agent from the last 15 minutes of the current run. A recent model may have already finished responding. If no data is available, the default card shows only OpenBot. No prompts, agent names or project titles are used. The [generic RichPresence registration](https://discord.com/api/v10/oauth2/applications/1054951789318909972/rpc) supplies the Discord header. OpenBot appears in the details line.

Browser tabs are not monitored. Background processes can stay alive after a window closes. On macOS, a CLI running solely as `node` may not be recognized. Automatic mode favors Codex and Claude Code, then the focused app on Windows and recent session activity.

Usage comes from local reports. AstraRPC checks timestamps and file lengths and uses the latest five-hour sample from the same Codex account. If the account is unknown it uses only the selected session. The last report can lag behind the account dashboard and disappears at reset. Claude Code must supply usage through its status line. You may need to reopen the CLI. Desktop sessions may omit these values.

## Local data and diagnostics

AstraRPC reads local session metadata and sends rendered activity text, an application ID, process ID and start time to Discord over local IPC. It does not send chat messages, full folder paths or account credentials. Text entered manually into a template is shared as written.

| Platform | Settings, status and Claude usage snapshots |
| --- | --- |
| Windows | `%LOCALAPPDATA%\AstraRPC` |
| macOS | `~/Library/Application Support/AstraRPC` |
| Linux | `$XDG_DATA_HOME/AstraRPC` or `~/.local/share/AstraRPC` |

If `~/.claude/settings.json` exists without a `statusLine`, the installer backs it up and adds a local command. Existing status lines are preserved.

On Windows, check the tray menu. On Linux and macOS, use the commands below.

```bash
~/.local/bin/astrarpc --status
~/.local/bin/astrarpc --check
~/.local/bin/astrarpc --set project off
~/.local/bin/astrarpc --set limit on
~/.local/bin/astrarpc --set both on
~/.local/bin/astrarpc --set separate off
~/.local/bin/astrarpc --set idle on
~/.local/bin/astrarpc --set preferred auto
~/.local/bin/astrarpc --set paused off
```

For Linux, check `systemctl --user status astrarpc` and `journalctl --user -u astrarpc -n 20`. Without systemd, run the extracted installer with `bash install.sh --no-start` and start `~/.local/bin/astrarpc --run` manually. For macOS, check `launchctl print "gui/$(id -u)/io.github.dzuulkakulka.astrarpc"`.

## Build from source

Only source builds require the .NET 10 SDK. Clone this repository, open its root directory, then run `./Install.ps1` on Windows or `bash install.sh` on Linux and macOS. The shared Unix project lives in `linux/`. To run tests without installing, use `dotnet run --project AstraRPC.csproj -- --test` on Windows or `dotnet run --project linux/AstraRPC.Linux.csproj -- --test` on Unix. Use `--test-editor` for the editor test.

## Uninstall

- **Windows** — Disable **Start with Windows**, quit from the tray, then remove the AstraRPC folder under Local AppData and the AstraRPC shortcut from your Start menu.
- **Linux** — Run `systemctl --user disable --now astrarpc`, remove `~/.config/systemd/user/astrarpc.service`, then run `systemctl --user daemon-reload`.
- **macOS** — Run `launchctl bootout "gui/$(id -u)/io.github.dzuulkakulka.astrarpc"` and remove `~/Library/LaunchAgents/io.github.dzuulkakulka.astrarpc.plist`.

On Linux and macOS, also remove `~/.local/bin/astrarpc`, `~/.local/lib/astrarpc` and the data folder above. If you use custom XDG directories, adjust the paths. On every platform, remove the Claude `statusLine` entry only if it points to AstraRPC.

## Credits

The built-in [Discord RPC](https://docs.discord.com/developers/topics/rpc) application IDs come from [discord-coding-status](https://github.com/howznguyen/discord-coding-status), [Cursor RPC](https://github.com/ZVatnikV/cursor-discord-rpc), [Antigravity RPC](https://github.com/SatriaBaktiWijaya/antigravity-discord-rpc) and [PreMiD](https://premid.app/library/chatgpt). Their owners control the registered app names, icons and availability.
