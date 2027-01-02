Imports PCPeek.Services

Namespace Views
    ''' <summary>
    ''' Shape of buttons and tiles, and the font of the headings. All themes share the normal look, only the special ones have their own.
    ''' Called after the colors, because the look is made from them.
    ''' </summary>
    Public Module ThemeLook
        ' Lets a little of the picture behind the tiles through. Less would make the text on them harder to read.
        Private Const PanelOpacity As Double = 0.86
        ' The menu has no tiles, so the picture behind its text is toned down.
        Private Const VeilOpacity As Double = 0.6

        Private ReadOnly Round As Geometry = Geometry.Parse("M0,7 A7,7 0 1 1 14,7 A7,7 0 1 1 0,7 Z")
        Private ReadOnly Square As Geometry = Geometry.Parse("M0,0 H14 V14 H0 Z")
        Private ReadOnly Diamond As Geometry = Geometry.Parse("M7,0 L14,7 L7,14 L0,7 Z")
        Private ReadOnly Heart As Geometry = Geometry.Parse("M7,14 C2,10 0,7 0,4.2 C0,1.8 1.8,0.2 3.9,0.2 C5.3,0.2 6.4,1 7,2.2 C7.6,1 8.7,0.2 10.1,0.2 C12.2,0.2 14,1.8 14,4.2 C14,7 12,10 7,14 Z")
        Private ReadOnly Grown As New ScaleTransform(1.05, 1.05)
        Private ReadOnly NormalFont As New FontFamily("Segoe UI")
        Private ReadOnly TerminalFont As New FontFamily("Cascadia Mono, Consolas")
        Private ReadOnly BlueprintFont As New FontFamily("Bahnschrift, Segoe UI")
        Private ReadOnly CandyFont As New FontFamily("Comic Sans MS, Segoe UI")
        Private ReadOnly ScreenLines As Brush = CreateScreenLines()

        Public Sub Apply(theme As Theme, hasEffects As Boolean)
            Dim card = Appearance.Parse(theme.Colors("CardBrush"))
            Dim raised = Appearance.Parse(theme.Colors("RaisedBrush"))
            Dim hover = Appearance.Parse(theme.Colors("HoverBrush"))
            Dim strongLine = Appearance.Parse(theme.Colors("StrongLineBrush"))
            Dim accent = GetAccent()

            ' The normal look.
            Dim corner = 8.0
            Dim cardCorner = 13.0
            Dim knob = Round
            Dim font = NormalFont
            Dim panelLine = card
            Dim button As Brush = New SolidColorBrush(raised)
            Dim buttonHover As Brush = New SolidColorBrush(hover)
            Dim buttonLine = raised
            Dim hasLine = False
            Dim accentFill As Brush = New SolidColorBrush(accent)
            Dim front As Brush = Brushes.Transparent
            Dim hoverMove As Transform = Transform.Identity
            Dim isSpecial = hasEffects AndAlso theme.IsSpecial

            If isSpecial Then
                hasLine = True
                Select Case theme.Name
                    Case "Lava"
                        panelLine = Appearance.Mix(accent, card, 0.72)
                        button = CreateFade(raised, Appearance.Mix(accent, raised, 0.74))
                        buttonHover = CreateFade(hover, Appearance.Mix(accent, hover, 0.5))
                        buttonLine = Appearance.Mix(accent, card, 0.5)
                        accentFill = CreateFade(Appearance.Mix(accent, Color.FromRgb(255, 200, 70), 0.55), accent)
                    Case "Candy"
                        corner = 17
                        cardCorner = 20
                        knob = Heart
                        font = CandyFont
                        hoverMove = Grown
                        panelLine = Color.FromRgb(250, 205, 224)
                        button = CreateFade(Color.FromRgb(255, 232, 242), Color.FromRgb(222, 240, 253), 0)
                        buttonHover = CreateFade(Color.FromRgb(255, 212, 230), Color.FromRgb(204, 232, 252), 0)
                        buttonLine = Color.FromRgb(246, 176, 208)
                        accentFill = CreateFade(accent, Appearance.Mix(accent, Color.FromRgb(122, 63, 209), 0.75), 0)
                    Case "Neon"
                        Dim cyan = Appearance.Parse(theme.Colors("GraphicsBrush"))
                        panelLine = Appearance.Mix(accent, card, 0.62)
                        buttonLine = Appearance.Mix(cyan, card, 0.35)
                        buttonHover = New SolidColorBrush(Appearance.Mix(cyan, raised, 0.72))
                        accentFill = CreateFade(accent, Appearance.Mix(accent, cyan, 0.45), 0)
                    Case "Terminal"
                        corner = 2
                        cardCorner = 3
                        knob = Square
                        font = TerminalFont
                        front = ScreenLines
                        panelLine = Appearance.Mix(strongLine, card, 0.4)
                        button = New SolidColorBrush(Appearance.Parse(theme.Colors("InputBrush")))
                        buttonLine = Appearance.Mix(accent, card, 0.45)
                        buttonHover = New SolidColorBrush(Appearance.Mix(accent, card, 0.78))
                    Case "Blueprint"
                        corner = 2
                        cardCorner = 2
                        knob = Diamond
                        font = BlueprintFont
                        panelLine = Appearance.Mix(strongLine, card, 0.25)
                        button = New SolidColorBrush(card)
                        buttonLine = Appearance.Mix(accent, card, 0.3)
                    Case Else
                        button = CreateFade(raised, Appearance.Mix(accent, raised, 0.82), 0)
                        buttonHover = CreateFade(hover, Appearance.Mix(accent, hover, 0.7), 0)
                        buttonLine = Appearance.Mix(accent, raised, 0.72)
                End Select
            End If

            SetValue("PanelBrush", New SolidColorBrush(card) With {.Opacity = If(isSpecial, PanelOpacity, 1)})
            SetValue("SidebarVeilBrush", New SolidColorBrush(Appearance.Parse(theme.Colors("SidebarBrush"))) With {.Opacity = If(isSpecial, VeilOpacity, 0)})
            SetValue("PanelLineBrush", New SolidColorBrush(panelLine))
            SetValue("CardCorner", New CornerRadius(cardCorner))
            SetValue("TileCorner", New CornerRadius(cardCorner + If(cardCorner = 13, 1, 0)))
            SetValue("SmallTileCorner", New CornerRadius(If(cardCorner = 13, 11, cardCorner * 0.8)))
            SetValue("ButtonCorner", New CornerRadius(corner))
            SetValue("NavCorner", New CornerRadius(If(corner = 8, 9, corner)))
            SetValue("SwitchCorner", New CornerRadius(If(corner < 8, corner, 12)))
            ' The bar would stick out of a round entry.
            SetValue("NavMarker", If(corner > 9, Visibility.Collapsed, Visibility.Visible))
            SetValue("KnobShape", knob)
            SetValue("TitleFont", font)
            SetValue("ButtonBrush", button)
            SetValue("ButtonHoverBrush", buttonHover)
            SetValue("ButtonLineBrush", New SolidColorBrush(buttonLine))
            SetValue("ButtonLine", New Thickness(If(hasLine, 1, 0)))
            SetValue("ButtonMove", hoverMove)
            SetValue("AccentFillBrush", accentFill)
            SetValue("FrontBrush", front)
        End Sub

        Private Function GetAccent() As Color
            Return DirectCast(System.Windows.Application.Current.Resources("AccentBrush"), SolidColorBrush).Color
        End Function

        Private Sub SetValue(key As String, value As Object)
            ' Every exchange makes the whole window look up its resources again.
            Dim current = System.Windows.Application.Current.Resources(key)
            If Equals(current, value) Then Return
            Dim before = TryCast(current, SolidColorBrush)
            Dim after = TryCast(value, SolidColorBrush)
            If before IsNot Nothing AndAlso after IsNot Nothing AndAlso before.Color = after.Color AndAlso before.Opacity = after.Opacity Then Return
            Dim part = TryCast(value, Freezable)
            If part IsNot Nothing AndAlso part.CanFreeze Then part.Freeze()
            System.Windows.Application.Current.Resources(key) = value
        End Sub

        Private Function CreateFade(first As Color, second As Color, Optional angle As Double = 90) As Brush
            Return New LinearGradientBrush(first, second, angle)
        End Function

        ''' <summary>Fine dark lines like on an old screen.</summary>
        Private Function CreateScreenLines() As Brush
            Dim line As New GeometryDrawing(New SolidColorBrush(Color.FromArgb(52, 0, 0, 0)), Nothing, New RectangleGeometry(New Rect(0, 0, 4, 1)))
            Dim lines As New DrawingBrush(line) With {
                .TileMode = TileMode.Tile, .Viewport = New Rect(0, 0, 4, 3), .ViewportUnits = BrushMappingMode.Absolute, .Viewbox = New Rect(0, 0, 4, 3), .ViewboxUnits = BrushMappingMode.Absolute}
            lines.Freeze()
            Return lines
        End Function
    End Module
End Namespace
