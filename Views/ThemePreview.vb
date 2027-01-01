Imports PCPeek.Services

Namespace Views
    ''' <summary>Small picture of the app window in the colors of a theme, for the settings page.</summary>
    Public Class ThemePreview
        Inherits FrameworkElement

        Private Const Corner As Double = 7

        Private _theme As Theme

        Public Sub New(theme As Theme)
            _theme = theme
            Height = 62
        End Sub

        Public Sub Show(theme As Theme)
            _theme = theme
            InvalidateVisual()
        End Sub

        Protected Overrides Sub OnRender(context As DrawingContext)
            MyBase.OnRender(context)
            If ActualWidth < 40 Then Return
            Dim area As New Rect(0, 0, ActualWidth, ActualHeight)
            context.PushClip(New RectangleGeometry(area, Corner, Corner))
            context.DrawRectangle(Brush("WindowBrush"), Nothing, area)

            ' Menu on the left, with the selected page in the accent color.
            Dim side = Math.Round(area.Width * 0.25)
            context.DrawRectangle(Brush("SidebarBrush"), Nothing, New Rect(0, 0, side, area.Height))
            For index = 0 To 3
                Dim color = If(index = 1, Appearance.CreateBrush(_theme.Accent), Brush("StrongLineBrush"))
                context.DrawRoundedRectangle(color, Nothing, New Rect(6, 10 + index * 9, side - 12, 3), 1.5, 1.5)
            Next

            ' Four tiles, each with a value and a bar in its own color.
            Dim tile As New Size((area.Width - side - 18) / 2, (area.Height - 18) / 2)
            Dim colors = {Appearance.CreateBrush(_theme.Accent), Brush("GraphicsBrush"), Brush("MemoryBrush"), Brush("StorageBrush")}
            For index = 0 To 3
                Dim spot As New Point(side + 6 + (index Mod 2) * (tile.Width + 6), 6 + (index \ 2) * (tile.Height + 6))
                context.DrawRoundedRectangle(Brush("CardBrush"), Nothing, New Rect(spot, tile), 3, 3)
                context.DrawRoundedRectangle(Brush("TextBrush"), Nothing, New Rect(spot.X + 5, spot.Y + 5, tile.Width * 0.35, 3), 1.5, 1.5)
                context.DrawRoundedRectangle(colors(index), Nothing, New Rect(spot.X + 5, spot.Y + tile.Height - 8, tile.Width * 0.62, 3), 1.5, 1.5)
            Next
            context.Pop()
            context.DrawRoundedRectangle(Nothing, New Pen(Brush("StrongLineBrush"), 1), New Rect(0.5, 0.5, area.Width - 1, area.Height - 1), Corner, Corner)

            ' The own theme can have any color, which the small rainbow shows.
            If _theme.Name <> Theme.Custom Then Return
            Dim stops As New GradientStopCollection({("#FF5C8A", 0.0), ("#FFC145", 0.35), ("#3CCFCF", 0.7), ("#A98BFF", 1.0)}.
                Select(Function(part) New GradientStop(Appearance.Parse(part.Item1), part.Item2)))
            context.DrawEllipse(New LinearGradientBrush(stops, 45), New Pen(Brush("WindowBrush"), 2), New Point(area.Width - 13, area.Height - 13), 8, 8)
        End Sub

        Private Function Brush(key As String) As Brush
            Return Appearance.CreateBrush(_theme.Colors(key))
        End Function
    End Class
End Namespace
