Namespace Views
    ''' <summary>Color of a marked row or column in the tables.</summary>
    Public NotInheritable Class ColorMark
        ' See-through, so the text stays readable and a marked column also shows inside a marked row.
        Private Const FillOpacity As Double = 0.22
        ' For the rows below a marked heading: visible, but the heading still stands out.
        Private Const SoftFillOpacity As Double = 0.09
        Private Const SoftLineOpacity As Double = 0.5
        Private Shared ReadOnly Cache As New Dictionary(Of String, ColorMark)()

        ''' <summary>Background.</summary>
        Public ReadOnly Property Fill As Brush
        ''' <summary>Thin line in the full color.</summary>
        Public ReadOnly Property Line As Brush

        Private Sub New(hexCode As String, isSoft As Boolean)
            Line = CreateBrush(hexCode, If(isSoft, SoftLineOpacity, 1))
            Fill = CreateBrush(hexCode, If(isSoft, SoftFillOpacity, FillOpacity))
        End Sub

        Private Shared Function CreateBrush(hexCode As String, opacity As Double) As Brush
            Dim brush As New SolidColorBrush(Appearance.Parse(hexCode)) With {.Opacity = opacity}
            brush.Freeze()
            Return brush
        End Function

        ''' <summary>Nothing if this row or column has no color.</summary>
        Public Shared Function Find(colors As Dictionary(Of String, String), key As String) As ColorMark
            Dim hexCode As String = Nothing
            Return If(colors.TryGetValue(key, hexCode), GetMark(hexCode, False), Nothing)
        End Function

        ''' <summary>Weaker color of the first of these headings that has one, otherwise Nothing.</summary>
        Public Shared Function FindSoft(colors As Dictionary(Of String, String), headings As IEnumerable(Of String)) As ColorMark
            If colors.Count = 0 Then Return Nothing
            Dim marked = headings.FirstOrDefault(Function(key) colors.ContainsKey(key))
            Return If(marked Is Nothing, Nothing, GetMark(colors(marked), True))
        End Function

        Private Shared Function GetMark(hexCode As String, isSoft As Boolean) As ColorMark
            Dim name = If(isSoft, "soft", "") & hexCode
            Dim mark As ColorMark = Nothing
            If Cache.TryGetValue(name, mark) Then Return mark
            ' Dragging in the color wheel creates many colors that are never needed again.
            If Cache.Count > 500 Then Cache.Clear()
            mark = New ColorMark(hexCode, isSoft)
            Cache(name) = mark
            Return mark
        End Function
    End Class
End Namespace
