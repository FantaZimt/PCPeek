Imports PCPeek.Models

Namespace Benchmarks
    ''' <summary>
    ''' Watches a stress test: how long it has been running and whether it gets slower. Filled by the test, read by the page.
    ''' </summary>
    Public NotInheritable Class StressMonitor
        ''' <summary>Shorter tests say nothing about heat, so they give no result.</summary>
        Public Shared ReadOnly Shortest As TimeSpan = TimeSpan.FromMinutes(1)
        ' The first seconds do not count: clocks are still changing.
        Private Const SkippedSeconds As Integer = 10
        ''' <summary>Long enough that quick and slow places of the city even out.</summary>
        Private Const WindowSeconds As Integer = 20
        Private Const LiveSeconds As Integer = 3

        Private ReadOnly _watch As Stopwatch = Stopwatch.StartNew()
        Private ReadOnly _latest As New Queue(Of Double)()
        Private ReadOnly _valueKey As String
        Private _count As Integer
        Private _sum As Double
        Private _startSum As Double
        Private _errors As Integer?
        Private _elapsed As TimeSpan

        ''' <param name="valueKey">"stress.points" or "stress.fps".</param>
        ''' <param name="duration">TimeSpan.MaxValue runs until it is stopped.</param>
        Public Sub New(valueKey As String, duration As TimeSpan)
            _valueKey = valueKey
            Me.Duration = duration
        End Sub

        Public ReadOnly Property Duration As TimeSpan

        Public ReadOnly Property IsUnlimited As Boolean
            Get
                Return Duration = TimeSpan.MaxValue
            End Get
        End Property

        Public ReadOnly Property Elapsed As TimeSpan
            Get
                Return _watch.Elapsed
            End Get
        End Property

        Public ReadOnly Property IsOver As Boolean
            Get
                Return _watch.Elapsed >= Duration
            End Get
        End Property

        ''' <summary>Called about once per second.</summary>
        ''' <param name="value">Points or frames per second since the last call.</param>
        Public Sub Add(value As Double, Optional errors As Integer? = Nothing)
            SyncLock _latest
                _elapsed = _watch.Elapsed
                _errors = errors
                _count += 1
                _sum += value
                If _count > SkippedSeconds AndAlso _count <= SkippedSeconds + WindowSeconds Then _startSum += value
                _latest.Enqueue(value)
                If _latest.Count > WindowSeconds Then _latest.Dequeue()
            End SyncLock
        End Sub

        ''' <summary>Average of the last few seconds.</summary>
        Public Function GetLiveValue() As Double
            SyncLock _latest
                Return If(_latest.Count = 0, 0, _latest.Skip(Math.Max(0, _latest.Count - LiveSeconds)).Average())
            End SyncLock
        End Function

        Public Function GetValues() As List(Of BenchmarkValue)
            SyncLock _latest
                Dim values As New List(Of BenchmarkValue)()
                If _count > SkippedSeconds + WindowSeconds Then
                    values.Add(New BenchmarkValue() With {.Key = "stress.stable", .Value = _latest.Average() / (_startSum / WindowSeconds) * 100})
                End If
                values.Add(New BenchmarkValue() With {.Key = "stress.time", .Value = Math.Floor(_elapsed.TotalSeconds)})
                If _count > 0 Then values.Add(New BenchmarkValue() With {.Key = _valueKey, .Value = _sum / _count})
                If _errors.HasValue Then values.Add(New BenchmarkValue() With {.Key = "stress.errors", .Value = _errors.Value})
                Return values
            End SyncLock
        End Function

        ''' <summary>The result at the end, no matter whether the time was up or somebody stopped it.</summary>
        Public Function Finish() As List(Of BenchmarkValue)
            If Elapsed < Shortest Then Throw New OperationCanceledException()
            SyncLock _latest
                _elapsed = _watch.Elapsed
            End SyncLock
            Return GetValues()
        End Function
    End Class
End Namespace
