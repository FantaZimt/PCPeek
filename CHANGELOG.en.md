# Changelog

[Deutsch](CHANGELOG.md) · **English**

## 1.23.1 (2027-01-02)

### Improved
- **Help on the sensor pages:** The info symbol next to the heading shows everything you can do there: choose, move, color, favorites, HUD, warnings and sorting.

## 1.23.0 (2027-01-02)

### New
- **Move the cards:** On the sensor pages, you can arrange the cards on the left with the mouse. Devices change places with each other, groups such as temperature or clock within their device. PCPeek remembers the order, and the menu with the three dots brings back the standard one.

## 1.22.3 (2027-01-02)

### Fixed
- **Color of motherboard and network:** Under “All sensors”, both now have the same color as on the dashboard, for example red for a motherboard made by MSI.
- **No more duplicate network entries:** Windows reports every adapter several times, for example as “Ethernet-QoS Packet Scheduler”. PCPeek now shows it only once.

## 1.22.2 (2027-01-02)

### Improved
- **One color for what belongs together:** Choose a device on the left under “All sensors”, and it and its groups take on the color of the part, connected by a line.

## 1.22.1 (2027-01-02)

### Improved
- **A tidier menu:** Processor, graphics card and the other parts are now below “Hardware”, which you can open and close. PCPeek remembers what you prefer.
- **Take back a choice:** A second click on a device under “All sensors” deselects it. This also works for the groups, for example temperature.

## 1.22.0 (2027-01-02)

### Improved
- **Sensor pages rebuilt:** Choose a group on the left, for example temperature or clock, and the right side shows only its values. The sensor you click appears in large above them, with its graph. “All sensors” and the favorites list the devices on the left.
- **A calmer table:** The numbers are aligned on the right, and the symbols for color, HUD and warning only appear under the mouse. “Reset statistics” and “Show inactive” are now in the menu with the three dots.

## 1.21.0 (2027-01-02)

### New
- **G-SYNC and FreeSync:** The graphics page shows whether your monitor is ready. If you like, the HUD shows it too, and the game report tells how long G-SYNC was active. With AMD, PCPeek can only see whether FreeSync is switched on.

## 1.20.0 (2027-01-02)

### New
- **Changelog:** “Settings > Changelog” shows what has changed in every version, back to the very first. The newest have their own tabs, the older ones unfold in a list.

## 1.19.1 (2027-01-02)

### Fixed
- **GPU memory was missing:** With NVIDIA cards the value got lost, because two sensors share the same id. It now appears in new game reports, and the report points out when the graphics memory was almost full. The value is also available again in the HUD and for warnings.

## 1.19.0 (2027-01-02)

### New
- **Delete several reports at once:** Below the list of game reports there is now “Delete several”. Tick the reports or choose “All”. PCPeek asks once more before deleting.
- **Reports for benchmarks:** Every finished benchmark and stress test gets its own report with result, temperatures and graphs. Benchmarks are compared with the last time.
- **Running time:** The system status and the page show how long a game report or benchmark has been running.

## 1.18.3 (2027-01-02)

### Improved
- **Values appear almost with the window:** PCPeek now looks for all hardware at the same time instead of one after another. On the test PC the first values appear about 0.1 seconds after the window, before it was about 0.9 seconds.
- **Memory modules appear sooner:** Their values, for example the temperature, appear about 2 seconds earlier.
- **More honest maximum:** The very first reading no longer counts for minimum, average and maximum, because PCPeek itself is still starting at that moment.

## 1.18.2 (2027-01-02)

### Improved
- **First values appear much sooner:** Finding the memory modules takes long. PCPeek no longer waits for it and shows all other values at once. On the test PC they appear after about 1.5 instead of 3.7 seconds.
- **Memory load from the start:** At first it comes straight from Windows. Only the values of the single modules, for example their temperature, appear by themselves about 3 seconds later.

## 1.18.1 (2027-01-02)

### Improved
- **Values appear sooner:** PCPeek now looks for the hardware while the window is still being built. On the test PC the first values therefore appear about half a second sooner: after 3.75 instead of 4.25 seconds.
- **Faster first start:** The program is now partly precompiled. This makes the zip about 2 MB larger.

## 1.18.0 (2027-01-02)

### New
- **New color window:** The color wheel now has the glass look and glows in the color you are choosing. The “Done” button is gone: every color applies at once, and a click beside the window closes it.
- **Pipette:** Pick a color straight from the screen, with a magnifying glass. The picture for it only stays in memory and is not saved.
- **Goes well with it:** Seven matching suggestions for every color.
- **Recently used:** The last seven colors are kept.
- **Also:** random color, copy the color code, the name of the color, and brightness with the mouse wheel.

## 1.17.1 (2027-01-02)

### Improved
- **Protection against power failures:** If the PC goes off in the middle of an update, PCPeek tidies up at the next start and brings the old version back. If the update was already complete, the new one stays.
- **One more check:** PCPeek checks the unpacked files a second time right before the exchange. If anything was changed, nothing is exchanged.

Both take effect from the next update after this version.

## 1.17.0 (2027-01-02)

### New
- **Update after the game:** While a game is running, you can put off the update with “After the game”. PCPeek saves the game report first and updates itself about 30 seconds after the game has ended.
- **Matching windows:** Questions and messages now appear in the look of PCPeek instead of the gray Windows box.
- **Stays in the background:** If PCPeek was only visible next to the clock during the update, it comes back there.

## 1.16.2 (2027-01-02)

### New
- **Updates explained:** “Settings > Info” has a small info symbol next to “Updates”. It shows step by step how an update works and how PCPeek checks it.

## 1.16.1 (2027-01-02)

### New
- **Glass look for all themes except Black:** Soft waves of light in your accent color drift behind the window, and the tiles let them shine through a little. System status, buttons, input fields and tables are made of glass now, too.
- **Warnings as well:** They let a little less through, so you can read them on any background.
- **Check for updates faster:** The system status now shows the version number, and a click on the symbol next to it checks for updates.
- **Your choice:** “Settings > Appearance” offers “Moving”, “Still” and “Off”. With “Off”, everything is solid again.

## 1.15.0 (2027-01-02)

### New
- **The special themes come alive:** Lava glows and throws sparks, clouds drift by in Candy, Neon drives into the sunset, characters fall in Terminal, gears turn in Blueprint, and your own theme gets soft lights in your accent color.
- **Details to match:** Each of these themes has its own buttons and a small symbol next to the logo.
- **Your choice:** “Settings > Appearance” offers “Moving”, “Still” and “Off”. Things only move while you use PCPeek, and everything stands still during benchmarks.

## 1.14.2 (2027-01-02)

### New
- **See problems at once:** A box at the top of the detail pages now says what is wrong, where and why. This covers drives that need attention, active warnings, Resizable BAR being off and memory running with a single channel.
- **Drives:** The tile names the affected drive. A button leads straight to its SMART values, where the value in question is highlighted.

## 1.14.1 (2027-01-02)

### New
- **Six new themes:** Basalt, Mint, Lavender, Blueprint, Lava and Candy.
- **Clear warning:** If the signature of an update is not valid, PCPeek now warns in red and installs nothing.

## 1.14.0 (2027-01-02)

### New
- **Update with one click:** From this version on, PCPeek loads an update after your click, exchanges the files and restarts. If the new version does not start, the old one comes back automatically.
- **Digital signature:** PCPeek only installs updates with a valid signature. Everything else is rejected.
- **Your choice:** Under Settings > Info you can choose “Update directly” or “Download myself”.

## 1.13.3 (2027-01-02)

### New
- **Total power in the game report:** The “Power (W)” tile shows the average of processor and graphics card together in the top right corner. Rest the mouse on the graph to see the sum for any moment. This also works for older reports in which both values were measured.

## 1.13.2 (2027-01-01)

### Changed
- **New logo:** A curious monitor now peeks out of PCPeek. In the window it takes on the accent color of your theme.

## 1.13.1 (2027-01-01)

### Changed
- **Recording is now optional:** Its menu entry is hidden at first, also after an update. You can switch it on under Settings > General. Your existing recordings are kept.

## 1.13.0 (2027-01-01)

### New
- **Automatic update check:** PCPeek asks GitHub after the start whether there is a new version. You can switch this off under Settings > Info.
- **Notice in the window** with “Download” and “Later”, plus a line in the system status
- **Notice in the tray:** one short message for each new version, plus an entry in the right-click menu
- Nothing about your PC is sent, and nothing is installed by itself.

## 1.12.0 (2027-01-01)

### New
- **Check for updates:** One click under Settings > Info shows whether there is a new version. PCPeek only asks when you click.
- **Project on GitHub** is linked there

## 1.11.1 (2027-01-01)

### Changed
- **New name:** The program is now called PCPeek.

## 1.10.0 (2027-01-01)

### New
- **Graphs for every thread:** On the processor page, every core with two threads shows both separately. A switch turns this off.
- **License notices:** The notices of the software used are now included with the program.

## 1.9.1 (2027-01-01)

### New
- **Message at the start:** As soon as a game is recognized, a small card appears without sound. The switch now covers start and end.

## 1.9.0 (2027-01-01)

### New
- **Game reports:** After playing you see FPS, temperatures, load and power with graphs, and what stood out. If you like, games are recognized automatically.
- **Extended overview:** A button leads from the sensors to the detailed page and back.

### Improved
- **Tidier tables:** The “Type” column disappears where it would be almost empty.

## 1.8.0 (2027-01-01)

### New
- **More vendor colors:** About 80 brands, including graphics cards, motherboards, memory, drives and ready-made PCs. The maker of your graphics card is recognized, too.
- **Right click in tables:** It now also offers favorite, HUD and warning.

### Improved
- **Clearer tables:** The symbols are always visible and explained at the bottom.

## 1.7.0 (2027-01-01)

### New
- **P and E cores:** The overview shows how many cores of each kind your processor has.
- **New settings:** Areas on the left, one card per topic on the right. Every theme has a small preview.
- **More choices:** Light and dark together with Windows, start page, length of the graphs, remembering the window size and always on top.
- **Backup:** All settings can be saved to a file and loaded again.

## 1.6.0 (2027-01-01)

### New
- **Vendor colors everywhere:** Motherboard, network and memory now have the color of their brand, too. Every drive name has its own.
- **Own colors:** You can also choose the colors of motherboard and network yourself.

## 1.5.0 (2027-01-01)

### New
- **Motherboard page:** Temperatures, fans, voltages and BIOS version.
- **Network page:** Download and upload with a graph, speed, addresses and amount of data.
- **PCIe:** The graphics card shows which connection is used and what it supports.

### Fixed
- **Right adapter:** The network sometimes showed an internal entry of Windows.

## 1.4.0 (2027-01-01)

### New
- **New overview:** Four large tiles for processor, graphics card, memory and drives, plus two narrow ones for motherboard and network.
- **Preview:** Rest the mouse on a tile and the matching page appears beside it.

## 1.3.0 (2027-01-01)

### New
- **New warnings:** Every warning is a card of its own. In the HUD the affected line turns red.
- **Favorites for whole groups:** One star adds a group or a whole device.
- **More facts:** Resizable BAR, memory channels, PCIe and the condition of the drives.

## 1.2.0 (2027-01-01)

### New
- **Color the tables:** Rows and columns get a color with a right click.
- **Sort the HUD:** Drag entries to the right place with the mouse.

## 1.1.0 (2027-01-01)

### New
- **New benchmarks:** The processor calculates a 3D picture, the graphics card flies through a 3D city. You see both live.
- **Stress test:** For processor and graphics card, with a fixed time or until you stop it.

### Fixed
- **No more shaking:** The benchmark page could jitter at some window sizes.

## 1.0.0 (2026-12-31)

### The first version
- **Sensors:** All values of your PC with minimum, average, maximum, search and favorites.
- **HUD:** Values on top of the game, with FPS and latency if you like, and with protection for OLED screens.
- **Warnings and drives:** Messages when values get too high, and the SMART values of your drives.
- **Benchmarks:** Measurements for processor, graphics card and every drive.
- **Look:** 17 themes, one of your own and a color wheel, in German and English.
- **In the background:** Start with Windows and a symbol next to the clock.
