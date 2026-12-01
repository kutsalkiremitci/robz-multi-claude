<p align="center">
  <img src="docs/banner-en.png" alt="Robz Multi Claude: a Windows tool to use several Claude Desktop accounts at once. On the right, the color picker of the multi-claude command." width="100%">
</p>

<p align="center">
  <a href="https://github.com/kutsalkiremitci/robz-multi-claude/releases/latest"><img src="https://img.shields.io/github/v/release/kutsalkiremitci/robz-multi-claude?style=flat-square&amp;label=release&amp;labelColor=0d1117&amp;color=bd561d" alt="Latest release"></a>
  <a href="https://github.com/kutsalkiremitci/robz-multi-claude/releases"><img src="https://img.shields.io/github/downloads/kutsalkiremitci/robz-multi-claude/total?style=flat-square&amp;label=downloads&amp;labelColor=0d1117&amp;color=bd561d" alt="Total downloads"></a>
  <a href="https://github.com/kutsalkiremitci/robz-multi-claude/stargazers"><img src="https://img.shields.io/github/stars/kutsalkiremitci/robz-multi-claude?style=flat-square&amp;logo=github&amp;label=stars&amp;labelColor=0d1117&amp;color=e3b341" alt="GitHub stars"></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/kutsalkiremitci/robz-multi-claude?style=flat-square&amp;label=license&amp;labelColor=0d1117&amp;color=3d444d" alt="License: MIT"></a>
  <img src="https://img.shields.io/badge/Windows-10%20%7C%2011-3d444d?style=flat-square&amp;labelColor=0d1117" alt="Windows 10 and 11">
  <img src="https://img.shields.io/badge/admin%20rights-not%20needed-3d444d?style=flat-square&amp;labelColor=0d1117" alt="No admin rights needed">
  <img src="https://img.shields.io/badge/Claude%20Desktop-Microsoft%20Store%20%C2%B7%20claude.ai-3d444d?style=flat-square&amp;labelColor=0d1117" alt="Claude Desktop: Microsoft Store or claude.ai version">
</p>

<p align="center">
  <a href="#installation"><img src="https://img.shields.io/badge/FREE%20INSTALL-WINDOWS%2010%20%C2%B7%2011-bd561d?style=for-the-badge&amp;logo=data%3Aimage%2Fsvg%2Bxml%3Bbase64%2CPHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIHZpZXdCb3g9IjAgMCAyNCAyNCIgZmlsbD0ibm9uZSIgc3Ryb2tlPSIjRkZGRkZGIiBzdHJva2Utd2lkdGg9IjIuNiIgc3Ryb2tlLWxpbmVjYXA9InJvdW5kIiBzdHJva2UtbGluZWpvaW49InJvdW5kIj48cGF0aCBkPSJNMTIgM3YxMiIvPjxwYXRoIGQ9Im02LjUgOS41IDUuNSA1LjUgNS41LTUuNSIvPjxwYXRoIGQ9Ik00IDIwLjVoMTYiLz48L3N2Zz4%3D&amp;labelColor=8f3f11" alt="Free install: Windows 10 and 11"></a>
  <a href="docs/how-it-works.md"><img src="https://img.shields.io/badge/HOW%20IT-WORKS-21262d?style=for-the-badge" alt="How it works"></a>
  <a href="https://github.com/kutsalkiremitci/robz-multi-claude/stargazers"><img src="https://img.shields.io/github/stars/kutsalkiremitci/robz-multi-claude?style=for-the-badge&amp;logo=github&amp;label=STAR&amp;labelColor=0d1117&amp;color=e3b341" alt="Star on GitHub"></a>
  <br>
  <a href="README.md"><img src="https://img.shields.io/badge/T%C3%9CRK%C3%87E-21262d?style=for-the-badge" alt="Türkçe"></a>
  <a href="https://discord.gg/UyyEn7SHm4"><img src="https://img.shields.io/badge/DISCORD-SUPPORT-5865F2?style=for-the-badge&amp;logo=discord&amp;logoColor=white&amp;labelColor=4752C4" alt="Discord: support"></a>
</p>

<h3 align="center">An open-source tool to use several Claude Desktop accounts at once, each on its own: Windows</h3>

<p align="center">
  <b>Robz Multi Claude</b> starts the official Claude Desktop app with a separate data folder for each account.<br>
  Every account opens in its own window, with its own sign-in, its own settings and its own colored taskbar button.<br>
  It never modifies the app, never reads your sign-ins and never connects to a server.
</p>

> [!NOTE]
> **Not an Anthropic product.** Robz Multi Claude is an independent, open-source project, not affiliated with or
> endorsed by Anthropic. Claude and Anthropic are trademarks of Anthropic, PBC. Each profile runs on its own account,
> with that account's subscription and usage limits.

> [!IMPORTANT]
> **When you sign in to a new profile**, use **e-mail sign-in** rather than "Continue with Google", and type the code
> in the profile's window. Otherwise the sign-in link coming back from the browser can go to your regular Claude.
> Details: [Signing in](#signing-in).

## Contents

- [Why Robz Multi Claude?](#why-robz-multi-claude)
- [Features](#features)
- [Installation](#installation)
- [Usage](#usage)
- [Signing in](#signing-in)
- [About antivirus software](#about-antivirus-software)
- [How it works](#how-it-works)
- [Known limitations](#known-limitations)
- [Security and privacy](#security-and-privacy)
- [FAQ](#faq)
- [Uninstall](#uninstall)
- [Development](#development)
- [Credits](#credits)
- [Support and contributing](#support-and-contributing)
- [Legal notice](#legal-notice)
- [License](#license)

## Why Robz Multi Claude?

Claude Desktop runs one account per computer. With two accounts, say work and personal, you sign out and back in
every time you switch, and the two can never be open together. Account switchers swap the sign-in of a single app,
and restart Claude to do it.

Robz Multi Claude takes another route: for each extra account it opens the official app as a separate instance, on
its own data folder. The result behaves as if several Claude Desktop apps were installed:

- **Your regular Claude stays exactly as it is.** Its data, Start menu entry, pinned button and `claude://` links are
  untouched.
- **Each extra account is a "profile"**, with its own shortcut on the Desktop and in the Start menu, its own color
  and its own taskbar button.
- **All of them stay open at once.** Signing out of one does not affect the others, and every profile remembers its
  sign-in when you close and reopen it.

## Features

<table>
  <tr>
    <td width="33%" valign="top"><b>Side by side</b><br>
      Your regular Claude and as many profiles as you like run together. Each is a separate instance of the official app.</td>
    <td width="33%" valign="top"><b>Separate sign-ins and settings</b><br>
      Each profile keeps its sign-in, settings and preferences in its own folder. Chat history already belongs to the
      account.</td>
    <td width="33%" valign="top"><b>Its own color and button</b><br>
      The profile's icon is made from the Claude logo installed on your computer, in the color you pick. It gets its
      own taskbar button, which you can pin.</td>
  </tr>
  <tr>
    <td width="33%" valign="top"><b>The official app</b><br>
      Claude Desktop is never patched, copied or modified. Every feature and the whole look stay the same.</td>
    <td width="33%" valign="top"><b>Survives updates</b><br>
      Profiles start through Claude's version-independent launch alias (<code>claude-desktop.exe</code>). When Claude
      updates, every profile opens on the new version.</td>
    <td width="33%" valign="top"><b>Its own Claude Code</b><br>
      A new profile's Code tab uses its own Claude Code folder, so settings, sessions and memory never mix between
      accounts.</td>
  </tr>
  <tr>
    <td width="33%" valign="top"><b>Antivirus friendly</b><br>
      Shortcuts never run a hidden PowerShell; they start a small launcher built from source on your computer. Tested
      with Kaspersky, no exception needed.</td>
    <td width="33%" valign="top"><b>No admin rights</b><br>
      Everything installs in your user folder. No Windows elevation prompt, no system setting changes.</td>
    <td width="33%" valign="top"><b>Collects nothing</b><br>
      The command connects to no server and reads no sessions, cookies or tokens. All the code is in this repository.</td>
  </tr>
</table>

## Installation

**You need:** Windows 10 or 11 and a current Claude Desktop ([claude.ai/download](https://claude.ai/download) or the
Microsoft Store). The .NET Framework 4 that builds the launcher comes with Windows 10 and 11. No admin rights needed.

**1. Install the command.** Open **Windows PowerShell** from the Start menu and paste the line below. Don't use the
terminal inside Claude Desktop: there Windows redirects file writes into the app's package.

```powershell
irm https://github.com/kutsalkiremitci/robz-multi-claude/releases/latest/download/install.ps1 | iex
```

The installer downloads the archive pinned to its version, checks its SHA-256 and installs the `multi-claude` command
in `%USERPROFILE%\.multi-claude`. At the end it asks for a name and a color for your first extra profile.

<details>
<summary><b>Install from source</b></summary>

```powershell
git clone https://github.com/kutsalkiremitci/robz-multi-claude.git
cd robz-multi-claude
powershell -ExecutionPolicy Bypass -File install.ps1
```

This downloads nothing; it installs the files of the checkout.
</details>

**2. Add a profile.** Open a new PowerShell window (the PATH change applies to new windows):

```powershell
multi-claude add Work
```

A color list opens, which you move through with the arrow keys. You can also give the color directly:
`multi-claude add Work --color blue`. A **Claude Work** shortcut appears on the Desktop and in the Start menu.

**3. Open it and sign in.** Click the shortcut and [sign in](#signing-in) with your other account in the window that
opens. Right-click its colored taskbar button and choose **Pin to taskbar** to keep it there.

> [!TIP]
> A profile name is made of English letters, digits and dashes, up to 24 characters: `Work`, `Personal`, `Client-2`.
> Colors: `green`, `blue`, `purple`, `red`, `teal`, `pink`, `gray`, or a hex value such as `C0392B`.

## Usage

| Command | What it does |
|---|---|
| `multi-claude add <name>` | Adds a profile, or renews an existing one's shortcuts and color (with the color picker) |
| `multi-claude add <name> --color <color>` | Gives the color without asking |
| `multi-claude add <name> --claude-code <mode>` | Picks the profile's Claude Code mode (below) |
| `multi-claude list` | Lists profiles, which ones are open, and their Claude Code modes |
| `multi-claude open <name>` | Opens a profile, as its shortcut does |
| `multi-claude code <name>` | Runs Claude Code in this terminal, on the profile's own folder |
| `multi-claude remove <name>` | Removes a profile's shortcuts; its sign-in data is kept |
| `multi-claude doctor` | Checks this computer; `--selftest` also tests taskbar tagging |
| `multi-claude uninstall` | Removes the command and every profile shortcut |

**Claude Code modes.** Claude Desktop's Code tab keeps its settings, sessions and memory in one folder. Two accounts
on the same folder overwrite each other's account record, so each profile picks a mode:

| Mode | The profile's Code tab uses |
|---|---|
| `own` | Its own folder: separate settings, sessions and memory. The default for new profiles |
| `synced` | Its own folder, plus your skills, agents, commands, output styles and `CLAUDE.md` from `~/.claude` |
| `shared` | `~/.claude` itself, shared with your regular Claude |

## Signing in

A browser sign-in returns to Claude through a `claude://` link, and Windows hands that link to whichever Claude is
open, usually your regular one. To sign in to the right profile:

- **By e-mail (recommended):** type your e-mail address in the profile's window. Open the link from the e-mail in your
  browser; if the browser offers to open Claude, choose **Cancel** and ask for a code instead. Type the code in the
  profile's window. This works with every Claude open.
- **With Google or single sign-on (SSO):** quit every other Claude first, including **Quit** from the tray icon, then
  sign in to the profile.

You sign in once: the profile stays signed in when you close and reopen it, and after a restart.

## About antivirus software

In multi-claude, which Robz Multi Claude is based on, profile shortcuts started a hidden PowerShell window. Antivirus
software can treat that pattern as a malicious shortcut: Kaspersky flagged and deleted those shortcuts as
`HEUR:Trojan.WinLNK.Agent.gen`.

In Robz Multi Claude, shortcuts start a small program, `claude-profile.exe`. It is never downloaded:
`multi-claude add` builds it on your computer from the source that comes with the install
([`Launcher.cs`](src/windows/Launcher.cs)), with the .NET Framework compiler that Windows already has. In testing
with Kaspersky Plus, neither the program nor the shortcuts were flagged, and no exception was needed.

- If a shortcut left over from the original multi-claude was flagged, run `multi-claude add <name> --color <color>`
  once more; the shortcut moves to the new launcher.
- If another antivirus complains, please [report it](https://github.com/kutsalkiremitci/robz-multi-claude/issues)
  with the antivirus name and the detection name.

## How it works

- **A profile is a separate data folder.** Claude Desktop is an Electron app that runs one instance per data folder
  and keeps the sign-in inside it. A profile is the official app started with `--user-data-dir=<folder>`.
- **Profile data lives outside AppData**, in `%USERPROFILE%\.multi-claude\data\Claude-<name>`. The Store app redirects
  its AppData writes into its package; here the folder is visible in Explorer and survives an app reset.
- **Its own taskbar button.** Windows groups buttons by AppUserModelID, and every Claude window declares the same one.
  While a profile is open, the launcher gives its windows the ID `MultiClaude.<name>` and the colored icon, also after
  Claude restarts itself once you sign in, and exits when the profile closes.
- **It checks first.** Before tagging windows, the launcher makes sure Claude's helper processes really use the
  profile's folder; otherwise it leaves the windows alone.

More: [docs/how-it-works.md](docs/how-it-works.md) · [docs/troubleshooting.md](docs/troubleshooting.md)

## Known limitations

Some Claude features are registered once per computer, so profiles share them:

- **Global keyboard shortcut (Quick Entry):** only one app can own a shortcut; whichever Claude opens first gets it.
  In each profile's settings, turn the shortcut off or give it another key.
- **Open at login:** leave this setting alone in profiles. The Store app has a single startup entry, so turning it off
  in a profile can turn it off for your regular Claude too.
- **Claude in Chrome** works with the account it was paired with. Browsers find Claude through one entry per computer;
  `add`, `open`, `remove` and `uninstall` put it back on your regular Claude, and `multi-claude doctor` shows it.
- **App updates:** an idle Claude may install an update on its own, which closes every Claude window, profiles
  included. Claude then reopens only the regular app; open your profiles from their shortcuts.
- **Tray icons and notifications** show as the same "Claude" in every instance. The taskbar buttons and shortcuts are
  what tell profiles apart.
- **Cowork** runs in one profile at a time: Claude runs one Cowork virtual machine per Windows user.

## Security and privacy

- **Your sign-ins are left alone.** It never reads, copies or sends sessions, cookies or tokens. Each profile's
  sign-in lives in its own folder, kept by Claude itself.
- **Claude Desktop is never modified.** It does not touch the app's files; it only starts the app.
- **No network.** The `multi-claude` command and the launcher connect to no server. Installing from the internet, the
  script downloads only the release archive from GitHub and checks it against the SHA-256 written into it; releases
  carry GitHub build provenance attestations.
- **The launcher leaves browser settings alone.** Only the command itself repairs the Claude in Chrome entry: a
  program without a reputation rewriting a browser's registry entry is what antivirus behavior checks look for.
- **No admin rights.** It adds its own folder to your user PATH and puts shortcuts in the Start menu and on the
  Desktop.

To report a vulnerability: [SECURITY.md](SECURITY.md).

## FAQ

**Do profiles combine usage limits?**
No. Each profile runs on its own account, with that account's plan and limits.

**Will my regular Claude keep working as before?**
Yes. Its data, Start menu entry, pinned button and `claude://` links do not change; profiles only add their own
shortcuts.

**How is this different from an account switcher?**
Account switchers swap the sign-in of a single Claude and restart it. Robz Multi Claude keeps every account open at
once and never touches sign-ins: each profile signs in on its own.

**Can I use Claude Code in every profile at once?**
Yes. A new profile's Code tab uses its own folder, so two accounts never write the same `~/.claude`. With
`--claude-code synced` your skills and `CLAUDE.md` come along too.

**Can I continue my local projects from another profile?**
Your project files are on disk, so yes: open the same folder in the other profile's Code tab. The Code tab's session
list belongs to the profile and its account, though, so old conversations are not listed in the other profile. To
carry the context over, ask Claude in the old session to summarize where you are into a file, and have the new
session read it. Don't run two profiles on the same project at the same time.

**Does it have a graphical interface?**
Not yet. You add a profile with one command; after that, everything runs from the Desktop and Start menu shortcuts.

**What if the original multi-claude is installed?**
Robz Multi Claude uses the same command, the same folders and the same taskbar IDs, so the install replaces it and
your profiles stay as they are. Run `multi-claude add <name> --color <color>` once per profile to move its shortcuts
to the new launcher.

**How do I update?**
Run the install command again. The launcher rebuilds itself on the next `add` or `open` when its source changed.

**Does it work on macOS or Linux?**
The repository still has multi-claude's macOS and Linux versions, installed with `install.sh`. Robz Multi Claude's
changes are for Windows and were tested on Windows only.

## Uninstall

```powershell
multi-claude uninstall
```

Your profiles' sign-in data and their own Claude Code folders stay in `%USERPROFILE%\.multi-claude\data`; delete that
folder to sign out of those profiles for good. Your regular Claude is not affected.

## Development

```powershell
powershell -ExecutionPolicy Bypass -File tests\windows.tests.ps1                         # Windows tests
powershell -ExecutionPolicy Bypass -File tests\windows-interop.tests.ps1 -EntryPoint Cli # build in a fresh process
npm install; node scripts/render-banners.mjs                                             # icon and README images
```

```
install.ps1            Windows installer (pinned to its version and SHA-256)
src/windows/
  multi-claude.ps1     the command: add, list, open, code, remove, doctor, uninstall
  Launcher.cs          profile launcher (claude-profile.exe): starts Claude, tags its windows
  MultiClaude.cs       window tagging, icon recoloring, shortcut IDs, the user PATH
  Import-Interop.ps1   loads MultiClaude.cs into PowerShell
src/macos, src/linux   multi-claude's macOS and Linux versions
tests/                 Windows, macOS, Linux and icon tests
docs/                  how it works, troubleshooting, README images
scripts/               renders the icon and the README images
assets/logo.svg        the Robz Multi Claude icon
```

**Releasing:** set the same version in `src/windows/multi-claude.ps1` (`$Version`), `src/macos/multi-claude` and
`src/linux/multi-claude` (`VERSION=`), write the notes in [`CHANGELOG.md`](CHANGELOG.md) and push a `vX.Y.Z` tag. The
workflow runs the tests, builds the archives and installers, writes their SHA-256 into the installers and publishes
the release with provenance attestations.

## Credits

- **[multi-claude](https://github.com/thomasog/multi-claude)** (thomasog and contributors): the project Robz Multi
  Claude is based on. The profile, icon recoloring and taskbar ideas and the Windows, macOS and Linux code come from it.
  MIT licensed.

## Support and contributing

- **Setup help:** free support on the [Discord](https://discord.gg/UyyEn7SHm4) server.
- **Bugs and ideas:** [open an issue](https://github.com/kutsalkiremitci/robz-multi-claude/issues). Adding the output
  of `multi-claude doctor` and the profile's `%USERPROFILE%\.multi-claude\profiles\<name>\open.log` speeds things up.
- **Contributing:** pull requests for code, translations or docs are welcome. Guidelines:
  [CONTRIBUTING.md](CONTRIBUTING.md).

## Legal notice

- **An independent project.** Not affiliated with or endorsed by Anthropic. Claude and Anthropic are trademarks of
  Anthropic, PBC, named here only to say which app this tool works with. The repository holds no Claude artwork;
  profile icons are made on your computer from the logo installed there.
- **No warranty.** Provided as is; you are responsible for how you use it.
- **Account rules apply.** Each profile should be used by the account's owner, under Anthropic's terms of use. The
  tool shares no sessions and lifts no usage limits; it only opens the official app on separate folders.

## License

[MIT](LICENSE). multi-claude's copyright notice is kept in the license file.
