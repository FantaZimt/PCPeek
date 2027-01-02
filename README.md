<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/bilder/logo-dunkel.gif">
  <img src="docs/bilder/logo-hell.gif" width="150" alt="Das PCPeek-Logo: ein Monitor, aus dem zwei Augen neugierig herausschauen">
</picture>

# PCPeek

**Wirf einen Blick in deinen PC.**<br>
Temperaturen, Auslastung, FPS und Spielberichte für Windows.

**Deutsch** · [English](README.en.md)

<a href="https://github.com/FantaZimt/PCPeek/releases/latest"><img src="https://img.shields.io/github/v/release/FantaZimt/PCPeek?label=Version&color=FF8A3D" alt="Neueste Version"></a>
<img src="https://img.shields.io/badge/Windows-10%20%7C%2011-4C8DFF" alt="Windows 10 und 11">
<img src="https://img.shields.io/badge/.NET-10-B49CFF" alt=".NET 10">
<img src="https://img.shields.io/badge/VB.NET-WPF-6FD3A5" alt="VB.NET und WPF">
<img src="https://img.shields.io/badge/Sprache-Deutsch%20%7C%20English-E8B968" alt="Deutsch und Englisch">

<a href="https://github.com/FantaZimt/PCPeek/releases/latest"><img src="https://img.shields.io/badge/Herunterladen-FF8A3D?style=for-the-badge" alt="PCPeek herunterladen"></a>
<a href="CHANGELOG.md"><img src="https://img.shields.io/badge/Changelog-2A2F3A?style=for-the-badge" alt="Changelog"></a>
<a href="#installation"><img src="https://img.shields.io/badge/Installation-2A2F3A?style=for-the-badge" alt="Installation"></a>

<br>

<img src="docs/bilder/uebersicht.png" alt="Übersicht mit Kacheln für Prozessor, Grafikkarte, Speicher und Laufwerke">

</div>

## Funktionen

<table>
  <tr>
    <td width="33%" align="center" valign="top"><h3>📊 Übersicht</h3>Große Kacheln mit Verlauf. Ein Klick öffnet die ausführliche Seite.</td>
    <td width="33%" align="center" valign="top"><h3>🌡️ Sensoren</h3>Links die Gruppe wählen, rechts die Werte sehen, dazu ein großer Verlauf. Mit Suche und Favoriten.</td>
    <td width="33%" align="center" valign="top"><h3>🎮 Spielberichte</h3>FPS, Temperaturen und was beim Spielen aufgefallen ist. Auch Benchmarks bekommen einen Bericht.</td>
  </tr>
  <tr>
    <td width="33%" align="center" valign="top"><h3>🖥️ HUD</h3>Blendet deine Werte über dem Spiel ein, auf Wunsch auch den Zustand von G-SYNC und FreeSync.</td>
    <td width="33%" align="center" valign="top"><h3>🏁 Benchmarks</h3>Tests für Prozessor, Grafikkarte und Laufwerke, dazu Stresstests.</td>
    <td width="33%" align="center" valign="top"><h3>🔔 Warnungen</h3>Meldet sich, wenn ein Wert über oder unter deiner Grenze liegt.</td>
  </tr>
  <tr>
    <td width="33%" align="center" valign="top"><h3>💾 Laufwerke</h3>Liest die SMART-Werte aus und schätzt den Zustand ein.</td>
    <td width="33%" align="center" valign="top"><h3>📝 Aufzeichnung</h3>Speichert Messwerte als CSV-Datei, zum Beispiel für Excel. Einschalten unter <b>Einstellungen → Allgemein</b>.</td>
    <td width="33%" align="center" valign="top"><h3>🎨 Designs</h3>23 fertige, ein eigenes und Farben passend zum Hersteller. Fast alle mit Glas-Look und bewegtem Hintergrund.</td>
  </tr>
</table>

### 🎮 Spielberichte

PCPeek erkennt Spiele auf Wunsch von selbst und schreibt mit. Danach siehst du FPS, 1 % Low, Temperaturen und
verständliche Hinweise, zum Beispiel ob die Grafikkarte durch Hitze gebremst wurde.

<img src="docs/bilder/spielbericht.png" alt="Spielbericht mit FPS, Temperaturen und Hinweisen">

### 🖥️ HUD im Spiel

Du bestimmst, welche Werte zu sehen sind, und ziehst das HUD mit der Maus an die richtige Stelle. Schrift, Farben und
Hintergrund lassen sich ändern. Für OLED-Bildschirme gibt es einen Schutz, der das Einbrennrisiko senkt.

<img src="docs/bilder/hud.png" alt="HUD mit FPS und Temperaturen, dazu die Meldung zum Start eines Spielberichts">

> [!NOTE]
> Das HUD funktioniert in Spielen im Fenster- und im randlosen Modus. Im exklusiven Vollbild verdeckt das Spiel das HUD.

### 🧠 Jeder Kern, jeder Thread

Auf der Prozessor-Seite bekommt jeder Kern eine eigene Kachel. Schafft ein Kern zwei Aufgaben gleichzeitig, zeigt PCPeek
beide Threads einzeln. Das gilt für Intel und AMD und lässt sich mit einem Schalter ausblenden.

<img src="docs/bilder/prozessor.png" alt="Prozessor-Seite mit einem Graphen pro Thread">

### 🔍 Alles im Detail

<table>
  <tr>
    <td width="50%"><img src="docs/bilder/grafikkarte.png" alt="Ausführliche Seite der Grafikkarte"></td>
    <td width="50%"><img src="docs/bilder/sensoren.png" alt="Sensoren des Prozessors nach Gruppen, darüber ein großer Verlauf"></td>
  </tr>
  <tr>
    <td align="center"><b>Ausführliche Seiten</b><br>Mit Resizable BAR, PCIe-Anbindung und Treiber</td>
    <td align="center"><b>Alle Sensoren</b><br>Nach Gruppen sortiert, mit Verlauf für jeden Wert</td>
  </tr>
  <tr>
    <td width="50%"><img src="docs/bilder/benchmark.png" alt="Benchmark mit einem 3D-Bild"></td>
    <td width="50%"><img src="docs/bilder/einstellungen.png" alt="Auswahl der Designs in den Einstellungen"></td>
  </tr>
  <tr>
    <td align="center"><b>Benchmarks</b><br>Mit Vergleich zu deinen früheren Läufen</td>
    <td align="center"><b>Einstellungen</b><br>Änderungen gelten sofort</td>
  </tr>
</table>

### 🎨 Designs

<img src="docs/bilder/designs.png" alt="Sechs Designs: Standard, Himmel, Lava, Zuckerwatte, Neon und Bauplan">

> [!IMPORTANT]
> **Datenschutz:** Die Hardware auf allen Bildern ist ausgedacht, genauso die Messwerte, Spiele und Spielberichte.
> So verrät kein Bild etwas über einen echten PC.

## Installation

1. Lade unter [Releases](https://github.com/FantaZimt/PCPeek/releases/latest) die Datei
   `PCPeek-…-win-x64.zip` herunter.
2. Entpacke sie in einen Ordner deiner Wahl.
3. Starte `PCPeek.exe`. Windows fragt nach Administratorrechten, weil sich die meisten Sensoren sonst nicht
   auslesen lassen.

.NET ist schon dabei. Du brauchst Windows 10 oder 11 mit 64 Bit.

> [!TIP]
> Beim ersten Start kann Windows vor einer unbekannten App warnen, weil das Programm nicht signiert ist.

### Empfohlene Ergänzungen

Beides kannst du in PCPeek unter **Einstellungen → Treiber** einrichten oder selbst installieren:

| Programm | Wofür | Befehl |
|---|---|---|
| [PawnIO](https://pawnio.eu) | CPU-Temperaturen, Spannungen und Lüfter | `winget install --id namazso.PawnIO -e` |
| [PresentMon](https://github.com/GameTechDev/PresentMon) | FPS und Latenz | `winget install --id Intel.PresentMon.Console -e --scope machine` |

Den Befehl für PresentMon führst du in einem Terminal mit Administratorrechten aus.

## Häufige Fragen

<details>
<summary><b>Warum steht bei manchen Werten nur ein Strich?</b></summary>
<br>

Dann liefert die Hardware diesen Wert nicht. PCPeek denkt sich keine Werte aus. Fehlen CPU-Temperaturen oder Lüfter,
ist meist PawnIO noch nicht installiert.
</details>

<details>
<summary><b>Warum fehlen Sensoren in der Liste?</b></summary>
<br>

Sensoren, die bisher nur 0 oder gar nichts gemeldet haben, sind ausgeblendet. Das Menü mit den drei Punkten zeigt sie mit „Inaktive zeigen“ an.
</details>

<details>
<summary><b>Wie bekomme ich Updates?</b></summary>
<br>

PCPeek fragt nach dem Start einmal bei GitHub nach und zeigt dir, wenn es eine neue Version gibt. Angaben zu deinem PC
werden dabei nicht gesendet. Ein Klick auf **Jetzt aktualisieren** lädt sie,
prüft ihre digitale Signatur und startet PCPeek neu. Startet die neue Version nicht, kommt die alte zurück.
Läuft gerade ein Spiel, kannst du das Update auch erst danach installieren lassen. Der Spielbericht wird vorher gespeichert.
Unter **Einstellungen → Info** kannst du die Prüfung abschalten oder einstellen, dass du lieber selbst herunterlädst. Dann beendest
du PCPeek und entpackst die neue Zip in denselben Ordner. Deine Einstellungen bleiben in beiden Fällen erhalten.
</details>

<details>
<summary><b>Wo liegen meine Daten?</b></summary>
<br>

Einstellungen, Benchmarks und Spielberichte liegen in `%LocalAppData%\PCPeek`, Aufzeichnungen in
`Dokumente\PCPeek`.
</details>

## Selbst bauen

Du brauchst Visual Studio mit der Workload „.NET-Desktopentwicklung“ und das .NET 10 SDK.

1. Öffne `PCPeek.vbproj`. Die Pakete werden beim ersten Bauen geladen.
2. Drücke **F5**. Falls Visual Studio anbietet, sich als Administrator neu zu starten, nimm das an.

Was in welcher Datei steckt, erklärt die [Beschreibung des Quellcodes](docs/STRUCTURE.md) (auf Englisch).

## Nutzung

Du darfst PCPeek kostenlos benutzen und dir den Code ansehen. Eine Open-Source-Lizenz gibt es bisher nicht: Den Code in
eigene Projekte zu übernehmen, zu verändern oder weiterzugeben ist nur mit Erlaubnis gestattet. Das Programm kommt ohne
Gewähr, du benutzt es auf eigene Verantwortung. Für die fremden Bausteine gelten deren eigene Lizenzen.

## Verwendete Projekte

- [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) liest die Sensoren aus.
- [DiskInfoToolkit](https://www.nuget.org/packages/DiskInfoToolkit) liefert die SMART-Werte der Laufwerke.
- [PawnIO](https://pawnio.eu) ist der Treiber für den Zugriff auf die Hardware.
- [PresentMon](https://github.com/GameTechDev/PresentMon) von Intel misst FPS und Latenz.

Welche fremde Software im fertigen Programm steckt und unter welcher Lizenz, steht in den
[Lizenzhinweisen](licenses/THIRD-PARTY-NOTICES.md) (auf Englisch). Alle Produkt- und Firmennamen gehören ihren
Eigentümern. PCPeek hat mit diesen Firmen nichts zu tun.

<div align="center">
<br>

Gefällt dir PCPeek? Dann lass gern einen ⭐ da.

</div>
