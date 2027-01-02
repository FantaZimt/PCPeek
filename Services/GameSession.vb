Imports PCPeek.Models

Namespace Services
    ''' <summary>Collects everything for the report while a game or a benchmark is running.</summary>
    Public NotInheritable Class GameSession
        ''' <summary>In the order of the report. The same names as in the HUD.</summary>
        Public Shared ReadOnly ValueKeys As String() = {
            "cpu.temperature", "cpu.load", "cpu.clock", "cpu.power",
            "gpu.temperature", "gpu.load", "gpu.clock", "gpu.power", "gpu.memory", "ram.load", DriveKey}
        Private Shared ReadOnly GraphKeys As String() = {
            "game.fps", "cpu.temperature", "gpu.temperature", "cpu.load", "gpu.load", "cpu.power", "gpu.power", DriveKey}

        Private Const FpsKey As String = "game.fps"
        Private Const DriveKey As String = "drive.temperature"
        Private Const ShortestStep As Double = 2
        ''' <summary>When a graph gets longer than this, every two points become one.</summary>
        Private Const MostPoints As Integer = 480

        Private ReadOnly _totals As New Dictionary(Of String, Total)()
        Private ReadOnly _current As New Dictionary(Of String, Total)()
        Private ReadOnly _series As New Dictionary(Of String, List(Of Single?))()
        Private ReadOnly _graphicsHeat As New Share()
        Private ReadOnly _graphicsPower As New Share()
        Private ReadOnly _processorHeat As New Share()
        Private ReadOnly _gsync As New Share()
        Private ReadOnly _freeSync As New Share()
        Private ReadOnly _watch As Stopwatch = Stopwatch.StartNew()
        Private _step As Double = ShortestStep
        Private _currentSeconds As Double

        Public Sub New(processId As Integer, name As String, startedAt As Date, isAutomatic As Boolean)
            Me.ProcessId = processId
            Me.Name = name
            Me.StartedAt = startedAt
            Me.IsAutomatic = isAutomatic
            Frames = New FrameRecord(processId)
            For Each key In GraphKeys
                _series(key) = New List(Of Single?)()
            Next
        End Sub

        Public ReadOnly Property ProcessId As Integer
        Public ReadOnly Property Name As String
        Public ReadOnly Property StartedAt As Date
        Public ReadOnly Property IsAutomatic As Boolean
        Public ReadOnly Property Frames As FrameRecord
        Public Property PlayedSeconds As Double

        ''' <summary>Since the start, also while the game is in the background.</summary>
        Public ReadOnly Property Elapsed As TimeSpan
            Get
                Return _watch.Elapsed
            End Get
        End Property

        ''' <summary>A benchmark measures its FPS itself, and PresentMon would see another program.</summary>
        Public Property IsBenchmark As Boolean
        ''' <summary>Only for a benchmark: what its picture reaches at this moment.</summary>
        Public Property BenchmarkFps As Single?
        ''' <summary>Only for a benchmark: temperature of the tested drive.</summary>
        Public Property DriveTemperature As Single?

        ''' <param name="seconds">Time since the last measurement.</param>
        Public Sub Add(snapshot As MetricSnapshot, limits As LimitState, seconds As Double)
            PlayedSeconds += seconds
            For Each key In ValueKeys
                AddTo(_totals, key, snapshot, seconds)
            Next
            _graphicsHeat.Add(limits.GraphicsHeat, seconds)
            _graphicsPower.Add(limits.GraphicsPower, seconds)
            _processorHeat.Add(limits.ProcessorHeat, seconds)
            AddSync(snapshot.Sync, seconds)

            For Each key In GraphKeys
                AddTo(_current, key, snapshot, seconds)
            Next
            _currentSeconds += seconds
            If _currentSeconds >= _step Then AddPoint()
        End Sub

        Public Function CreateReport() As GameReport
            Dim report As New GameReport() With {
                .Game = Name, .StartedAt = StartedAt, .PlayedSeconds = Math.Round(PlayedSeconds), .StepSeconds = _step,
                .AverageFps = Rounded(Frames.GetAverageFps()), .LowFps = Rounded(Frames.GetLowFps()),
                .GraphicsHeatShare = _graphicsHeat.Result, .GraphicsPowerShare = _graphicsPower.Result, .ProcessorHeatShare = _processorHeat.Result,
                .GsyncShare = _gsync.Result, .FreeSyncShare = _freeSync.Result}
            For Each key In ValueKeys.Where(Function(entry) _totals.ContainsKey(entry))
                Dim total = _totals(key)
                report.Values.Add(New GameValue() With {.Key = key, .Average = Rounded(total.Average).Value, .Highest = Rounded(total.Highest).Value})
            Next
            For Each entry In _series.Where(Function(pair) pair.Value.Any(Function(point) point.HasValue))
                report.Series(entry.Key) = entry.Value.ToList()
            Next
            Return report
        End Function

        Private Sub AddSync(sync As SyncStatus, seconds As Double)
            ' Right after switching back to the game, the last answer can still be about another window. A benchmark runs inside this app.
            If IsBenchmark OrElse sync Is Nothing OrElse Not sync.Front.HasValue OrElse sync.ProcessId <> ProcessId Then Return
            If sync.IsFreeSync Then
                If sync.Front.Value <> SyncState.Unsupported Then _freeSync.Add(sync.Front.Value = SyncState.Ready, seconds)
            ElseIf sync.Front.Value >= SyncState.Ready Then
                _gsync.Add(sync.Front.Value = SyncState.Active, seconds)
            End If
        End Sub

        Private Function FindValue(key As String, snapshot As MetricSnapshot) As Single?
            If key = DriveKey Then Return DriveTemperature
            If key = FpsKey AndAlso IsBenchmark Then Return BenchmarkFps
            Return snapshot.Find(MetricSnapshot.Prefix & key)?.Value
        End Function

        Private Sub AddTo(target As Dictionary(Of String, Total), key As String, snapshot As MetricSnapshot, seconds As Double)
            Dim value = FindValue(key, snapshot)
            If Not value.HasValue OrElse Not Single.IsFinite(value.Value) Then Return
            Dim total As Total = Nothing
            If Not target.TryGetValue(key, total) Then
                total = New Total()
                target.Add(key, total)
            End If
            total.Add(value.Value, seconds)
        End Sub

        Private Sub AddPoint()
            ' With a slow refresh rate one measurement can stand for several points.
            Dim count = Math.Max(1, CInt(Math.Floor(_currentSeconds / _step)))
            For Each key In GraphKeys
                Dim total As Total = Nothing
                Dim value As Single? = Nothing
                If _current.TryGetValue(key, total) Then value = Rounded(total.Average)
                _series(key).AddRange(Enumerable.Repeat(value, count))
            Next
            _current.Clear()
            _currentSeconds -= count * _step
            While _series(GraphKeys(0)).Count >= MostPoints
                For Each key In GraphKeys
                    _series(key) = Halve(_series(key))
                Next
                _step *= 2
            End While
        End Sub

        Private Shared Function Halve(points As List(Of Single?)) As List(Of Single?)
            Return points.Chunk(2).Select(Function(pair) Rounded(pair.Average())).ToList()
        End Function

        ' One decimal is enough and keeps the files small.
        Private Shared Function Rounded(value As Single?) As Single?
            If Not value.HasValue Then Return Nothing
            Return MathF.Round(value.Value, 1)
        End Function

        Private NotInheritable Class Total
            Private _sum As Double
            Private _seconds As Double

            Public Property Highest As Single = Single.MinValue

            Public ReadOnly Property Average As Single
                Get
                    Return CSng(_sum / _seconds)
                End Get
            End Property

            Public Sub Add(value As Single, seconds As Double)
                _sum += value * seconds
                _seconds += seconds
                Highest = Math.Max(Highest, value)
            End Sub
        End Class

        Private NotInheritable Class Share
            Private _known As Double
            Private _true As Double

            Public Sub Add(state As Boolean?, seconds As Double)
                If Not state.HasValue Then Return
                _known += seconds
                If state.Value Then _true += seconds
            End Sub

            Public ReadOnly Property Result As Double?
                Get
                    If _known <= 0 Then Return Nothing
                    Return Math.Round(_true / _known, 4)
                End Get
            End Property
        End Class
    End Class
End Namespace
