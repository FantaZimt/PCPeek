<div align="center">

<img src="docs/bilder/logo.png" width="96" alt="PCPeek logo">

# PCPeek

[Deutsch](README.md) · **English**

**Your PC at a glance: temperatures, load, FPS and game reports for Windows.**

![Windows 10 and 11](https://img.shields.io/badge/Windows-10%20%7C%2011-FF8A3D)
![.NET 10](https://img.shields.io/badge/.NET-10-B49CFF)
![VB.NET and WPF](https://img.shields.io/badge/VB.NET-WPF-6FD3A5)
![English and German](https://img.shields.io/badge/Language-English%20%7C%20Deutsch-E8B968)

[**Download**](https://github.com/FantaZimt/PCPeek/releases/latest) ·
[Changelog](CHANGELOG.en.md) ·
[Features](#features) ·
[Installation](#installation) ·
[Build it yourself](#build-it-yourself)

<img src="docs/bilder/en/uebersicht.png" alt="Dashboard with tiles for processor, graphics card, memory and drives">

</div>

## Features

| Area | What it does |
|---|---|
| 📊 **Dashboard** | Large tiles with graphs. One click opens the detailed page. |
| 🌡️ **Sensors** | Current value, minimum, average and maximum, with search, filters and favorites. |
| 🎮 **Game reports** | Shows FPS, temperatures and anything unusual after you have played. Benchmarks get a report too. |
| 🖥️ **HUD** | Displays your values on top of the game. |
| 🏁 **Benchmarks** | Tests for processor, graphics card and drives, plus stress tests. |
| 🔔 **Warnings** | Tells you when a value goes above or below your limit. |
| 💾 **Storage** | Reads the SMART values and rates the health of your drives. |
| 📝 **Recording** | Saves readings as a CSV file, for Excel for example. Switch it on under **Settings → General**. |
| 🎨 **Themes** | 23 ready-made themes, one of your own, and colors that match the manufacturer. Almost all with a glass look and a moving background, from waves of light to lava. |

### Game reports

If you like, PCPeek recognizes games by itself and records them. Afterwards you see FPS, 1% low, temperatures and
easy-to-understand notes, for example whether heat slowed down the graphics card.

<img src="docs/bilder/en/spielbericht.png" alt="Game report with FPS, temperatures and notes">

### HUD in the game

You choose which values are shown and drag the HUD to the right place with the mouse. Font, colors and background can be
changed. For OLED screens there is a protection that lowers the risk of burn-in.

<img src="docs/bilder/en/hud.png" alt="HUD with FPS and temperatures, and the message that a game report has started">

> [!NOTE]
> The HUD works in games that run in a window or in borderless mode. In exclusive full screen the game covers the HUD.

### Every core, every thread

On the processor page every core has its own tile. If a core can handle two tasks at once, PCPeek shows both threads
separately. This works for Intel and AMD, and a switch turns it off.

<img src="docs/bilder/en/prozessor.png" alt="Processor page with one graph per thread">

### All the details

<table>
  <tr>
    <td width="50%"><img src="docs/bilder/en/grafikkarte.png" alt="Detailed page of the graphics card"></td>
    <td width="50%"><img src="docs/bilder/en/sensoren.png" alt="List of the processor sensors"></td>
  </tr>
  <tr>
    <td align="center"><b>Detailed pages</b><br>With Resizable BAR, PCIe connection and driver</td>
    <td align="center"><b>All sensors</b><br>With colors by temperature, if you like</td>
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

### Themes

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

Sensors that have only reported 0 or nothing so far are hidden. “Show inactive” makes them visible.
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
