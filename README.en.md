<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/bilder/logo-dunkel.gif">
  <img src="docs/bilder/logo-hell.gif" width="150" alt="The PCPeek logo: a monitor with two curious eyes peeking out">
</picture>

# PCPeek

**Take a peek inside your PC.**<br>
Temperatures, load, FPS and game reports for Windows.

[Deutsch](README.md) · **English**

<a href="https://github.com/FantaZimt/PCPeek/releases/latest"><img src="https://img.shields.io/github/v/release/FantaZimt/PCPeek?label=Version&color=FF8A3D" alt="Latest version"></a>
<img src="https://img.shields.io/badge/Windows-10%20%7C%2011-4C8DFF" alt="Windows 10 and 11">
<img src="https://img.shields.io/badge/.NET-10-B49CFF" alt=".NET 10">
<img src="https://img.shields.io/badge/VB.NET-WPF-6FD3A5" alt="VB.NET and WPF">
<img src="https://img.shields.io/badge/Language-English%20%7C%20Deutsch-E8B968" alt="English and German">

<a href="https://github.com/FantaZimt/PCPeek/releases/latest"><img src="https://img.shields.io/badge/Download-FF8A3D?style=for-the-badge" alt="Download PCPeek"></a>
<a href="CHANGELOG.en.md"><img src="https://img.shields.io/badge/Changelog-2A2F3A?style=for-the-badge" alt="Changelog"></a>
<a href="#installation"><img src="https://img.shields.io/badge/Installation-2A2F3A?style=for-the-badge" alt="Installation"></a>

<br>

<img src="docs/bilder/en/uebersicht.png" alt="Dashboard with tiles for processor, graphics card, memory and drives">

</div>

## Features

<table>
  <tr>
    <td width="33%" align="center" valign="top"><h3>📊 Dashboard</h3>Large tiles with graphs. One click opens the detailed page.</td>
    <td width="33%" align="center" valign="top"><h3>🌡️ Sensors</h3>Choose a group on the left, see its values on the right, with a large graph. Includes search and favorites.</td>
    <td width="33%" align="center" valign="top"><h3>🎮 Game reports</h3>FPS, temperatures and anything unusual while you played. Benchmarks get a report too.</td>
  </tr>
  <tr>
    <td width="33%" align="center" valign="top"><h3>🖥️ HUD</h3>Displays your values on top of the game, including the state of G-SYNC and FreeSync if you like.</td>
    <td width="33%" align="center" valign="top"><h3>🏁 Benchmarks</h3>Tests for processor, graphics card and drives, plus stress tests.</td>
    <td width="33%" align="center" valign="top"><h3>🔔 Warnings</h3>Tells you when a value goes above or below your limit.</td>
  </tr>
  <tr>
    <td width="33%" align="center" valign="top"><h3>💾 Storage</h3>Reads the SMART values and rates the health of your drives.</td>
    <td width="33%" align="center" valign="top"><h3>📝 Recording</h3>Saves readings as a CSV file, for Excel for example. Switch it on under <b>Settings → General</b>.</td>
    <td width="33%" align="center" valign="top"><h3>🎨 Themes</h3>23 ready-made, one of your own, and colors that match the manufacturer. Almost all with a glass look and a moving background.</td>
  </tr>
</table>

### 🎮 Game reports

If you like, PCPeek recognizes games by itself and records them. Afterwards you see FPS, 1% low, temperatures and
easy-to-understand notes, for example whether heat slowed down the graphics card.

<img src="docs/bilder/en/spielbericht.png" alt="Game report with FPS, temperatures and notes">

### 🖥️ HUD in the game

You choose which values are shown and drag the HUD to the right place with the mouse. Font, colors and background can be
changed. For OLED screens there is a protection that lowers the risk of burn-in.

<img src="docs/bilder/en/hud.png" alt="HUD with FPS and temperatures, and the message that a game report has started">

> [!NOTE]
> The HUD works in games that run in a window or in borderless mode. In exclusive full screen the game covers the HUD.

### 🧠 Every core, every thread

On the processor page every core has its own tile. If a core can handle two tasks at once, PCPeek shows both threads
separately. This works for Intel and AMD, and a switch turns it off.

<img src="docs/bilder/en/prozessor.png" alt="Processor page with one graph per thread">

### 🔍 All the details

<table>
  <tr>
    <td width="50%"><img src="docs/bilder/en/grafikkarte.png" alt="Detailed page of the graphics card"></td>
    <td width="50%"><img src="docs/bilder/en/sensoren.png" alt="Processor sensors by group, with a large graph above"></td>
  </tr>
  <tr>
    <td align="center"><b>Detailed pages</b><br>With Resizable BAR, PCIe connection and driver</td>
    <td align="center"><b>All sensors</b><br>Sorted into groups, with a graph for every value</td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/bilder/en/benchmark.png" alt="Benchmark with a 3D image"></td>
    <td width="50%"><img src="docs/bilder/en/einstellungen.png" alt="Choice of themes in the settings"></td>
  </tr>
  <tr>
    <td align="center"><b>Benchmarks</b><br>Compared with your earlier runs</td>
    <td align="center"><b>Settings</b><br>Changes apply immediately</td>
  </tr>
</table>

### 🎨 Themes

<img src="docs/bilder/en/designs.png" alt="Six themes: Standard, Sky, Lava, Candy, Neon and Blueprint">

> [!IMPORTANT]
> **Privacy:** The hardware in all pictures is made up, and so are the readings, games and game reports.
> No picture reveals anything about a real PC.

## Installation

1. Download the file `PCPeek-…-win-x64.zip` from [Releases](https://github.com/FantaZimt/PCPeek/releases/latest).
2. Extract it to a folder of your choice.
3. Start `PCPeek.exe`. Windows asks for administrator rights because most sensors cannot be read without them.

.NET is already included. You need Windows 10 or 11, 64-bit. You can switch the language in the settings.

> [!TIP]
> Windows may warn about an unknown app on the first start because the program is not signed.

### Recommended additions

You can set up both in PCPeek under **Settings → Drivers** or install them yourself:

| Program | What for | Command |
|---|---|---|
| [PawnIO](https://pawnio.eu) | CPU temperatures, voltages and fans | `winget install --id namazso.PawnIO -e` |
| [PresentMon](https://github.com/GameTechDev/PresentMon) | FPS and latency | `winget install --id Intel.PresentMon.Console -e --scope machine` |

Run the command for PresentMon in a terminal with administrator rights.

## Frequently asked questions

<details>
<summary><b>Why do some values only show a dash?</b></summary>
<br>

Then the hardware does not provide this value. PCPeek does not make up any values. If CPU temperatures or fans are
missing, PawnIO is usually not installed yet.
</details>

<details>
<summary><b>Why are sensors missing from the list?</b></summary>
<br>

Sensors that have only reported 0 or nothing so far are hidden. “Show inactive” in the menu with the three dots makes them visible.
</details>

<details>
<summary><b>How do I get updates?</b></summary>
<br>

PCPeek asks GitHub once after the start and tells you when there is a new version. Nothing about your PC is sent. One click
on **Update now** loads it, checks its digital signature and restarts PCPeek. If the new version does not start, the old one comes back.
While a game is running, you can have the update installed after the game. The game report is saved first.
Under **Settings → Info** you can switch off the check or choose to download updates yourself. Then close PCPeek and extract the
new zip to the same folder. Your settings are kept either way.
</details>

<details>
<summary><b>Where is my data?</b></summary>
<br>

Settings, benchmarks and game reports are stored in `%LocalAppData%\PCPeek`, recordings in `Documents\PCPeek`.
</details>

## Build it yourself

You need Visual Studio with the “.NET desktop development” workload and the .NET 10 SDK.

1. Open `PCPeek.vbproj`. The packages are loaded with the first build.
2. Press **F5**. If Visual Studio offers to restart as administrator, accept it.

The [description of the source code](docs/STRUCTURE.md) explains what is in which file.

## Terms of use

You may use PCPeek free of charge and look at the code. There is no open source license so far: using the code in your
own projects, changing it or passing it on requires permission. The program comes without any warranty, and you use it at
your own risk. The libraries by others have their own licenses.

## Projects used

- [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) reads the sensors.
- [DiskInfoToolkit](https://www.nuget.org/packages/DiskInfoToolkit) provides the SMART values of the drives.
- [PawnIO](https://pawnio.eu) is the driver that gives access to the hardware.
- [PresentMon](https://github.com/GameTechDev/PresentMon) by Intel measures FPS and latency.

The [license notices](licenses/THIRD-PARTY-NOTICES.md) list the software by others inside the finished program and its
licenses. All product and company names belong to their owners. PCPeek is not connected to any of these companies.

<div align="center">
<br>

Do you like PCPeek? A ⭐ would be nice.

</div>
