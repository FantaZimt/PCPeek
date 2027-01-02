Namespace Models
    ''' <summary>Turns raw sensor values into text with the matching unit.</summary>
    Public Module SensorFormat
        Public Const Missing As String = "—"

        Public Function Format(kind As ReadingKind, value As Single?) As String
            If Not value.HasValue Then Return Missing
            Dim v = value.Value

            Select Case kind
                Case ReadingKind.Voltage : Return v.ToString("N3") & " V"
                Case ReadingKind.Current : Return v.ToString("N2") & " A"
                Case ReadingKind.Power : Return v.ToString("N1") & " W"
                Case ReadingKind.Clock : Return v.ToString("N0") & " MHz"
                Case ReadingKind.Temperature : Return v.ToString("N1") & " °C"
                Case ReadingKind.Load, ReadingKind.Control, ReadingKind.Level, ReadingKind.Humidity
                    Return v.ToString("N1") & " %"
                Case ReadingKind.Frequency : Return v.ToString("N0") & " Hz"
                Case ReadingKind.Fan : Return v.ToString("N0") & " RPM"
                Case ReadingKind.Flow : Return v.ToString("N1") & " L/h"
                Case ReadingKind.Data : Return v.ToString("N1") & " GB"
                Case ReadingKind.SmallData : Return v.ToString("N0") & " MB"
                Case ReadingKind.Throughput : Return FormatThroughput(v)
                Case ReadingKind.TimeSpan : Return FormatDuration(v)
                Case ReadingKind.Timing : Return v.ToString("N2") & " ns"
                Case ReadingKind.Energy : Return v.ToString("N0") & " mWh"
                Case ReadingKind.Noise : Return v.ToString("N0") & " dBA"
                Case ReadingKind.Conductivity : Return v.ToString("N1") & " µS/cm"
                Case ReadingKind.Fps : Return v.ToString("N0") & " FPS"
                Case ReadingKind.Latency : Return v.ToString("N1") & " ms"
                Case ReadingKind.Sync : Return Services.Strings.T("Sync." & CType(CInt(v), SyncState).ToString())
                Case Else : Return v.ToString("#,##0.###")
            End Select
        End Function

        ''' <summary>Unit of the raw value, used for the main numbers and in recordings.</summary>
        Public Function Unit(kind As ReadingKind) As String
            Select Case kind
                Case ReadingKind.Voltage : Return "V"
                Case ReadingKind.Current : Return "A"
                Case ReadingKind.Power : Return "W"
                Case ReadingKind.Clock : Return "MHz"
                Case ReadingKind.Temperature : Return "°C"
                Case ReadingKind.Load, ReadingKind.Control, ReadingKind.Level, ReadingKind.Humidity : Return "%"
                Case ReadingKind.Frequency : Return "Hz"
                Case ReadingKind.Fan : Return "RPM"
                Case ReadingKind.Flow : Return "L/h"
                Case ReadingKind.Data : Return "GB"
                Case ReadingKind.SmallData : Return "MB"
                Case ReadingKind.Throughput : Return "B/s"
                Case ReadingKind.TimeSpan : Return "s"
                Case ReadingKind.Timing : Return "ns"
                Case ReadingKind.Energy : Return "mWh"
                Case ReadingKind.Noise : Return "dBA"
                Case ReadingKind.Conductivity : Return "µS/cm"
                Case ReadingKind.Fps : Return "FPS"
                Case ReadingKind.Latency : Return "ms"
                Case Else : Return "-"
            End Select
        End Function

        Private Function FormatThroughput(bytesPerSecond As Single) As String
            Dim units = {"B/s", "KB/s", "MB/s", "GB/s"}
            Dim amount = CDbl(bytesPerSecond)
            Dim index = 0
            While amount >= 1024 AndAlso index < units.Length - 1
                amount /= 1024
                index += 1
            End While
            Return amount.ToString(If(index = 0, "N0", "N1")) & " " & units(index)
        End Function

        Private Function FormatDuration(seconds As Single) As String
            If seconds < 0 OrElse seconds > 1.0E+9F Then Return Missing
            Dim span = TimeSpan.FromSeconds(seconds)
            Return $"{CInt(Math.Floor(span.TotalHours))}:{span:mm\:ss} h"
        End Function
    End Module
End Namespace
