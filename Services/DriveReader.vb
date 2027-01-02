Imports DiskInfoToolkit
Imports DiskInfoToolkit.Enums.Interop
Imports DiskInfoToolkit.Interop.Enums
Imports PCPeek.Models

Namespace Services
    ''' <summary>Turns the SMART data of a drive into readable values and judges its health.</summary>
    Public Module DriveReader
        Private Const KelvinOffset As Integer = 273
        ' NVMe counts data in units of 1000 blocks of 512 bytes.
        Private Const NvmeDataUnit As Double = 512000
        ' From here on the library asks for caution.
        Private Const LowLife As Integer = 10

        Public Function Read(id As String, drive As Storage) As DriveReport
            Dim smart = drive.Smart
            Dim report As New DriveReport() With {
                .Id = id, .Name = drive.Model, .Firmware = If(drive.FirmwareRev, drive.Firmware), .SizeBytes = drive.TotalSize, .IsNvme = drive.IsNVMe,
                .Type = If(drive.IsNVMe, "NVMe SSD", If(drive.IsSSD, "SATA SSD", "HDD")),
                .LifePercent = smart.Life, .Temperature = If(smart.Temperature > 0, smart.Temperature, Nothing),
                .PowerOnHours = Math.Max(smart.MeasuredPowerOnHours, smart.DetectedPowerOnHours), .PowerOnCount = smart.PowerOnCount,
                .ReadGigabytes = smart.HostReads, .WrittenGigabytes = smart.HostWrites
            }

            Dim entries = smart.SmartAttributes.Where(Function(entry) entry?.Info IsNot Nothing AndAlso entry.Attribute.RawValue IsNot Nothing).ToList()
            Dim minimumSpare = entries.FirstOrDefault(Function(entry) entry.Info.Type = SmartAttributeType.AvailableSpareThreshold)
            Dim spare = If(minimumSpare Is Nothing, 0UL, minimumSpare.Attribute.RawValueULong)
            Dim suspects As New List(Of DriveAttribute)()
            For Each entry In entries
                Dim raw = entry.Attribute.RawValueULong
                Dim isUnusedSensor = entry.Info.Type >= SmartAttributeType.TemperatureSensor1 AndAlso
                                     entry.Info.Type <= SmartAttributeType.TemperatureSensor8 AndAlso raw = 0
                If isUnusedSensor Then Continue For

                Dim type = entry.Info.Type.ToString()
                Dim attribute As New DriveAttribute() With {
                    .Code = entry.Info.ID.ToString("X2"),
                    .Name = SmartNames.Display(type, entry.Info.Name),
                    .Hint = SmartNames.Hint(type),
                    .RawText = FormatRaw(entry.Info.Type, raw, drive.IsNVMe),
                    .Current = If(drive.IsNVMe, "", entry.Attribute.CurrentValue.ToString()),
                    .Worst = If(drive.IsNVMe, "", entry.Attribute.WorstValue.ToString()),
                    .Threshold = If(drive.IsNVMe, "", entry.Attribute.Threshold.ToString()),
                    .State = Judge(entry, raw, drive, spare)
                }
                report.Attributes.Add(attribute)
                If IsSuspect(entry, raw, drive, spare) Then suspects.Add(attribute)
            Next
            report.Health = JudgeDrive(smart.DiskStatus, report.Attributes)
            Explain(report, suspects)
            Return report
        End Function

        ' The library reports the overall state, but overlooks damaged sectors of hard disks.
        ' So the worst single value counts if it is worse than that.
        Private Function JudgeDrive(status As DiskStatus, attributes As List(Of DriveAttribute)) As DriveHealth
            Dim overall = DriveHealth.Unknown
            If status = DiskStatus.Good Then overall = DriveHealth.Good
            If status = DiskStatus.Caution Then overall = DriveHealth.Caution
            If status = DiskStatus.Bad Then overall = DriveHealth.Bad
            If attributes.Count = 0 Then Return overall
            Dim worst = attributes.Max(Function(attribute) attribute.State)
            Return If(worst > overall AndAlso worst > DriveHealth.Good, worst, overall)
        End Function

        Private Function Judge(entry As SmartAttribute, raw As ULong, drive As Storage, minimumSpare As ULong) As DriveHealth
            If drive.IsNVMe Then
                Select Case entry.Info.Type
                    Case SmartAttributeType.CriticalWarning
                        Return If(raw > 0, DriveHealth.Bad, DriveHealth.Good)
                    Case SmartAttributeType.AvailableSpare
                        If minimumSpare = 0 OrElse minimumSpare > 100 Then Return DriveHealth.Unknown
                        Return If(raw < minimumSpare, DriveHealth.Bad, DriveHealth.Good)
                    Case SmartAttributeType.MediaAndDataIntegrityErrors
                        Return If(raw > 0, DriveHealth.Caution, DriveHealth.Good)
                    Case Else
                        Return DriveHealth.Unknown
                End Select
            End If

            Dim type = entry.Info.Type
            If Not drive.IsSSD AndAlso (type = SmartAttributeType.ReallocatedSectorsCount OrElse type = SmartAttributeType.PendingSectorCount OrElse
                                        type = SmartAttributeType.UncorrectableSectorCount) Then
                ' All bits set means "not supported".
                If (raw And &HFFFFFFFFUL) = &HFFFFFFFFUL Then Return DriveHealth.Unknown
                Return If(raw > 0, DriveHealth.Caution, DriveHealth.Good)
            End If
            Return DriveHealth.Unknown
        End Function

        ''' <summary>Values that do not decide anything alone, but explain why the library is not satisfied with the drive.</summary>
        Private Function IsSuspect(entry As SmartAttribute, raw As ULong, drive As Storage, minimumSpare As ULong) As Boolean
            Select Case entry.Info.Type
                Case SmartAttributeType.PercentageUsed
                    Return drive.IsNVMe AndAlso raw >= 100 - LowLife
                Case SmartAttributeType.AvailableSpare
                    Return drive.IsNVMe AndAlso raw <= minimumSpare
            End Select
            Return Not drive.IsNVMe AndAlso entry.Attribute.Threshold > 0 AndAlso entry.Attribute.CurrentValue < entry.Attribute.Threshold
        End Function

        ''' <summary>Names the values behind the verdict and marks them, so nobody has to search for them.</summary>
        Public Sub Explain(report As DriveReport, suspects As IEnumerable(Of DriveAttribute))
            If Not report.HasProblem Then Return
            For Each attribute In suspects.Where(Function(entry) Not entry.HasProblem)
                attribute.State = report.Health
            Next
            For Each attribute In report.Attributes.Where(Function(entry) entry.HasProblem)
                report.Problems.Add(($"{attribute.Name}: {attribute.RawText}", attribute.Hint))
            Next
            If report.Problems.Count > 0 Then Return
            If report.LifePercent.HasValue AndAlso report.LifePercent.Value <= LowLife Then
                report.Problems.Add(($"{Strings.T("Smart.Life")}: {report.LifePercent} %", ""))
            Else
                report.Problems.Add((Strings.T("Drive.NoReason"), ""))
            End If
        End Sub

        Private Function FormatRaw(type As SmartAttributeType, raw As ULong, isNvme As Boolean) As String
            Select Case type
                Case SmartAttributeType.PowerOnHours
                    ' Some SATA drives keep minutes or other details in the upper bytes.
                    Return FormatHours(If(isNvme, raw, raw And &HFFFFFFUL))
                Case SmartAttributeType.Temperature, SmartAttributeType.AirflowTemperature
                    ' The lowest byte is the current temperature, the others hold minimum and maximum.
                    Return $"{raw And &HFFUL} °C"
            End Select
            If Not isNvme Then Return raw.ToString("N0")

            Select Case type
                Case SmartAttributeType.CompositeTemperature
                    Return FormatKelvin(raw)
                Case SmartAttributeType.TemperatureSensor1 To SmartAttributeType.TemperatureSensor8
                    Return FormatKelvin(raw)
                Case SmartAttributeType.AvailableSpare, SmartAttributeType.AvailableSpareThreshold, SmartAttributeType.PercentageUsed
                    Return $"{raw} %"
                Case SmartAttributeType.HostDataRead, SmartAttributeType.HostDataWritten
                    Return FormatBytes(raw * NvmeDataUnit)
                Case SmartAttributeType.ControllerBusyTime, SmartAttributeType.WarningCompositeTemperatureTime, SmartAttributeType.CriticalCompositeTemperatureTime
                    Return $"{raw:N0} min"
                Case SmartAttributeType.TotalTimeThermalManagementTemperature1, SmartAttributeType.TotalTimeThermalManagementTemperature2
                    Return $"{raw:N0} s"
                Case Else
                    Return raw.ToString("N0")
            End Select
        End Function

        Private Function FormatKelvin(raw As ULong) As String
            Return If(raw = 0, SensorFormat.Missing, $"{CLng(raw) - KelvinOffset} °C")
        End Function

        Public Function FormatHours(hours As ULong) As String
            Return Strings.T("Smart.Hours", hours.ToString("N0"), (hours / 24).ToString("N0"))
        End Function

        ''' <summary>Decimal units, as printed on the packaging of a drive.</summary>
        Public Function FormatBytes(bytes As Double) As String
            Dim units = {"B", "KB", "MB", "GB", "TB", "PB"}
            Dim index = 0
            While bytes >= 1000 AndAlso index < units.Length - 1
                bytes /= 1000
                index += 1
            End While
            Return $"{bytes.ToString(If(index < 3, "N0", "N1"))} {units(index)}"
        End Function
    End Module
End Namespace
