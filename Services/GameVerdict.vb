Imports PCPeek.Models

Namespace Services
    ''' <summary>Puts a report into words. Only says what was really measured.</summary>
    Public Module GameVerdict
        ' Shorter moments happen in every game and mean nothing.
        Private Const NoticeableShare As Double = 0.01
        Private Const MostlyShare As Double = 0.5
        Private Const FullGraphics As Single = 93
        Private Const IdleGraphics As Single = 75
        Private Const FullMemory As Single = 92
        Private Const FullGraphicsMemory As Single = 97

        Public Function Judge(report As GameReport) As List(Of (Tone As ChipTone, Text As String))
            Dim lines As New List(Of (Tone As ChipTone, Text As String))()
            If report.Benchmark.HasValue Then
                JudgeBenchmark(lines, report)
                Return lines
            End If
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
            AddSync(lines, report)
            If Not report.AverageFps.HasValue Then lines.Add((ChipTone.Neutral, Strings.T("Report.NoFps")))
            ' Warnings first.
            Return lines.OrderBy(Function(line) If(line.Tone = ChipTone.Attention, 0, If(line.Tone = ChipTone.Good, 1, 2))).ToList()
        End Function

        Private Sub AddSync(lines As List(Of (Tone As ChipTone, Text As String)), report As GameReport)
            If report.GsyncShare.HasValue Then
                Dim share = report.GsyncShare.Value
                lines.Add(If(share >= NoticeableShare,
                             (If(share >= MostlyShare, ChipTone.Good, ChipTone.Neutral), Strings.T("Report.Gsync", share.ToString("P0"))),
                             (ChipTone.Neutral, Strings.T("Report.GsyncUnused"))))
            End If
            If report.FreeSyncShare.HasValue Then lines.Add((ChipTone.Neutral, Strings.T(If(report.FreeSyncShare.Value >= MostlyShare, "Report.FreeSyncOn", "Report.FreeSyncOff"))))
        End Sub

        ' Only what belongs to the tested part. Memory and idle parts say nothing here.
        Private Sub JudgeBenchmark(lines As List(Of (Tone As ChipTone, Text As String)), report As GameReport)
            Dim errors = report.Results.FirstOrDefault(Function(entry) entry.Key = "stress.errors")
            If errors IsNot Nothing AndAlso errors.Value > 0 Then lines.Add((ChipTone.Attention, Strings.T("Bench.StressErrors", errors.Value.ToString("N0"))))
            If report.Benchmark.Value = BenchmarkKind.Cpu Then AddHeat(lines, report.ProcessorHeatShare, "Processor")
            If report.Benchmark.Value <> BenchmarkKind.Gpu Then Return
            AddHeat(lines, report.GraphicsHeatShare, "Graphics")
            If report.GraphicsPowerShare.GetValueOrDefault() >= 0.1 Then lines.Add((ChipTone.Neutral, Strings.T("Report.PowerLimit", report.GraphicsPowerShare.Value.ToString("P0"))))
        End Sub

        ''' <summary>Name of the game, or of the benchmark in the current language.</summary>
        Public Function GetTitle(report As GameReport) As String
            Return If(report.Benchmark.HasValue, GetTitle(report.Benchmark.Value, report.IsStressTest), report.Game)
        End Function

        Public Function GetTitle(kind As BenchmarkKind, isStressTest As Boolean) As String
            Return Strings.T($"Report.{If(isStressTest, "Stress", "Bench")}.{kind}")
        End Function

        ''' <summary>Date, duration and, for a benchmark, what was tested.</summary>
        Public Function DescribeTime(report As GameReport) As String
            Dim duration = BenchmarkHistory.FormatTime(TimeSpan.FromSeconds(report.PlayedSeconds))
            If Not report.Benchmark.HasValue Then Return $"{report.StartedAt:g}  ·  {Strings.T("Report.Played")} {duration}"
            Return $"{report.StartedAt:g}  ·  {Strings.T("Report.Duration")} {duration}  ·  {SensorNames.Display(report.Device)}"
        End Function

        ''' <summary>Fills in the texts of the benchmark results.</summary>
        ''' <param name="previous">The report to compare with, or Nothing.</param>
        Public Sub DescribeResults(report As GameReport, previous As GameReport)
            ' Stress tests can have any length, so they are not compared.
            Dim before = If(previous Is Nothing OrElse report.IsStressTest, Nothing, New BenchmarkResult() With {.Values = previous.Results})
            BenchmarkHistory.Describe(report.Results, before)
        End Sub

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
                GetTitle(report), DescribeTime(report), ""}
            If report.Benchmark.HasValue Then
                DescribeResults(report, Nothing)
                lines.AddRange(report.Results.Select(Function(entry) $"{entry.Label}: {entry.Text}"))
                lines.Add("")
            End If
            If report.AverageFps.HasValue AndAlso Not report.Benchmark.HasValue Then lines.Add($"{Strings.T("Report.Fps")}: {report.AverageFps.Value:N0}")
            If report.LowFps.HasValue AndAlso Not report.Benchmark.HasValue Then lines.Add($"{Strings.T("Metric.game.low")}: {report.LowFps.Value:N0}")
            For Each entry In report.Values
                lines.Add($"{Strings.T("Metric." & entry.Key)}: Ø {FormatValue(entry.Key, entry.Average)}, max. {FormatValue(entry.Key, entry.Highest)}")
            Next
            lines.Add("")
            lines.AddRange(Judge(report).Select(Function(line) "- " & line.Text))
            Return String.Join(vbCrLf, lines).TrimEnd()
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
