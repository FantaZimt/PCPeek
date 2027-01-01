Namespace Services
    ''' <summary>German names for SMART values, plus short explanations of the ones that matter.</summary>
    Public Module SmartNames
        Private ReadOnly German As New Dictionary(Of String, String) From {
            {"CriticalWarning", "Kritische Warnung"}, {"CompositeTemperature", "Temperatur"}, {"AvailableSpare", "Verfügbare Reserve"},
            {"AvailableSpareThreshold", "Mindestreserve"}, {"PercentageUsed", "Verbrauchte Lebensdauer"},
            {"HostDataRead", "Daten gelesen"}, {"HostDataWritten", "Daten geschrieben"}, {"HostReadCommands", "Lesebefehle"},
            {"HostWriteCommands", "Schreibbefehle"}, {"ControllerBusyTime", "Arbeitszeit des Controllers"}, {"PowerCycleCount", "Einschaltvorgänge"},
            {"PowerOnHours", "Betriebsstunden"}, {"UnsafeShutdownCount", "Unsichere Abschaltungen"},
            {"MediaAndDataIntegrityErrors", "Datenfehler"}, {"NumberOfErrorInformationLogEntries", "Einträge im Fehlerprotokoll"},
            {"WarningCompositeTemperatureTime", "Zeit über Warntemperatur"}, {"CriticalCompositeTemperatureTime", "Zeit über kritischer Temperatur"},
            {"TemperatureSensor1", "Temperatursensor 1"}, {"TemperatureSensor2", "Temperatursensor 2"}, {"TemperatureSensor3", "Temperatursensor 3"},
            {"TemperatureSensor4", "Temperatursensor 4"}, {"TemperatureSensor5", "Temperatursensor 5"}, {"TemperatureSensor6", "Temperatursensor 6"},
            {"TemperatureSensor7", "Temperatursensor 7"}, {"TemperatureSensor8", "Temperatursensor 8"},
            {"ThermalManagementTemperature1TransitionCount", "Leichte Drosselungen wegen Hitze"},
            {"ThermalManagementTemperature2TransitionCount", "Starke Drosselungen wegen Hitze"},
            {"TotalTimeThermalManagementTemperature1", "Zeit mit leichter Drosselung"}, {"TotalTimeThermalManagementTemperature2", "Zeit mit starker Drosselung"},
            {"Temperature", "Temperatur"}, {"AirflowTemperature", "Lufttemperatur"}, {"RemainingLife", "Verbleibende Lebensdauer"},
            {"ReadErrorRate", "Lesefehlerrate"}, {"ThroughputPerformance", "Durchsatzleistung"}, {"SpinUpTime", "Anlaufzeit"},
            {"StartStopCount", "Start-Stopp-Vorgänge"}, {"ReallocatedSectorsCount", "Wiederzugewiesene Sektoren"}, {"SeekErrorRate", "Suchfehlerrate"},
            {"SeekTimePerformance", "Suchleistung"}, {"SpinRetryCount", "Wiederholte Anlaufversuche"}, {"RecalibrationRetries", "Wiederholte Kalibrierungen"},
            {"EndToEndError", "Ende-zu-Ende-Fehler"}, {"CommandTimeout", "Zeitüberschreitungen bei Befehlen"},
            {"PendingSectorCount", "Schwebende Sektoren"}, {"UncorrectableSectorCount", "Nicht korrigierbare Sektoren"},
            {"UncorrectableErrors", "Nicht korrigierbare Fehler"}, {"OfflineUncorrectableErrors", "Nicht korrigierbare Fehler (Offline-Test)"},
            {"WriteErrorRate", "Schreibfehlerrate"}, {"SoftReadErrorRate", "Weiche Lesefehlerrate"}, {"CRCErrorCount", "Übertragungsfehler (CRC)"},
            {"SATAPhysicalErrorCount", "SATA-Verbindungsfehler"}, {"SATADownshiftCount", "SATA-Geschwindigkeit herabgesetzt"},
            {"ReallocationEventCount", "Neuzuweisungen"}, {"HighFlyWrites", "Schreibvorgänge mit zu hohem Kopf"}, {"GSenseErrorRate", "Erschütterungen"},
            {"PowerOffRetractCount", "Not-Parkvorgänge"}, {"LoadUnloadCycleCount", "Kopf-Parkvorgänge"}, {"HardwareECCRecovered", "Durch ECC korrigierte Fehler"},
            {"HeadFlyingHours", "Flugstunden der Köpfe"}, {"LoadedHours", "Stunden mit geladenen Köpfen"}, {"CurrentHeliumLevel", "Heliumfüllung"},
            {"FreeFallProtection", "Fallschutz-Auslösungen"}, {"TotalEraseCount", "Löschvorgänge gesamt"}, {"MaximumEraseCount", "Löschvorgänge maximal"},
            {"MinimumEraseCount", "Löschvorgänge minimal"}, {"AverageEraseCount", "Löschvorgänge im Schnitt"},
            {"BadBlockCount", "Defekte Blöcke"}, {"RuntimeBadBlock", "Im Betrieb entstandene defekte Blöcke"}, {"GrownBadBlocks", "Neu entstandene defekte Blöcke"},
            {"RetiredBlockCount", "Ausgemusterte Blöcke"}, {"AvailableReservedSpace", "Verfügbare Reserve"}, {"ReserveBlockCount", "Reserveblöcke"},
            {"UsedReservedBlockCount", "Verbrauchte Reserveblöcke"}, {"UnusedReservedBlockCount", "Freie Reserveblöcke"},
            {"SpareBlocksAvailable", "Verfügbare Reserveblöcke"}, {"RemainingSpareBlocks", "Verbleibende Reserveblöcke"},
            {"ProgramFailCount", "Fehlgeschlagene Schreibvorgänge"}, {"EraseFailCount", "Fehlgeschlagene Löschvorgänge"},
            {"UnexpectedPowerLoss", "Unerwartete Stromausfälle"}, {"WearLevelingCount", "Abnutzungsausgleich"}, {"WearRangeDelta", "Unterschied der Abnutzung"},
            {"NandDataWritten", "In den Flash geschrieben"}, {"NandDataRead", "Aus dem Flash gelesen"}, {"NandReadRetryCount", "Wiederholte Lesevorgänge im Flash"},
            {"MediaWearoutIndicator", "Abnutzungsanzeige"}, {"LifetimeUsed", "Verbrauchte Lebensdauer"}, {"ThermalThrottleStatus", "Drosselung wegen Hitze"},
            {"ThrottleStatistics", "Drosselungen"}, {"PowerLossProtectionFailure", "Fehler im Stromausfallschutz"}, {"ECCErrorRate", "ECC-Fehlerrate"},
            {"SoftECCCorrection", "ECC-Korrekturen"}, {"ErrorCorrectionCount", "Fehlerkorrekturen"}, {"AveragePECycles", "Schreib-Lösch-Zyklen im Schnitt"},
            {"MaximumPECycles", "Schreib-Lösch-Zyklen maximal"}, {"MinimumPECycles", "Schreib-Lösch-Zyklen minimal"},
            {"SLCAverageEraseCount", "Löschvorgänge im Schnitt (SLC)"}, {"SLCMaximumEraseCount", "Löschvorgänge maximal (SLC)"},
            {"SLCMinimumEraseCount", "Löschvorgänge minimal (SLC)"}, {"SLCTotalEraseCount", "Löschvorgänge gesamt (SLC)"},
            {"UserCapacity", "Nutzbare Kapazität"}, {"DeviceCapacity", "Gesamtkapazität"}, {"Reserved", "Reserviert"},
            {"VendorUnique", "Herstellerspezifisch"}, {"VendorSpecific", "Herstellerspezifisch"}, {"Unknown", "Unbekannt"}
        }

        Private ReadOnly Hints As New Dictionary(Of String, (English As String, German As String)) From {
            {"CriticalWarning", ("The drive itself reports a serious problem.", "Das Laufwerk meldet selbst ein ernstes Problem.")},
            {"AvailableSpare", ("Spare memory cells that can replace worn ones.", "Ersatz-Speicherzellen, die verschlissene ersetzen können.")},
            {"PercentageUsed", ("Estimate of the manufacturer. Drives can keep working beyond 100 %.", "Schätzung des Herstellers. Laufwerke können auch über 100 % weiterlaufen.")},
            {"MediaAndDataIntegrityErrors", ("Data that could not be read correctly. Should be 0.", "Daten, die sich nicht korrekt lesen ließen. Sollte 0 sein.")},
            {"NumberOfErrorInformationLogEntries", ("Often harmless, for example rejected commands.", "Oft harmlos, zum Beispiel abgelehnte Befehle.")},
            {"UnsafeShutdownCount", ("Power was lost without a proper shutdown.", "Der Strom war weg, ohne dass sauber heruntergefahren wurde.")},
            {"ReallocatedSectorsCount", ("Damaged areas that were replaced by spare ones. Should be 0.", "Beschädigte Stellen, die durch Reserve ersetzt wurden. Sollte 0 sein.")},
            {"PendingSectorCount", ("Areas that are hard to read and may be replaced. Should be 0.", "Schlecht lesbare Stellen, die eventuell ersetzt werden. Sollte 0 sein.")},
            {"UncorrectableSectorCount", ("Areas that could not be read at all. Should be 0.", "Stellen, die gar nicht lesbar waren. Sollte 0 sein.")},
            {"CRCErrorCount", ("Usually caused by the cable, not by the drive.", "Liegt meist am Kabel, nicht am Laufwerk.")},
            {"ReadErrorRate", ("High raw values are normal for some manufacturers, such as Seagate.", "Hohe Rohwerte sind bei manchen Herstellern normal, etwa bei Seagate.")},
            {"SeekErrorRate", ("High raw values are normal for some manufacturers, such as Seagate.", "Hohe Rohwerte sind bei manchen Herstellern normal, etwa bei Seagate.")}
        }

        ''' <param name="type">Name of the SMART type in the drive library.</param>
        ''' <param name="englishName">Name used by the manufacturer.</param>
        Public Function Display(type As String, englishName As String) As String
            Dim translated As String = Nothing
            If Strings.IsGerman AndAlso German.TryGetValue(type, translated) Then
                ' "Unknown" and similar say less than the original name.
                If type <> "Unknown" OrElse String.IsNullOrWhiteSpace(englishName) Then Return translated
            End If
            Return If(String.IsNullOrWhiteSpace(englishName), type, englishName)
        End Function

        Public Function Hint(type As String) As String
            Dim text As (English As String, German As String) = Nothing
            If Not Hints.TryGetValue(type, text) Then Return ""
            Return If(Strings.IsGerman, text.German, text.English)
        End Function
    End Module
End Namespace
