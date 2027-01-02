Imports PCPeek.Models

Namespace Services
    ''' <summary>Round limits for a graph that fills its height with the values it shows.</summary>
    Public Module GraphScale
        Public Function Fit(kind As ReadingKind, lowest As Double, highest As Double) As (Low As Double, High As Double)
            ' Without a least span, a steady value would look like a wild one.
            Dim least As Double
            Select Case kind
                Case ReadingKind.Temperature : least = 10
                Case ReadingKind.Load, ReadingKind.Level, ReadingKind.Control, ReadingKind.Humidity : least = 20
                Case Else : least = If(highest = 0, 1, Math.Abs(highest) * 0.1)
            End Select
            Dim stepSize = GetRoundStep(Math.Max(highest - lowest, least) / 2)
            Dim low = Math.Floor(Math.Round(lowest / stepSize, 6)) * stepSize
            Dim high = Math.Ceiling(Math.Round(highest / stepSize, 6)) * stepSize
            Return (low, If(high > low, high, low + stepSize))
        End Function

        ' The next larger number of 1, 2, 5, 10, 20, 50 and so on.
        Private Function GetRoundStep(wanted As Double) As Double
            Dim power = Math.Pow(10, Math.Floor(Math.Log10(wanted)))
            Dim digit = wanted / power
            Return power * If(digit <= 1, 1, If(digit <= 2, 2, If(digit <= 5, 5, 10)))
        End Function
    End Module
End Namespace
