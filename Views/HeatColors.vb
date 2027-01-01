Imports PCPeek.Models
Imports PCPeek.Services

Namespace Views
    ''' <summary>Turns the level from HeatSettings into the color of a number.</summary>
    Public Module HeatColors
        ' Few steps are enough for the eye, and the same brush can be used again and again.
        Private Const Steps As Integer = 24
        Private ReadOnly Cache As New Dictionary(Of (Scale As String, StepNumber As Integer, Normal As Color, Background As Color), Brush)()

        ''' <summary>Set once at the start; the settings page changes the values inside.</summary>
        Public Property Settings As New HeatSettings()

        ''' <summary>Color for numbers in the main window. Nothing means the normal text color.</summary>
        Public Function ForWindow(kind As ReadingKind, category As HardwareCategory, value As Single?) As Brush
            Return Find(kind, category, value, Settings.Temperatures, Settings.Loads, ResourceColor("TextBrush"), ResourceColor("CardBrush"))
        End Function

        Public Function ForHud(reading As SensorReading, hud As HudSettings) As Brush
            If reading Is Nothing Then Return Nothing
            Return Find(reading.Kind, reading.Category, reading.Value, hud.HeatTemperatures, hud.HeatLoads,
                        Appearance.Parse(hud.ValueColor), Appearance.Parse(hud.BackgroundColor))
        End Function

        ''' <summary>Preview of a whole scale for the settings page.</summary>
        Public Function CreatePreview(scale As String) As Brush
            Dim gradient As New LinearGradientBrush() With {.StartPoint = New Point(0, 0), .EndPoint = New Point(1, 0)}
            For Each part In GetStops(scale, Colors.White)
                gradient.GradientStops.Add(New GradientStop(part.Color, part.Position))
            Next
            gradient.Freeze()
            Return gradient
        End Function

        Private Function Find(kind As ReadingKind, category As HardwareCategory, value As Single?, temperatures As Boolean, loads As Boolean,
                              normal As Color, background As Color) As Brush
            If Not (kind = ReadingKind.Temperature AndAlso temperatures) AndAlso Not (kind = ReadingKind.Load AndAlso loads) Then Return Nothing
            Dim level = Settings.GetLevel(kind, category, value)
            If Not level.HasValue Then Return Nothing
            Dim key = (Settings.Scale, CInt(Math.Round(level.Value * Steps)), normal, background)
            Dim brush As Brush = Nothing
            If Cache.TryGetValue(key, brush) Then Return brush
            If Cache.Count > 2000 Then Cache.Clear()

            Dim stops = GetStops(Settings.Scale, normal)
            Dim position = key.Item2 / Steps
            Dim upper = Math.Max(1, Array.FindIndex(stops, Function(part) part.Position >= position))
            Dim share = (position - stops(upper - 1).Position) / (stops(upper).Position - stops(upper - 1).Position)
            Dim color = Appearance.Mix(stops(upper - 1).Color, stops(upper).Color, share)
            brush = New SolidColorBrush(Appearance.MakeReadable(color, background))
            brush.Freeze()
            Cache(key) = brush
            Return brush
        End Function

        Private Function GetStops(scale As String, normal As Color) As (Position As Double, Color As Color)()
            Dim yellow = Color.FromRgb(&HF2, &HD1, &H4B)
            Dim orange = Color.FromRgb(&HFF, &H8A, &H3D)
            Dim red = Color.FromRgb(&HFF, &H3B, &H30)
            Select Case scale
                Case "Traffic" : Return {(0.0, Color.FromRgb(&H5F, &HD3, &H8D)), (0.5, yellow), (0.75, orange), (1.0, red)}
                Case "ColdHot" : Return {(0.0, Color.FromRgb(&H5A, &HB4, &HFF)), (0.35, Color.FromRgb(&H6F, &HDD, &HC8)), (0.6, yellow), (1.0, red)}
                Case Else : Return {(0.0, normal), (0.4, Color.FromRgb(&HFF, &HC4, &H6B)), (0.7, orange), (1.0, red)}
            End Select
        End Function

        Private Function ResourceColor(key As String) As Color
            Return DirectCast(System.Windows.Application.Current.Resources(key), SolidColorBrush).Color
        End Function
    End Module
End Namespace
