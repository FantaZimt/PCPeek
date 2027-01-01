Imports PCPeek.Services

Namespace Views
    ''' <summary>Puts language, theme and accent color into the app resources. Everything on screen follows immediately.</summary>
    Public Module Appearance
        ' Small text needs more contrast than lines and big numbers.
        Private Const TextContrast As Double = 4.5
        ' How much of the color is left: names are close to it, labels only hint at it.
        Private Const NameShare As Double = 0.8
        Private Const LabelShare As Double = 0.35

        Private _usesVendorNames As Boolean
        Private _background As Color
        Private _softText As Color

        Public Sub ApplyLanguage(language As String)
            Strings.IsGerman = language = "de"
            Dim texts As New ResourceDictionary()
            For Each key In Strings.Keys
                texts(key) = Strings.T(key)
            Next

            ' One exchange instead of one change per text, so the window is refreshed only once.
            Dim merged = System.Windows.Application.Current.Resources.MergedDictionaries
            If merged.Count = 0 Then merged.Add(texts) Else merged(0) = texts
        End Sub

        ''' <param name="cardColors">Overview tiles with a color of their own, for example "Graphics" and "#76B900".</param>
        ''' <param name="usesVendorNames">Devices are shown in the color of their own manufacturer, see ForDevice.</param>
        Public Sub ApplyColors(theme As Theme, accentCode As String, cardColors As Dictionary(Of String, String), usesVendorNames As Boolean)
            Dim card = Parse(theme.Colors("CardBrush"))
            Dim accent = MakeReadable(Parse(accentCode), card)
            _usesVendorNames = usesVendorNames
            _background = card
            _softText = Parse(theme.Colors("SoftTextBrush"))
            For Each entry In theme.Colors
                If Not cardColors.ContainsKey(entry.Key.Replace("Brush", "")) Then SetBrush(entry.Key, Parse(entry.Value))
            Next
            For Each page In DetailBuilder.AllPages
                Dim code As String = Nothing
                If cardColors.TryGetValue(page, code) Then
                    SetBrush(page & "Brush", MakeReadable(Parse(code), card))
                    SetBrush(page & "NameBrush", Tint(Parse(code), NameShare))
                    SetBrush(page & "LabelBrush", Tint(Parse(code), LabelShare))
                Else
                    ' The themes have no color for these, so they follow the accent.
                    If Not theme.Colors.ContainsKey(page & "Brush") Then SetBrush(page & "Brush", accent)
                    SetBrush(page & "NameBrush", _softText)
                    SetBrush(page & "LabelBrush", _softText)
                End If
            Next
            SetBrush("AccentBrush", accent)
            SetBrush("AccentHoverBrush", Mix(accent, Colors.White, 0.2))
            SetBrush("AccentSoftBrush", Mix(accent, Parse(theme.Colors("SidebarBrush")), 0.8))

            ' Text on an accent-colored button: whichever of dark and white is easier to read.
            Dim dark = Color.FromRgb(&H11, &H13, &H18)
            SetBrush("OnAccentBrush", If(Contrast(accent, dark) >= Contrast(accent, Colors.White), dark, Colors.White))
        End Sub

        ''' <summary>For the name of a device. Nothing if it should look like other text.</summary>
        Public Function ForDevice(name As String) As SolidColorBrush
            Dim code = If(_usesVendorNames, VendorColors.Find(name), Nothing)
            If code Is Nothing Then Return Nothing
            Dim brush As New SolidColorBrush(Tint(Parse(code), NameShare))
            brush.Freeze()
            Return brush
        End Function

        ' Mixed with the normal text color, so it does not compete with the title and the graphs.
        Private Function Tint(color As Color, share As Double) As Color
            Return MakeReadable(Mix(_softText, color, share), _background, TextContrast)
        End Function

        Public Function CreateBrush(hexCode As String) As Brush
            Dim brush As New SolidColorBrush(Parse(hexCode))
            brush.Freeze()
            Return brush
        End Function

        ''' <summary>Soft edge in the opposite brightness of the text, so it stands out from any background.</summary>
        Public Function CreateOutline(textColorCode As String) As Effects.Effect
            Dim outline As New Effects.DropShadowEffect() With {
                .Color = If(Luminance(Parse(textColorCode)) > 0.3, Colors.Black, Colors.White), .ShadowDepth = 0, .BlurRadius = 4, .Opacity = 1}
            outline.Freeze()
            Return outline
        End Function

        ' Yellow on white or dark blue on black would vanish, so the accent moves away from the background if needed.
        Friend Function MakeReadable(accent As Color, background As Color, Optional leastContrast As Double = 3) As Color
            Dim target = If(Luminance(background) > 0.5, Colors.Black, Colors.White)
            For stepNumber = 0 To 9
                Dim candidate = Mix(accent, target, stepNumber / 10)
                If Contrast(candidate, background) >= leastContrast Then Return candidate
            Next
            Return target
        End Function

        Friend Function Parse(hexCode As String) As Color
            Return DirectCast(ColorConverter.ConvertFromString(hexCode), Color)
        End Function

        Private Sub SetBrush(key As String, color As Color)
            ' Every exchange makes the whole window look up its colors again, which would make the color wheel stutter.
            Dim current = TryCast(System.Windows.Application.Current.Resources(key), SolidColorBrush)
            If current IsNot Nothing AndAlso current.Color = color Then Return
            Dim brush As New SolidColorBrush(color)
            brush.Freeze()
            System.Windows.Application.Current.Resources(key) = brush
        End Sub

        Friend Function Mix(first As Color, second As Color, secondShare As Double) As Color
            Dim blend = Function(a As Byte, b As Byte) CByte(Math.Round(a * (1 - secondShare) + b * secondShare))
            Return Color.FromRgb(blend(first.R, second.R), blend(first.G, second.G), blend(first.B, second.B))
        End Function

        Private Function Contrast(first As Color, second As Color) As Double
            Dim a = Luminance(first)
            Dim b = Luminance(second)
            Return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05)
        End Function

        Private Function Luminance(color As Color) As Double
            Dim linear = Function(channel As Byte) As Double
                             Dim share = channel / 255
                             Return If(share <= 0.03928, share / 12.92, Math.Pow((share + 0.055) / 1.055, 2.4))
                         End Function
            Return 0.2126 * linear(color.R) + 0.7152 * linear(color.G) + 0.0722 * linear(color.B)
        End Function
    End Module
End Namespace
