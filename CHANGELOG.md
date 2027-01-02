# Changelog

**Deutsch** · [English](CHANGELOG.en.md)

## 1.23.1 (2027-01-02)

### Verbessert
- **Erklärung auf den Sensor-Seiten:** Das Info-Symbol neben der Überschrift zeigt, was du dort alles machen kannst: auswählen, verschieben, färben, Favoriten, HUD, Warnungen und sortieren.

## 1.23.0 (2027-01-02)

### Neu
- **Karten verschieben:** Auf den Sensor-Seiten ordnest du die Karten links mit der Maus. Geräte tauschen untereinander den Platz, Gruppen wie Temperatur oder Takt innerhalb ihres Geräts. PCPeek merkt sich die Reihenfolge, und im Menü mit den drei Punkten stellst du die normale wieder her.

## 1.22.3 (2027-01-02)

### Behoben
- **Farbe von Mainboard und Netzwerk:** Beide haben bei „Alle Sensoren“ jetzt dieselbe Farbe wie in der Übersicht, zum Beispiel Rot für ein Mainboard von MSI.
- **Keine doppelten Netzwerk-Einträge:** Windows meldet jeden Anschluss mehrfach, zum Beispiel als „Ethernet-QoS Packet Scheduler“. PCPeek zeigt ihn jetzt nur noch einmal.

## 1.22.2 (2027-01-02)

### Verbessert
- **Zusammengehöriges in einer Farbe:** Wählst du bei „Alle Sensoren“ links ein Gerät, bekommen es und seine Gruppen die Farbe des Bauteils, und eine Linie verbindet sie.

## 1.22.1 (2027-01-02)

### Verbessert
- **Aufgeräumtes Menü:** Prozessor, Grafikkarte und die anderen Bauteile stecken jetzt unter „Hardware“ und lassen sich auf- und zuklappen. PCPeek merkt sich, was dir lieber ist.
- **Auswahl zurücknehmen:** Ein zweiter Klick auf ein Gerät bei „Alle Sensoren“ wählt es wieder ab. Das klappt auch bei den Gruppen, zum Beispiel Temperatur.

## 1.22.0 (2027-01-02)

### Verbessert
- **Sensor-Seiten neu aufgebaut:** Links wählst du die Gruppe, zum Beispiel Temperatur oder Takt, rechts stehen nur noch ihre Werte. Der angeklickte Sensor erscheint oben groß mit Verlauf. Bei „Alle Sensoren“ und den Favoriten stehen links die Geräte.
- **Ruhigere Tabelle:** Die Zahlen stehen rechtsbündig untereinander, und die Symbole für Farbe, HUD und Warnung erscheinen erst unter der Maus. „Statistik zurücksetzen“ und „Inaktive zeigen“ sind jetzt im Menü mit den drei Punkten.

## 1.21.0 (2027-01-02)

### Neu
- **G-SYNC und FreeSync:** Die Grafikkarten-Seite zeigt, ob dein Monitor bereit ist. Auf Wunsch steht es auch im HUD, und der Spielbericht sagt, wie lange G-SYNC aktiv war. Bei AMD lässt sich nur auslesen, ob FreeSync eingeschaltet ist.

## 1.20.0 (2027-01-02)

### Neu
- **Changelog:** Unter „Einstellungen > Changelog“ steht, was sich in jeder Version geändert hat, bis zurück zur allerersten. Die neuesten haben eigene Reiter, die älteren klappst du in einer Liste auf.

## 1.19.1 (2027-01-02)

### Behoben
- **GPU-Speicher fehlte:** Bei NVIDIA-Karten ging der Wert verloren, weil zwei Sensoren dieselbe Kennung haben. Jetzt steht er in neuen Spielberichten, und der Bericht weist darauf hin, wenn der Grafikspeicher fast voll war. Auch im HUD und bei den Warnungen ist der Wert wieder verfügbar.

## 1.19.0 (2027-01-02)

### Neu
- **Mehrere Berichte auf einmal löschen:** Unter der Liste der Spielberichte gibt es jetzt „Mehrere löschen“. Berichte ankreuzen oder „Alle“ wählen, fertig. Vor dem Löschen fragt PCPeek noch einmal nach.
- **Berichte für Benchmarks:** Jeder fertige Benchmark und Stresstest bekommt einen eigenen Bericht mit Ergebnis, Temperaturen und Verlauf. Benchmarks werden mit dem letzten Mal verglichen.
- **Laufzeit:** Im Systemstatus und auf der Seite siehst du, wie lange ein Spielbericht oder Benchmark schon läuft.

## 1.18.3 (2027-01-02)

### Verbessert
- **Werte kommen fast mit dem Fenster:** PCPeek sucht jetzt alle Bauteile gleichzeitig statt nacheinander. Auf dem Testrechner sind die ersten Werte etwa 0,1 Sekunden nach dem Fenster da, vorher waren es etwa 0,9 Sekunden.
- **RAM-Riegel schneller da:** Ihre Werte, zum Beispiel die Temperatur, erscheinen etwa 2 Sekunden früher.
- **Ehrlicheres Maximum:** Die allererste Messung zählt nicht mehr bei Minimum, Mittelwert und Maximum mit, weil PCPeek in dem Moment selbst noch startet.

## 1.18.2 (2027-01-02)

### Verbessert
- **Erste Werte viel schneller da:** Die Suche nach den RAM-Riegeln dauert lange. PCPeek wartet nicht mehr darauf und zeigt alle anderen Werte sofort. Auf dem Testrechner sind sie nach etwa 1,5 statt 3,7 Sekunden da.
- **RAM-Auslastung von Anfang an:** Sie kommt am Anfang direkt von Windows. Nur die Werte der einzelnen Riegel, zum Beispiel die Temperatur, erscheinen etwa 3 Sekunden später von selbst.

## 1.18.1 (2027-01-02)

### Verbessert
- **Werte sind schneller da:** PCPeek sucht die Bauteile jetzt schon, während das Fenster aufgebaut wird. Auf dem Testrechner erscheinen die ersten Werte dadurch etwa eine halbe Sekunde früher: nach 3,75 statt 4,25 Sekunden.
- **Schnellerer erster Start:** Das Programm ist jetzt teilweise vorkompiliert. Die Zip ist dadurch etwa 2 MB größer.

## 1.18.0 (2027-01-02)

### Neu
- **Neues Farbfenster:** Der Farbkreis ist jetzt im Glas-Look und leuchtet in der Farbe, die du gerade wählst. Den Knopf „Fertig“ gibt es nicht mehr: Jede Farbe gilt sofort, und ein Klick daneben schließt das Fenster.
- **Pipette:** Nimm eine Farbe direkt vom Bildschirm auf, mit Lupe. Das Bild dafür bleibt nur im Arbeitsspeicher und wird nicht gespeichert.
- **Passt dazu:** Zu jeder Farbe bekommst du sieben passende Vorschläge.
- **Zuletzt verwendet:** Die letzten sieben Farben bleiben gespeichert.
- **Außerdem:** Zufallsfarbe, Farbcode kopieren, der Name der Farbe und Helligkeit mit dem Mausrad.

## 1.17.1 (2027-01-02)

### Verbessert
- **Schutz bei Stromausfall:** Geht der PC mitten in einem Update aus, räumt PCPeek beim nächsten Start auf und holt die alte Version zurück. War das Update schon fertig, bleibt die neue.
- **Noch eine Prüfung:** PCPeek prüft die entpackten Dateien direkt vor dem Austausch ein zweites Mal. Wurde etwas verändert, wird nichts ausgetauscht.

Beides wirkt ab dem nächsten Update nach dieser Version.

## 1.17.0 (2027-01-02)

### Neu
- **Update nach dem Spiel:** Läuft gerade ein Spiel, kannst du das Update mit „Nach dem Spiel“ verschieben. PCPeek speichert zuerst den Spielbericht und aktualisiert sich etwa 30 Sekunden nach dem Ende des Spiels.
- **Passende Fenster:** Rückfragen und Hinweise erscheinen jetzt im Design von PCPeek statt als graues Windows-Fenster.
- **Bleibt im Hintergrund:** War PCPeek beim Update nur neben der Uhr zu sehen, startet es danach auch wieder dort.

## 1.16.2 (2027-01-02)

### Neu
- **Updates erklärt:** Unter „Einstellungen > Info“ steht neben „Updates“ ein kleines Info-Symbol. Es zeigt Schritt für Schritt, wie ein Update abläuft und wie PCPeek es prüft.
- **Klareres Wort:** Statt „Unterschrift“ steht jetzt überall „Signatur“.

## 1.16.1 (2027-01-02)

### Neu
- **Glas-Look für alle Designs außer Schwarz:** Hinter dem Fenster ziehen sanfte Lichtwellen in deiner Akzentfarbe, und die Kacheln lassen sie leicht durchscheinen. Auch Systemstatus, Knöpfe, Eingabefelder und Tabellen sind jetzt aus Glas.
- **Warnungen auch:** Sie sind etwas weniger durchsichtig, damit du sie auf jedem Hintergrund gut lesen kannst.
- **Schneller nach Updates suchen:** Im Systemstatus steht jetzt die Versionsnummer, und ein Klick auf das Symbol daneben sucht nach Updates.
- **Du entscheidest:** Unter „Einstellungen > Aussehen“ gibt es „Bewegt“, „Ruhig“ und „Aus“. Mit „Aus“ sind alle Flächen wieder deckend.

## 1.15.0 (2027-01-02)

### Neu
- **Die besonderen Designs leben jetzt:** Lava glüht und sprüht Funken, bei Zuckerwatte ziehen Wolken vorbei, Neon fährt in den Sonnenuntergang, im Terminal fallen Zeichen, im Bauplan drehen sich Zahnräder, und dein eigenes Design bekommt weiche Lichter in deiner Akzentfarbe.
- **Passende Details:** Jedes dieser Designs hat eigene Knöpfe und ein kleines Symbol neben dem Logo.
- **Du entscheidest:** Unter „Einstellungen > Aussehen“ gibt es „Bewegt“, „Ruhig“ und „Aus“. Bewegt wird nur, während du PCPeek benutzt, und bei Benchmarks steht alles still.

## 1.14.2 (2027-01-02)

### Neu
- **Probleme sofort erkennen:** Ein Kasten ganz oben auf den Bereichsseiten zeigt jetzt, was nicht stimmt, wo und warum. Das gilt für auffällige Laufwerke, aktive Warnungen, ausgeschaltetes Resizable BAR und Arbeitsspeicher mit nur einem Kanal.
- **Laufwerke:** Die Kachel nennt das betroffene Laufwerk beim Namen. Ein Knopf führt direkt zu seinen SMART-Werten, und der auffällige Wert ist dort hervorgehoben.

## 1.14.1 (2027-01-02)

### Neu
- **Sechs neue Designs:** Basalt, Minze, Lavendel, Bauplan, Lava und Zuckerwatte.
- **Deutliche Warnung:** Passt die Signatur eines Updates nicht, warnt PCPeek jetzt in Rot und installiert nichts.

## 1.14.0 (2027-01-02)

### Neu
- **Aktualisieren per Knopf:** Ab dieser Version lädt PCPeek ein Update nach deinem Klick selbst, tauscht die Dateien aus und startet neu. Startet die neue Version nicht, kommt die alte automatisch zurück.
- **Digitale Signatur:** PCPeek installiert nur Updates mit gültiger Signatur. Alles andere wird abgelehnt.
- **Du entscheidest:** Unter Einstellungen > Info wählst du „Direkt aktualisieren“ oder „Selbst herunterladen“.

## 1.13.3 (2027-01-02)

### Neu
- **Gesamtleistung im Spielbericht:** Die Kachel „Leistung (W)“ zeigt oben rechts den Durchschnitt von Prozessor und Grafikkarte zusammen. Mit der Maus auf dem Graphen siehst du die Summe für jeden Moment. Das klappt auch bei älteren Berichten, in denen beide Werte gemessen wurden.

## 1.13.2 (2027-01-01)

### Geändert
- **Neues Logo:** Ein neugieriger Monitor schaut jetzt aus PCPeek heraus. Im Fenster übernimmt er die Akzentfarbe deines Designs.

## 1.13.1 (2027-01-01)

### Geändert
- **Aufzeichnung ist jetzt optional:** Der Menüpunkt ist am Anfang ausgeblendet, auch nach einem Update. Einschalten kannst du ihn unter Einstellungen > Allgemein. Deine bisherigen Aufzeichnungen bleiben erhalten.

## 1.13.0 (2027-01-01)

### Neu
- **Automatische Update-Prüfung:** PCPeek fragt nach dem Start bei GitHub nach, ob es eine neue Version gibt. Abschalten kannst du das unter Einstellungen > Info.
- **Hinweis im Fenster** mit „Herunterladen“ und „Später“, dazu eine Zeile im Systemstatus
- **Hinweis im Tray:** eine kurze Meldung pro neuer Version, dazu ein Eintrag im Rechtsklick-Menü
- Es werden keine Angaben zu deinem PC gesendet, und es wird nichts von selbst installiert.

## 1.12.0 (2027-01-01)

### Neu
- **Auf Updates prüfen:** Unter Einstellungen > Info siehst du mit einem Klick, ob es eine neue Version gibt. Gefragt wird nur, wenn du klickst.
- **Projekt auf GitHub** ist dort verlinkt

## 1.11.1 (2027-01-01)

### Geändert
- **Neuer Name:** Das Programm heißt jetzt PCPeek.

## 1.10.0 (2027-01-01)

### Neu
- **Graphen für jeden Thread:** Auf der Prozessor-Seite zeigt jeder Kern mit zwei Threads beide einzeln. Mit „Threads einzeln zeigen“ lässt sich das ausschalten.
- **Lizenzhinweise:** Die Hinweise zu den verwendeten Bausteinen liegen jetzt beim Programm.

## 1.9.1 (2027-01-01)

### Neu
- **Meldung beim Start:** Sobald ein Spiel erkannt ist, erscheint eine kleine Karte ohne Ton. Der Schalter gilt jetzt für Start und Ende.

## 1.9.0 (2027-01-01)

### Neu
- **Spielberichte:** Nach dem Spielen siehst du FPS, Temperaturen, Auslastung und Leistung mit Verlauf und was aufgefallen ist. Auf Wunsch erkennt das Programm Spiele von selbst.
- **Erweiterte Übersicht:** Ein Knopf führt von den Sensoren zur ausführlichen Seite und zurück.

### Verbessert
- **Aufgeräumte Tabellen:** Die Spalte „Art“ verschwindet, wo sie fast leer wäre.

## 1.8.0 (2027-01-01)

### Neu
- **Mehr Herstellerfarben:** Rund 80 Marken, darunter Grafikkarten, Mainboards, Arbeitsspeicher, Laufwerke und Fertig-PCs. Auch der Hersteller deiner Grafikkarte wird erkannt.
- **Rechtsklick in Tabellen:** Er bietet jetzt auch Favorit, HUD und Warnung an.

### Verbessert
- **Klarere Tabellen:** Die Symbole sind immer sichtbar und werden unten erklärt.

## 1.7.0 (2027-01-01)

### Neu
- **P- und E-Kerne:** Die Übersicht zeigt, wie viele Kerne von welcher Art dein Prozessor hat.
- **Neue Einstellungen:** Links die Bereiche, rechts eine Karte pro Thema. Jedes Design hat ein kleines Vorschaubild.
- **Mehr Auswahl:** Hell und Dunkel zusammen mit Windows, Startseite, Zeitraum der Graphen, Fenstergröße merken und immer im Vordergrund.
- **Sicherung:** Alle Einstellungen lassen sich in einer Datei sichern und wieder laden.

## 1.6.0 (2027-01-01)

### Neu
- **Herstellerfarben überall:** Auch Mainboard, Netzwerk und Arbeitsspeicher haben jetzt die Farbe ihrer Marke. Bei den Laufwerken hat jeder Name seine eigene.
- **Eigene Farben:** Mainboard und Netzwerk lassen sich auch selbst einfärben.

## 1.5.0 (2027-01-01)

### Neu
- **Seite für das Mainboard:** Temperaturen, Lüfter, Spannungen und BIOS-Version.
- **Seite für das Netzwerk:** Download und Upload mit Graph, Tempo, Adressen und Datenmenge.
- **PCIe:** Bei der Grafikkarte steht, welche Anbindung genutzt wird und was sie kann.

### Behoben
- **Richtiger Anschluss:** Beim Netzwerk stand manchmal ein interner Eintrag von Windows.

## 1.4.0 (2027-01-01)

### Neu
- **Neue Übersicht:** Vier große Kacheln für Prozessor, Grafikkarte, Arbeitsspeicher und Laufwerke, dazu zwei schmale für Mainboard und Netzwerk.
- **Vorschau:** Bleibt die Maus auf einer Kachel, erscheint die passende Seite daneben.

## 1.3.0 (2027-01-01)

### Neu
- **Neue Warnungen:** Jede Warnung ist eine eigene Karte. Im HUD wird die betroffene Zeile rot.
- **Favoriten für ganze Gruppen:** Ein Stern nimmt eine Gruppe oder ein ganzes Gerät auf.
- **Mehr Angaben:** Resizable BAR, Speicherkanäle, PCIe und der Zustand der Laufwerke.

## 1.2.0 (2027-01-01)

### Neu
- **Tabellen färben:** Zeilen und Spalten bekommen per Rechtsklick eine Farbe.
- **HUD sortieren:** Einträge lassen sich mit der Maus an die richtige Stelle ziehen.

## 1.1.0 (2027-01-01)

### Neu
- **Neue Benchmarks:** Der Prozessor berechnet ein 3D-Bild, die Grafikkarte fliegt durch eine 3D-Stadt. Beides siehst du live.
- **Stresstest:** Für Prozessor und Grafikkarte, mit fester Dauer oder bis du ihn beendest.

### Behoben
- **Kein Wackeln mehr:** Die Benchmark-Seite konnte in manchen Fenstergrößen zittern.

## 1.0.0 (2026-12-31)

### Die erste Version
- **Sensoren:** Alle Werte deines PCs mit Minimum, Durchschnitt, Maximum, Suche und Favoriten.
- **HUD:** Werte über dem Spiel, auf Wunsch mit FPS und Latenz und mit Schutz für OLED-Bildschirme.
- **Warnungen und Laufwerke:** Meldungen bei zu hohen Werten und die SMART-Werte deiner Laufwerke.
- **Benchmarks:** Messungen für Prozessor, Grafikkarte und jedes Laufwerk.
- **Aussehen:** 17 Designs, ein eigenes und ein Farbkreis, auf Deutsch und Englisch.
- **Im Hintergrund:** Start mit Windows und ein Symbol neben der Uhr.
