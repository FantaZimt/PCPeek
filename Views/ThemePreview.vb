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

            DrawExtras(context, area)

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

        ''' <summary>A hint of what the special themes show behind the window.</summary>
        Private Sub DrawExtras(context As DrawingContext, area As Rect)
            Dim accent = Appearance.Parse(_theme.Accent)
            Select Case _theme.Name
                Case "Lava"
                    context.DrawRectangle(New LinearGradientBrush(Color.FromArgb(0, accent.R, accent.G, accent.B), Color.FromArgb(190, accent.R, accent.G, accent.B), 90), Nothing, New Rect(0, area.Height * 0.45, area.Width, area.Height * 0.55))
                Case "Candy"
                    Dim sweets = {Appearance.CreateBrush("#FFB0D4"), Appearance.CreateBrush("#A8DAFA"), Appearance.CreateBrush("#D6BEFA")}
                    For index = 0 To 8
                        context.DrawEllipse(sweets(index Mod 3), Nothing, New Point(area.Width * index / 8, area.Height), 10, 9 + (index Mod 2) * 3)
                    Next
                Case "Neon"
                    Dim line As New Pen(Appearance.CreateBrush(_theme.Accent), 0.7)
                    For index = -6 To 6
                        context.DrawLine(line, New Point(area.Width * 0.6 + index * 5, area.Height * 0.6), New Point(area.Width * 0.6 + index * 22, area.Height))
                    Next
                    context.DrawLine(line, New Point(0, area.Height * 0.6), New Point(area.Width, area.Height * 0.6))
                Case "Terminal"
                    For column = 0 To CInt(area.Width / 9)
                        For row = 0 To (column * 7) Mod 5 + 1
                            context.DrawRectangle(Appearance.CreateBrush("#1F7A3A"), Nothing, New Rect(column * 9 + 3, (column * 23) Mod 30 + row * 6, 2, 3))
                        Next
                    Next
                Case "Blueprint"
                    Dim line As New Pen(Appearance.CreateBrush("#2A5C95"), 0.7)
                    For position = 0 To CInt(area.Width) Step 8
                        context.DrawLine(line, New Point(position, 0), New Point(position, area.Height))
                        If position < area.Height Then context.DrawLine(line, New Point(0, position), New Point(area.Width, position))
                    Next
            End Select
        End Sub

        Private Function Brush(key As String) As Brush
            Return Appearance.CreateBrush(_theme.Colors(key))
        End Function
    End Class
End Namespace
