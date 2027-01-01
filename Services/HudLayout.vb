Namespace Services
    ''' <summary>Calculates where the HUD goes. All numbers are screen pixels.</summary>
    Public Module HudLayout
        Public Const Custom As String = "Custom"

        ''' <summary>Anchors in reading order, for a grid of three by three.</summary>
        Public ReadOnly Property Anchors As IReadOnlyList(Of String) = {
            "TopLeft", "TopCenter", "TopRight", "MiddleLeft", "MiddleCenter", "MiddleRight", "BottomLeft", "BottomCenter", "BottomRight"}

        Public Function Place(anchor As String, left As Integer, top As Integer, right As Integer, bottom As Integer,
                              width As Integer, height As Integer, margin As Integer) As (X As Integer, Y As Integer)
            Dim x = left + margin
            Dim y = top + margin
            If anchor.EndsWith("Center", StringComparison.Ordinal) Then x = left + (right - left - width) \ 2
            If anchor.EndsWith("Right", StringComparison.Ordinal) Then x = right - width - margin
            If anchor.StartsWith("Middle", StringComparison.Ordinal) Then y = top + (bottom - top - height) \ 2
            If anchor.StartsWith("Bottom", StringComparison.Ordinal) Then y = bottom - height - margin
            Return (x, y)
        End Function

        ''' <summary>
        ''' Moves the HUD a little with every step, so bright pixels do not stay in the same place on OLED screens.
        ''' The path visits all points of a grid line by line and then walks back, so there is never a jump.
        ''' </summary>
        Public Function Shift(place As (X As Integer, Y As Integer), anchor As String, stepNumber As Integer, range As Integer,
                              left As Integer, top As Integer, right As Integer, bottom As Integer,
                              width As Integer, height As Integer) As (X As Integer, Y As Integer)
            If range <= 0 Then Return place
            Const Distance As Integer = 4
            Dim side = range \ Distance + 1
            Dim total = side * side
            Dim position = stepNumber Mod Math.Max(1, 2 * total - 2)
            If position >= total Then position = 2 * total - 2 - position
            Dim line = position \ side
            Dim column = position Mod side
            If line Mod 2 = 1 Then column = side - 1 - column

            ' Away from the edge the HUD is attached to; in both directions if it is in the middle.
            Dim offsetX = column * Distance
            Dim offsetY = line * Distance
            If anchor.EndsWith("Right", StringComparison.Ordinal) Then offsetX = -offsetX
            If anchor.EndsWith("Center", StringComparison.Ordinal) OrElse anchor = Custom Then offsetX -= range \ 2
            If anchor.StartsWith("Bottom", StringComparison.Ordinal) Then offsetY = -offsetY
            If anchor.StartsWith("Middle", StringComparison.Ordinal) OrElse anchor = Custom Then offsetY -= range \ 2
            Return (Math.Max(left, Math.Min(place.X + offsetX, right - width)), Math.Max(top, Math.Min(place.Y + offsetY, bottom - height)))
        End Function
    End Module
End Namespace
