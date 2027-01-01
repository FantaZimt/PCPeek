Imports System.Text.RegularExpressions

Namespace Services
    ''' <summary>
    ''' German names for sensors. LibreHardwareMonitor only knows English ones, so known phrases are replaced.
    ''' Abbreviations such as "Vcore" or "tRFC" are the same in German and stay as they are.
    ''' </summary>
    Public Module SensorNames
        Private ReadOnly Phrases As New Dictionary(Of String, String) From {
            {"Total Memory", "Arbeitsspeicher"}, {"Virtual Memory", "Virtueller Speicher"},
            {"CPU Package", "CPU gesamt"}, {"CPU Total", "CPU gesamt"}, {"CPU Core Max", "Höchster CPU-Kern"},
            {"CPU Cores", "CPU-Kerne"}, {"CPU Core", "CPU-Kern"}, {"CPU Graphics", "CPU-Grafik"}, {"CPU Memory", "CPU-Speicher"},
            {"CPU Platform", "CPU-Plattform"}, {"CPU Socket", "CPU-Sockel"}, {"CPU Termination", "CPU-Terminierung"},
            {"CPU System Agent", "CPU-Systemagent"}, {"CPU Input Auxiliary", "CPU-Eingang (Hilfsspannung)"},
            {"CPU VDDIO Memory", "CPU VDDIO Speicher"}, {"CPU Calibrated", "CPU (kalibriert)"}, {"CPU (Weighted)", "CPU (gewichtet)"},
            {"Integrated Memory Controller", "Integrierter Speichercontroller"}, {"Package", "Gesamt"},
            {"P-Core", "P-Kern"}, {"E-Core", "E-Kern"}, {"Core Max", "Höchster Kern"}, {"Core Average", "Kerne (Durchschnitt)"},
            {"Cores (Average Effective)", "Kerne (Durchschnitt, effektiv)"}, {"Cores (Average)", "Kerne (Durchschnitt)"},
            {"CCDs Average", "CCDs (Durchschnitt)"}, {"CCDs Max", "CCDs (Maximum)"},
            {"Core", "Kern"}, {"Cores", "Kerne"}, {"Effective", "effektiv"}, {"Distance to TjMax", "Abstand zu TjMax"},
            {"Bus Speed", "Bustakt"}, {"Phase Locked Loop", "Phasenregelschleife"},
            {"GPU Core Voltage", "GPU-Kernspannung"}, {"GPU Core", "GPU-Kern"},
            {"GPU Memory Controller", "GPU-Speichercontroller"}, {"GPU Memory Junction", "GPU-Speicher (Hotspot)"},
            {"GPU Memory Used", "GPU-Speicher belegt"}, {"GPU Memory Free", "GPU-Speicher frei"}, {"GPU Memory Total", "GPU-Speicher gesamt"},
            {"GPU Memory Read", "GPU-Speicher lesen"}, {"GPU Memory Write", "GPU-Speicher schreiben"}, {"GPU Memory", "GPU-Speicher"},
            {"GPU Hot Spot", "GPU-Hotspot"}, {"GPU Package", "GPU gesamt"}, {"GPU Total", "GPU gesamt"},
            {"GPU Power Supply", "GPU-Stromversorgung"}, {"GPU Board Power", "GPU-Platine Leistung"}, {"GPU Board", "GPU-Platine"},
            {"GPU Power", "GPU-Leistung"}, {"GPU Video Engine", "GPU-Videoeinheit"}, {"GPU Video", "GPU-Video"}, {"GPU Bus", "GPU-Bus"},
            {"GPU Fan", "GPU-Lüfter"}, {"GPU Shader", "GPU-Shader"}, {"GPU Media", "GPU-Medien"}, {"GPU Liquid", "GPU-Kühlflüssigkeit"},
            {"GPU Render/Compute", "GPU Rendern/Berechnen"}, {"GPU PCIe Rx", "GPU PCIe Empfang"}, {"GPU PCIe Tx", "GPU PCIe Senden"},
            {"GPU Visual Computing Board", "GPU-Rechenplatine"}, {"GPU Visual Computing Inlet", "GPU-Rechenplatine Lufteinlass"},
            {"GPU Visual Computing Outlet", "GPU-Rechenplatine Luftauslass"}, {"Fullscreen FPS", "Vollbild-FPS"},
            {"D3D Dedicated Memory Used", "D3D Eigener Speicher belegt"}, {"D3D Dedicated Memory Free", "D3D Eigener Speicher frei"},
            {"D3D Dedicated Memory Total", "D3D Eigener Speicher gesamt"}, {"D3D Shared Memory Used", "D3D Gemeinsamer Speicher belegt"},
            {"D3D Shared Memory Free", "D3D Gemeinsamer Speicher frei"}, {"D3D Shared Memory Total", "D3D Gemeinsamer Speicher gesamt"},
            {"Video Decode", "Videodekodierung"}, {"Video Encode", "Videokodierung"}, {"Video Processing", "Videoverarbeitung"},
            {"Compute", "Berechnung"}, {"Copy", "Kopieren"}, {"Overlay", "Overlay"}, {"Security", "Sicherheit"}, {"Other", "Sonstige"},
            {"Memory Used", "Speicher belegt"}, {"Memory Available", "Speicher verfügbar"}, {"Memory", "Speicher"},
            {"Composite Temperature", "Gesamttemperatur"}, {"Warning Temperature", "Warntemperatur"}, {"Critical Temperature", "Kritische Temperatur"},
            {"Temperature Sensor Resolution", "Auflösung des Temperatursensors"}, {"Temperature Sensor", "Temperatursensor"},
            {"Thermal Sensor Low Limit", "Temperatursensor untere Grenze"}, {"Thermal Sensor High Limit", "Temperatursensor obere Grenze"},
            {"Thermal Sensor Critical Low Limit", "Temperatursensor kritische untere Grenze"},
            {"Thermal Sensor Critical High Limit", "Temperatursensor kritische obere Grenze"},
            {"Thermal Sensor Critical Limit", "Temperatursensor kritische Grenze"},
            {"Used Space", "Belegter Speicherplatz"}, {"Free Space", "Freier Speicherplatz"}, {"Total Space", "Speicherplatz gesamt"},
            {"Read Activity", "Leseaktivität"}, {"Write Activity", "Schreibaktivität"}, {"Total Activity", "Aktivität gesamt"},
            {"Read Rate", "Leserate"}, {"Write Rate", "Schreibrate"}, {"Data Read", "Daten gelesen"}, {"Data Written", "Daten geschrieben"},
            {"Life", "Restlebensdauer"}, {"Power On Count", "Einschaltvorgänge"}, {"Power On Hours", "Betriebsstunden"},
            {"Data Uploaded", "Hochgeladen"}, {"Data Downloaded", "Heruntergeladen"}, {"Upload Speed", "Upload-Rate"},
            {"Download Speed", "Download-Rate"}, {"Network Utilization", "Netzwerkauslastung"},
            {"Fan Control", "Lüftersteuerung"}, {"Fans Control", "Lüftersteuerung"}, {"Pump Control", "Pumpensteuerung"}, {"Control", "Steuerung"},
            {"CPU Optional Fan", "Zusätzlicher CPU-Lüfter"}, {"CPU Optional fan", "Zusätzlicher CPU-Lüfter"},
            {"CPU Fan Control", "CPU-Lüftersteuerung"}, {"CPU Fan PWM Control", "CPU-Lüftersteuerung (PWM)"}, {"CPU Fan DC Control", "CPU-Lüftersteuerung (DC)"},
            {"CPU Pump Fan", "CPU-Pumpenlüfter"}, {"CPU Pump", "CPU-Pumpe"}, {"CPU Fan", "CPU-Lüfter"},
            {"System Fan", "Systemlüfter"}, {"Chassis Fan", "Gehäuselüfter"}, {"Chassis FAN", "Gehäuselüfter"}, {"Chassis", "Gehäuse"},
            {"Auxiliary Fan", "Zusatzlüfter"}, {"Auxiliary Index", "Zusatzsensor"}, {"Auxiliary", "Zusatzsensor"},
            {"Power Fan", "Netzteillüfter"}, {"Pump Fan", "Pumpenlüfter"}, {"Radiator Fan", "Radiatorlüfter"}, {"External Fan", "Externer Lüfter"},
            {"Chipset Fan", "Chipsatzlüfter"}, {"PCH Fan", "PCH-Lüfter"}, {"MOS Fan", "MOS-Lüfter"}, {"GRID Fan", "GRID-Lüfter"},
            {"High Amp Fan", "Hochstromlüfter"}, {"Extra Flow Fan", "Extra-Flow-Lüfter"}, {"Fan Channel", "Lüfterkanal"},
            {"Fan Voltage", "Lüfterspannung"}, {"Fan Power", "Lüfterleistung"}, {"Fan", "Lüfter"}, {"Fans", "Lüfter"},
            {"AIO Pump Control", "AIO-Pumpensteuerung"}, {"AIO Pump", "AIO-Pumpe"}, {"Water Pump", "Wasserpumpe"},
            {"Pump Voltage", "Pumpenspannung"}, {"Pump Power", "Pumpenleistung"}, {"Pump Frequency", "Pumpenfrequenz"},
            {"Pump MaxFrequency", "Maximale Pumpenfrequenz"}, {"Pump", "Pumpe"}, {"Flow", "Durchfluss"}, {"Flowmeter", "Durchflussmesser"},
            {"Water Temperature", "Wassertemperatur"}, {"Water Quality", "Wasserqualität"}, {"Internal Water", "Internes Wasser"},
            {"Liquid Temperature", "Kühlmitteltemperatur"}, {"Liquid", "Kühlflüssigkeit"}, {"Coolant", "Kühlmittel"}, {"Alarm", "Alarm"},
            {"Conductivity", "Leitfähigkeit"}, {"Pressure", "Druck"}, {"Dissipated Power", "Abgeführte Leistung"}, {"Noise", "Lautstärke"},
            {"External Temperature", "Externe Temperatur"}, {"Inlet Temperature", "Einlasstemperatur"}, {"Unknown Temperature", "Unbekannte Temperatur"},
            {"Onboard Temperature", "Platinentemperatur"}, {"External Sensor", "Externer Sensor"}, {"External", "Extern"},
            {"Analog Sensor", "Analoger Sensor"}, {"Digital Sensor", "Digitaler Sensor"}, {"Thermistor Sensor", "Thermistor"},
            {"Motherboard", "Mainboard"}, {"Chipset Standby", "Chipsatz Standby"}, {"Chipset Core", "Chipsatzkern"}, {"Chipset", "Chipsatz"},
            {"PCH Core", "PCH-Kern"}, {"CMOS Battery", "CMOS-Batterie"}, {"Battery Temperature", "Akkutemperatur"}, {"Battery", "Akku"}, {"Disk", "Laufwerk"},
            {"DIMM Termination", "DIMM-Terminierung"}, {"DIMM Write", "DIMM schreiben"},
            {"Charge Level", "Ladestand"}, {"Degradation Level", "Verschleiß"}, {"Designed Capacity", "Ursprüngliche Kapazität"},
            {"Fully-Charged Capacity", "Kapazität bei voller Ladung"}, {"Remaining Capacity", "Verbleibende Kapazität"},
            {"Remaining Time (Estimated)", "Verbleibende Zeit (geschätzt)"}, {"Capacity", "Kapazität"},
            {"Charge/Discharge Current", "Lade-/Entladestrom"}, {"Charge/Discharge Rate", "Lade-/Entladeleistung"},
            {"Charge Current", "Ladestrom"}, {"Discharge Current", "Entladestrom"}, {"Charge Rate", "Ladeleistung"}, {"Discharge Rate", "Entladeleistung"},
            {"Total Power", "Gesamtleistung"}, {"Total Output", "Gesamtausgabe"}, {"Total Current", "Gesamtstrom"},
            {"Input", "Eingang"}, {"Connector", "Anschluss"}, {"Peripheral", "Peripherie"}, {"Always-on", "immer an"},
            {"Temperature", "Temperatur"}, {"Voltage", "Spannung"}, {"Power", "Leistung"}, {"Current", "Strom"}, {"Frequency", "Frequenz"},
            {"Graphics", "Grafik"}, {"Virtual", "Virtuell"}, {"Unknown", "Unbekannt"}, {"Reserved", "Reserviert"}, {"Unused", "Unbenutzt"}, {"unused", "Unbenutzt"},
            {"Write Recovery Time", "Schreib-Erholzeit"}, {"Row Precharge Delay Time", "Zeilen-Vorladezeit"},
            {"RAS to CAS Delay Time", "RAS-zu-CAS-Verzögerung"}, {"Active to Active/Refresh Delay Time", "Aktiv bis Aktiv/Auffrischung"},
            {"Active to Precharge Delay Time", "Aktiv bis Vorladen"}, {"Minimum Cycle Time", "Minimale Zykluszeit"}, {"Maximum Cycle Time", "Maximale Zykluszeit"},
            {"CAS Latency Time", "CAS-Latenz"}, {"Write to Read Time", "Schreiben bis Lesen"}, {"Activate to Activate Delay Time", "Aktivieren bis Aktivieren"},
            {"Same Bank Refresh Recovery Time", "Auffrisch-Erholzeit, gleiche Bank"}, {"Fine Granularity Refresh Recovery Time", "Feine Auffrisch-Erholzeit"},
            {"Normal Refresh Recovery Time", "Normale Auffrisch-Erholzeit"}, {"Refresh Recovery Delay Time", "Auffrisch-Erholzeit"},
            {"Four Activate Window Time", "Zeitfenster für vier Aktivierungen"}, {"CAS to CAS Delay Time", "CAS-zu-CAS-Verzögerung"}
        }

        ' Longer phrases first, so "GPU Memory Used" wins over "Memory". Only whole words count, and "Intel Core" is a brand.
        Private ReadOnly Pattern As New Regex(
            "(?<![A-Za-z])(?<!Intel )(?:" & String.Join("|", Phrases.Keys.OrderByDescending(Function(phrase) phrase.Length).Select(AddressOf Regex.Escape)) & ")(?![A-Za-z])",
            RegexOptions.CultureInvariant)

        Private ReadOnly Cache As New Dictionary(Of String, String)()

        ''' <summary>Name in the current language of the app.</summary>
        Public Function Display(name As String) As String
            If Not Strings.IsGerman Then Return name
            Dim translated As String = Nothing
            If Not Cache.TryGetValue(name, translated) Then
                translated = Pattern.Replace(name, Function(match) Phrases(match.Value))
                Cache.Add(name, translated)
            End If
            Return translated
        End Function
    End Module
End Namespace
