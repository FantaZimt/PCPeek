Imports PCPeek.Models

Namespace Services
    ''' <summary>Decides when a rule warns: once per incident, and only if the value stays beyond the limit long enough.</summary>
    Public Class AlertMonitor
        ' A value has to move back this far before the same rule can warn again. Prevents a warning every second at the limit.
        Private Const ReturnShare As Double = 0.03

        Private ReadOnly _beyondSince As New Dictionary(Of AlertRule, Date)()

        ''' <summary>Updates IsActive of all rules and returns those that start to warn now.</summary>
        Public Function Evaluate(rules As IEnumerable(Of AlertRule), snapshot As MetricSnapshot, holdTime As TimeSpan, now As Date) As List(Of AlertRule)
            Dim started As New List(Of AlertRule)()
            For Each rule In rules
                Dim value = snapshot.Find(rule.Source)?.Value
                If Not rule.IsEnabled OrElse Not value.HasValue Then
                    Clear(rule)
                ElseIf rule.IsActive Then
                    If HasReturned(rule, value.Value) Then Clear(rule)
                ElseIf Not IsBeyond(rule, value.Value) Then
                    _beyondSince.Remove(rule)
                Else
                    If Not _beyondSince.ContainsKey(rule) Then _beyondSince(rule) = now
                    If now - _beyondSince(rule) >= holdTime Then
                        rule.IsActive = True
                        started.Add(rule)
                    End If
                End If
            Next
            Return started
        End Function

        Public Sub Clear(rule As AlertRule)
            _beyondSince.Remove(rule)
            rule.IsActive = False
        End Sub

        Private Shared Function IsBeyond(rule As AlertRule, value As Double) As Boolean
            Return If(rule.IsBelow, value < rule.Threshold, value > rule.Threshold)
        End Function

        Private Shared Function HasReturned(rule As AlertRule, value As Double) As Boolean
            Dim distance = Math.Abs(rule.Threshold) * ReturnShare
            Return If(rule.IsBelow, value >= rule.Threshold + distance, value <= rule.Threshold - distance)
        End Function

        ''' <summary>A sensible first limit for a new rule.</summary>
        Public Shared Function Suggest(source As String, kind As ReadingKind, reading As SensorReading) As AlertRule
            Dim rule As New AlertRule() With {.Source = source}
            Select Case kind
                Case ReadingKind.Temperature
                    rule.Threshold = If(source = "auto:drive.temperature" OrElse reading?.Category = HardwareCategory.Storage, 70, If(source.Contains("cpu"), 90, 85))
                Case ReadingKind.Load
                    rule.Threshold = 95
                Case ReadingKind.Fps
                    rule.IsBelow = True
                    rule.Threshold = 30
                Case ReadingKind.Latency
                    rule.Threshold = 50
                Case ReadingKind.Level
                    rule.IsBelow = True
                    rule.Threshold = 10
                Case ReadingKind.Fan
                    rule.IsBelow = True
                    rule.Threshold = 300
                Case Else
                    Dim highest = If(reading?.Maximum, 0.0F)
                    rule.Threshold = Math.Round(highest * 1.1, If(highest < 10, 2, 0))
            End Select
            Return rule
        End Function
    End Class
End Namespace
