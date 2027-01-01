Imports PCPeek.Models

Namespace Services
    ''' <summary>Puts a report into words. Only says what was really measured.</summary>
    Public Module GameVerdict
        ' Shorter moments happen in every game and mean nothing.
        Private Const NoticeableShare As Double = 0.01
        Private Const FullGraphics As Single = 93
        Private Const IdleGraphics As Single = 75
        Private Const FullMemory As Single = 92
        Private Const FullGraphicsMemory As Single = 97

        Public Function Judge(report As GameReport) As List(Of (Tone As ChipTone, Text As String))
            Dim lines As New List(Of (Tone As ChipTone, Text As String))()
            AddHeat(lines, report.GraphicsHeatShare, "Graphics")
            AddHeat(lines, report.ProcessorHeatShare, "Processor")

            Dim memory = report.Find("ram.load")
            If memory IsNot Nothing AndAlso memory.Highest >= FullMemory Then lines.Add((ChipTone.Attention, Strings.T("Report.MemoryFull", memory.Highest.ToString("N0"))))
            Dim graphicsMemory = report.Find("gpu.memory")
            If graphicsMemory IsNot Nothing AndAlso graphicsMemory.Highest >= FullGraphicsMemory Then lines.Add((ChipTone.Attention, Strings.T("Report.GraphicsMemoryFull", graphicsMemory.Highest.ToString("N0"))))

            Dim load = report.Find("gpu.load")
            If load IsNot Nothing AndAlso load.Average >= FullGraphics Then
                lines.Add((ChipTone.Neutral, Strings.T("Report.GraphicsFull", load.Average.ToString("N0"))))
            ElseIf load IsNot Nothing AndAlso load.Average < IdleGraphics Then
                lines.Add((ChipTone.Neutral, Strings.T("Report.GraphicsIdle", load.Average.ToString("N0"))))
            End If
            If report.GraphicsPowerShare.GetValueOrDefault() >= 0.1 Then lines.Add((ChipTone.Neutral, Strings.T("Report.PowerLimit", report.GraphicsPowerShare.Value.ToString("P0"))))
            If Not report.AverageFps.HasValue Then lines.Add((ChipTone.Neutral, Strings.T("Report.NoFps")))
            ' Warnings first.
            Return lines.OrderBy(Function(line) If(line.Tone = ChipTone.Attention, 0, If(line.Tone = ChipTone.Good, 1, 2))).ToList()
        End Function

        Private Sub AddHeat(lines As List(Of (Tone As ChipTone, Text As String)), share As Double?, part As String)
            If Not share.HasValue Then Return
            If share.Value >= NoticeableShare Then
                lines.Add((ChipTone.Attention, Strings.T("Report.Hot" & part, share.Value.ToString("P0"))))
            Else
                lines.Add((ChipTone.Good, Strings.T("Report.Cool" & part)))
            End If
        End Sub

        ''' <summary>Everything as text, to share or to keep.</summary>
        Public Function Describe(report As GameReport) As String
            Dim lines As New List(Of String) From {
                report.Game, $"{report.StartedAt:g}  ·  {Strings.T("Report.Played")} {BenchmarkHistory.FormatTime(TimeSpan.FromSeconds(report.PlayedSeconds))}", ""}
            If report.AverageFps.HasValue Then lines.Add($"{Strings.T("Report.Fps")}: {report.AverageFps.Value:N0}")
            If report.LowFps.HasValue Then lines.Add($"{Strings.T("Metric.game.low")}: {report.LowFps.Value:N0}")
            For Each entry In report.Values
                lines.Add($"{Strings.T("Metric." & entry.Key)}: Ø {FormatValue(entry.Key, entry.Average)}, max. {FormatValue(entry.Key, entry.Highest)}")
            Next
            lines.Add("")
            lines.AddRange(Judge(report).Select(Function(line) "- " & line.Text))
            Return String.Join(vbCrLf, lines)
        End Function

        ''' <param name="key">For example "gpu.temperature".</param>
        Public Function FormatValue(key As String, value As Single) As String
            Dim kind = GetKind(key)
            ' Decimals would pretend more accuracy than an average over an hour has.
            Return If(kind = ReadingKind.Clock, SensorFormat.Format(kind, value), $"{value:N0} {SensorFormat.Unit(kind)}")
        End Function

        Public Function GetKind(key As String) As ReadingKind
            Select Case key.Substring(key.LastIndexOf("."c) + 1)
                Case "temperature" : Return ReadingKind.Temperature
                Case "clock" : Return ReadingKind.Clock
                Case "power" : Return ReadingKind.Power
                Case "fps" : Return ReadingKind.Fps
                Case Else : Return ReadingKind.Load
            End Select
        End Function
    End Module
End Namespace
