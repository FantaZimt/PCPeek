Namespace Services
    ''' <summary>How much of the computer this app itself uses.</summary>
    Public Class SelfUsage
        ' The average over a few seconds; single seconds jump too much to be readable.
        Private Const MostSamples As Integer = 6

        Private ReadOnly _samples As New Queue(Of (Time As Date, Processor As TimeSpan))()

        Public ReadOnly Property StartedAt As Date
        ''' <summary>Share of the whole processor in percent, as in the Task Manager. Nothing until there are two samples.</summary>
        Public Property ProcessorPercent As Double?
        Public Property MemoryBytes As Long

        Public Sub New()
            Using own = Process.GetCurrentProcess()
                StartedAt = own.StartTime
            End Using
        End Sub

        Public Sub Measure()
            Using own = Process.GetCurrentProcess()
                MemoryBytes = own.WorkingSet64
                _samples.Enqueue((Date.UtcNow, own.TotalProcessorTime))
            End Using
            If _samples.Count > MostSamples Then _samples.Dequeue()

            Dim first = _samples.First()
            Dim last = _samples.Last()
            Dim elapsed = (last.Time - first.Time).TotalMilliseconds
            If elapsed <= 0 Then Return
            Dim share = (last.Processor - first.Processor).TotalMilliseconds / elapsed / Environment.ProcessorCount * 100
            ProcessorPercent = Math.Clamp(share, 0, 100)
        End Sub

        ''' <summary>For example "2:13:05", or "1 d 2:13:05" after more than a day.</summary>
        Public Shared Function FormatDuration(duration As TimeSpan) As String
            If duration < TimeSpan.Zero Then duration = TimeSpan.Zero
            Dim time = duration.ToString("h\:mm\:ss")
            Return If(duration.Days = 0, time, Strings.T("Self.Days", duration.Days, time))
        End Function
    End Class
End Namespace
