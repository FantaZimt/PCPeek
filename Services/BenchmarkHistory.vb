Imports System.IO
Imports System.Text.Json
Imports PCPeek.Models

Namespace Services
    ''' <summary>Results of earlier benchmarks, stored in %LocalAppData%\PCPeek\benchmarks.json.</summary>
    Public Class BenchmarkHistory
        ''' <summary>From this load on, other programs visibly change the results.</summary>
        Public Const BusyPercent As Double = 10
        Private Const MostResults As Integer = 100

        Private Shared ReadOnly FilePath As String = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PCPeek", "benchmarks.json")

        ''' <summary>Newest first.</summary>
        Public ReadOnly Property Results As New List(Of BenchmarkResult)()

        Public Sub New()
            Try
                If File.Exists(FilePath) Then
                    Dim stored = JsonSerializer.Deserialize(Of List(Of BenchmarkResult))(File.ReadAllText(FilePath))
                    If stored IsNot Nothing Then Results.AddRange(stored.Where(Function(result) result?.Values IsNot Nothing))
                End If
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is JsonException OrElse TypeOf ex Is UnauthorizedAccessException
                Debug.WriteLine($"Benchmark history not loaded: {ex.Message}")
            End Try
        End Sub

        Public Sub Add(result As BenchmarkResult)
            Results.Insert(0, result)
            If Results.Count > MostResults Then Results.RemoveRange(MostResults, Results.Count - MostResults)
            Save()
        End Sub

        Public Sub Clear(kind As BenchmarkKind, isStressTest As Boolean)
            Results.RemoveAll(Function(result) result.Kind = kind AndAlso result.IsStressTest = isStressTest)
            Save()
        End Sub

        ''' <summary>The newest runs of one kind, with bars. Only runs of the same test share a scale.</summary>
        Public Function GetNewest(kind As BenchmarkKind, isStressTest As Boolean, count As Integer) As List(Of BenchmarkResult)
            Dim newest = Results.Where(Function(result) result.Kind = kind AndAlso result.IsStressTest = isStressTest AndAlso result.Headline IsNot Nothing).Take(count).ToList()
            For Each result In newest
                Dim best = newest.Where(Function(other) other.Headline.Key = result.Headline.Key).Max(Function(other) other.Headline.Value)
                result.BarShare = If(best > 0, result.Headline.Value / best, 0)
            Next
            Return newest
        End Function

        ''' <summary>The newest run on a device; Nothing if it was never measured.</summary>
        Public Function FindLatest(kind As BenchmarkKind, isStressTest As Boolean, device As String) As BenchmarkResult
            Return Results.FirstOrDefault(Function(result) result.Kind = kind AndAlso result.IsStressTest = isStressTest AndAlso IsSameDevice(kind, result.Device, device))
        End Function

        ''' <summary>The run before this one on the same device and with the same length. Longer tests get warmer, so different lengths do not compare well.</summary>
        Public Function FindPrevious(result As BenchmarkResult) As BenchmarkResult
            Return Results.Skip(Results.IndexOf(result) + 1).
                FirstOrDefault(Function(other) other.Kind = result.Kind AndAlso other.Level = result.Level AndAlso other.Headline?.Key = result.Headline?.Key AndAlso IsSameDevice(result.Kind, other.Device, result.Device))
        End Function

        ' The first version only stored the letter of a drive, for example "C:".
        Private Shared Function IsSameDevice(kind As BenchmarkKind, older As String, newer As String) As Boolean
            Return older = newer OrElse
                   (kind = BenchmarkKind.Drive AndAlso older.Length = 2 AndAlso newer.StartsWith(older, StringComparison.Ordinal))
        End Function

        ''' <summary>Fills in all texts in the current language.</summary>
        Public Sub Describe(result As BenchmarkResult)
            ' Stress tests can have any length, so they are not compared.
            Describe(result.Values, If(result.IsStressTest, Nothing, FindPrevious(result)))
            result.DateText = result.MeasuredAt.ToString("g")
            If Not result.IsStressTest AndAlso result.Level <> BenchmarkLevel.Normal Then result.DateText &= $"  ·  {Strings.T("Bench.Level." & result.Level.ToString())}"
            result.Summary = String.Join("   ·   ", result.Values.Select(Function(value) $"{value.Label}: {value.Text}"))

            Dim conditions As New List(Of String)()
            If result.HighestTemperature.HasValue Then conditions.Add(Strings.T("Bench.MaxTemperature", result.HighestTemperature.Value.ToString("N0")))
            If result.AverageClock.HasValue Then conditions.Add($"Ø {result.AverageClock.Value:N0} MHz")
            If result.AveragePower.HasValue AndAlso result.AveragePower.Value > 0 Then conditions.Add($"Ø {result.AveragePower.Value:N0} W")
            If result.LoadBefore.HasValue AndAlso result.LoadBefore.Value >= BusyPercent Then conditions.Add(Strings.T("Bench.LoadBefore", result.LoadBefore.Value.ToString("N0")))
            result.Conditions = String.Join("   ·   ", conditions)
        End Sub

        ''' <param name="previous">Run to compare with, or Nothing.</param>
        Public Shared Sub Describe(values As IEnumerable(Of BenchmarkValue), previous As BenchmarkResult)
            For Each value In values
                value.Label = Strings.T("Bench." & value.Key)
                value.Text = Format(value)
                value.SpreadText = If(value.Spread.HasValue, Strings.T("Bench.Spread", value.Spread.Value.ToString("N1")), "")
                Dim before = previous?.Values.FirstOrDefault(Function(other) other.Key = value.Key)
                value.Change = ""
                If before IsNot Nothing AndAlso before.Value > 0 Then value.Change = (value.Value / before.Value - 1).ToString("+0.0 %;-0.0 %;±0 %")
            Next
        End Sub

        Public Shared Function FormatTime(time As TimeSpan) As String
            Return $"{CInt(Math.Floor(time.TotalHours))}:{time:mm\:ss}"
        End Function

        Private Shared Function Format(value As BenchmarkValue) As String
            Select Case value.Key
                Case "stress.stable" : Return value.Value.ToString("N0") & " %"
                Case "stress.time" : Return FormatTime(TimeSpan.FromSeconds(value.Value))
                Case "stress.fps" : Return FormatFrames(value.Value) & " FPS"
                Case "gpu.fps", "gpu.low" : Return FormatFrames(value.Value) & " FPS"
                Case "cpu.factor" : Return value.Value.ToString("N1") & "×"
                Case "cpu.sustained" : Return value.Value.ToString("N0") & " %"
                Case "drive.delay" : Return value.Value.ToString("N0") & " µs"
                Case "gpu.compute" : Return value.Value.ToString("N2") & " TFLOPS"
                Case "gpu.bandwidth" : Return value.Value.ToString("N0") & " GB/s"
                Case Else
                    If Not value.Key.StartsWith("drive.", StringComparison.Ordinal) Then Return value.Value.ToString("N0")
                    Return value.Value.ToString(If(value.Value < 100, "N1", "N0")) & " MB/s"
            End Select
        End Function

        Public Shared Function FormatFrames(value As Double) As String
            Return value.ToString(If(value < 30, "N1", "N0"))
        End Function

        Private Sub Save()
            Try
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath))
                File.WriteAllText(FilePath, JsonSerializer.Serialize(Results))
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Debug.WriteLine($"Benchmark history not saved: {ex.Message}")
            End Try
        End Sub
    End Class
End Namespace
