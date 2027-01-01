Imports PCPeek.Models

Namespace Benchmarks
    ''' <summary>Turns several passes of the same test into one number.</summary>
    Public Module PassSummary
        ''' <summary>The median, so a single disturbed pass does not change the result.</summary>
        Public Function Create(key As String, passes As IReadOnlyCollection(Of Double)) As BenchmarkValue
            Dim middle = Median(passes)
            Dim result As New BenchmarkValue() With {.Key = key, .Value = middle}
            If passes.Count > 1 AndAlso middle > 0 Then result.Spread = (passes.Max() - passes.Min()) / 2 / middle * 100
            Return result
        End Function

        Public Function Median(values As IEnumerable(Of Double)) As Double
            Dim sorted = values.OrderBy(Function(value) value).ToList()
            Dim half = sorted.Count \ 2
            Return If(sorted.Count Mod 2 = 1, sorted(half), (sorted(half - 1) + sorted(half)) / 2)
        End Function
    End Module
End Namespace
