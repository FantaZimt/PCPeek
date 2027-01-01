Imports System.Globalization

Namespace Services
    ''' <summary>How smoothly one program is running right now. Nothing means: not measured.</summary>
    Public NotInheritable Class FrameSummary
        Public Property Program As String = ""
        Public Property Fps As Single?
        ''' <summary>FPS that 99 % of all frames reach. Shows stutter that the average hides.</summary>
        Public Property LowFps As Single?
        Public Property FrameTime As Single?
        ''' <summary>From the start of a frame until it is on the screen.</summary>
        Public Property DisplayLatency As Single?
        ''' <summary>From a key press or mouse movement until the frame that shows it is on the screen.</summary>
        Public Property InputLatency As Single?
    End Class

    ''' <summary>
    ''' Evaluates the lines PresentMon writes: one line per frame, one column per value.
    ''' Columns are found by name, because their order differs between versions.
    ''' </summary>
    Public Class FrameStatistics
        Private Const AverageMilliseconds As Double = 1000
        Private Const LowMilliseconds As Double = 30000
        Private Const LatencyMilliseconds As Double = 2000
        Private Const FewestFramesForLow As Integer = 100
        Private Shared ReadOnly LongestSilence As TimeSpan = TimeSpan.FromSeconds(3)

        Private ReadOnly _gate As New Object()
        Private ReadOnly _chains As New Dictionary(Of (Process As Integer, Chain As String), FrameChain)()
        Private _columns As Dictionary(Of String, Integer)

        Public Property Record As FrameRecord

        Public Sub AddLine(line As String, now As Date)
            If String.IsNullOrEmpty(line) Then Return
            Dim cells = line.Split(","c)
            SyncLock _gate
                If cells.Contains("ProcessID") Then
                    ReadHeader(cells)
                ElseIf _columns IsNot Nothing AndAlso cells.Length >= _columns.Count Then
                    ReadFrame(cells, now)
                End If
            End SyncLock
        End Sub

        ''' <summary>Values of one program; Nothing if it did not show any frame recently.</summary>
        Public Function Summarize(processId As Integer, now As Date) As FrameSummary
            SyncLock _gate
                For Each key In _chains.Where(Function(entry) now - entry.Value.LastSeen > LongestSilence).Select(Function(entry) entry.Key).ToList()
                    _chains.Remove(key)
                Next
                ' A program can draw several surfaces, for example a launcher bar. The busiest one is the game.
                Dim chain = _chains.
                    Where(Function(entry) entry.Key.Process = processId).
                    Select(Function(entry) entry.Value).
                    OrderByDescending(Function(candidate) candidate.Frames.Count).FirstOrDefault()
                Return chain?.Summarize()
            End SyncLock
        End Function

        Public Sub Clear()
            SyncLock _gate
                _chains.Clear()
                _columns = Nothing
            End SyncLock
        End Sub

        Private Sub ReadHeader(cells As String())
            _columns = New Dictionary(Of String, Integer)(StringComparer.OrdinalIgnoreCase)
            For index = 0 To cells.Length - 1
                Dim name = cells(index).Trim()
                ' Some versions write "MsCPUBusy", others "CPUBusy".
                If name.StartsWith("Ms", StringComparison.OrdinalIgnoreCase) Then name = name.Substring(2)
                _columns(name) = index
            Next
        End Sub

        Private Sub ReadFrame(cells As String(), now As Date)
            Dim processId As Integer
            If Not Integer.TryParse(GetCell(cells, "ProcessID"), processId) Then Return
            Dim frameTime = GetNumber(cells, "FrameTime")
            If Not frameTime.HasValue Then frameTime = GetNumber(cells, "BetweenPresents")
            If Not frameTime.HasValue OrElse frameTime.Value <= 0 Then Return

            Dim key = (processId, GetCell(cells, "SwapChainAddress"))
            Dim chain As FrameChain = Nothing
            If Not _chains.TryGetValue(key, chain) Then
                chain = New FrameChain() With {.Program = GetCell(cells, "Application")}
                _chains.Add(key, chain)
            End If
            chain.Add(New Frame(frameTime.Value, GetNumber(cells, "DisplayLatency"), GetNumber(cells, "AllInputToPhotonLatency")), now)
            Dim target = Record
            If target IsNot Nothing AndAlso target.ProcessId = processId Then target.Add(key.Item2, frameTime.Value)
        End Sub

        Private Function GetCell(cells As String(), name As String) As String
            Dim index As Integer
            Return If(_columns.TryGetValue(name, index) AndAlso index < cells.Length, cells(index).Trim(), "")
        End Function

        ' "NA" stands for "does not apply to this frame".
        Private Function GetNumber(cells As String(), name As String) As Double?
            Dim number As Double
            If Double.TryParse(GetCell(cells, name), NumberStyles.Float, CultureInfo.InvariantCulture, number) AndAlso Double.IsFinite(number) Then Return number
            Return Nothing
        End Function

        Private NotInheritable Class Frame
            Public Sub New(time As Double, displayLatency As Double?, inputLatency As Double?)
                Me.Time = time
                Me.DisplayLatency = displayLatency
                Me.InputLatency = inputLatency
            End Sub

            Public ReadOnly Property Time As Double
            Public ReadOnly Property DisplayLatency As Double?
            Public ReadOnly Property InputLatency As Double?
        End Class

        ' The frames of the last 30 seconds of one surface.
        Private NotInheritable Class FrameChain
            Private _totalTime As Double

            Public Property Program As String = ""
            Public Property LastSeen As Date
            Public ReadOnly Property Frames As New Queue(Of Frame)()

            Public Sub Add(frame As Frame, now As Date)
                Frames.Enqueue(frame)
                _totalTime += frame.Time
                LastSeen = now
                While _totalTime > LowMilliseconds AndAlso Frames.Count > 1
                    _totalTime -= Frames.Dequeue().Time
                End While
            End Sub

            Public Function Summarize() As FrameSummary
                Dim recent = TakeLatest(AverageMilliseconds)
                Dim average = recent.Average(Function(frame) frame.Time)
                Dim summary As New FrameSummary() With {
                    .Program = Program, .FrameTime = CSng(average), .Fps = CSng(1000 / average)
                }
                If Frames.Count >= FewestFramesForLow Then
                    Dim times = Frames.Select(Function(frame) frame.Time).OrderBy(Function(time) time).ToList()
                    summary.LowFps = CSng(1000 / times(CInt(Math.Floor((times.Count - 1) * 0.99))))
                End If
                Dim latest = TakeLatest(LatencyMilliseconds)
                summary.DisplayLatency = AverageOf(latest.Select(Function(frame) frame.DisplayLatency))
                summary.InputLatency = AverageOf(latest.Select(Function(frame) frame.InputLatency))
                Return summary
            End Function

            Private Function TakeLatest(milliseconds As Double) As List(Of Frame)
                Dim latest As New List(Of Frame)()
                Dim total = 0.0
                For Each frame In Frames.Reverse()
                    latest.Add(frame)
                    total += frame.Time
                    If total >= milliseconds Then Exit For
                Next
                Return latest
            End Function

            Private Shared Function AverageOf(values As IEnumerable(Of Double?)) As Single?
                Dim average = values.Average()
                If Not average.HasValue Then Return Nothing
                Return CSng(average.Value)
            End Function
        End Class
    End Class
End Namespace
