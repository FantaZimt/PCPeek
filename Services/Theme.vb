Namespace Services
    ''' <summary>Colors of the whole window as hex codes. Selecting a theme also selects its accent color.</summary>
    Public NotInheritable Class Theme
        ''' <summary>Name of the theme that is made from a single color chosen by the user.</summary>
        Public Const Custom As String = "Custom"

        ' Groups on the settings page. The title is the text "Theme.Group." plus this name.
        Private Const DarkGroup As String = "Dark"
        Private Const ColorfulGroup As String = "Colorful"
        Private Const LightGroup As String = "Light"
        Private Const SpecialGroup As String = "Special"
        ''' <summary>In the order of the settings page.</summary>
        Public Shared ReadOnly Groups As String() = {DarkGroup, ColorfulGroup, LightGroup, SpecialGroup}

        Private Sub New(name As String, accent As String, window As String, sidebar As String, card As String, input As String,
                        subtle As String, raised As String, hover As String, rowHover As String, line As String, strongLine As String,
                        Optional group As String = DarkGroup)
            Me.Name = name
            Me.Group = group
            Me.Accent = accent
            Colors = New Dictionary(Of String, String) From {
                {"WindowBrush", window}, {"SidebarBrush", sidebar}, {"CardBrush", card}, {"InputBrush", input},
                {"SubtleBrush", subtle}, {"RaisedBrush", raised}, {"HoverBrush", hover}, {"RowHoverBrush", rowHover},
                {"LineBrush", line}, {"StrongLineBrush", strongLine}, {"ScrollBrush", strongLine},
                {"TextBrush", "#F1F3F7"}, {"SoftTextBrush", "#BCC3CF"}, {"MutedBrush", "#9BA3B2"}, {"FaintBrush", "#7F899A"},
                {"GraphicsBrush", "#B39AF5"}, {"MemoryBrush", "#79D3AA"}, {"StorageBrush", "#E8B96E"},
                {"SuccessBrush", "#79D3AA"}, {"WarningBrush", "#E8B96E"}, {"ErrorBrush", "#F28B82"}
            }
        End Sub

        Public ReadOnly Property Name As String
        Public ReadOnly Property Accent As String
        Public ReadOnly Property Group As String

        ''' <summary>Has a picture behind the window and buttons of its own.</summary>
        Public ReadOnly Property IsSpecial As Boolean
            Get
                Return Group = SpecialGroup
            End Get
        End Property

        ''' <summary>Tiles like glass in front of a picture. Not for the black theme: on an OLED screen black pixels are switched off.</summary>
        Public ReadOnly Property HasGlass As Boolean
            Get
                Return Name <> "Black"
            End Get
        End Property

        ''' <summary>Dark text on a light background.</summary>
        Public ReadOnly Property IsLight As Boolean
            Get
                Return ColorMath.PerceivedBrightness(Colors("WindowBrush")) > 0.55
            End Get
        End Property

        ''' <summary>Resource key and hex code.</summary>
        Public ReadOnly Property Colors As Dictionary(Of String, String)

        Public Shared ReadOnly All As IReadOnlyList(Of Theme) = {
            New Theme("Standard", "#FF8A3D", "#111318", "#191C23", "#20242D", "#171A20", "#222831", "#2A2F3A", "#363E4C", "#282D37", "#343A47", "#566074"),
            New Theme("Black", "#FF8A3D", "#000000", "#0A0A0B", "#121214", "#000000", "#19191C", "#1D1D21", "#2A2A30", "#1A1A1E", "#2C2C32", "#55555F"),
            New Theme("Graphite", "#E6E8EC", "#17181A", "#1D1E21", "#26272B", "#1A1B1D", "#2A2B30", "#323338", "#404248", "#2D2E33", "#3C3E44", "#6B6E77"),
            New Theme("Midnight", "#FFB454", "#0B1120", "#101829", "#162036", "#0D1526", "#1B2740", "#1F2C49", "#2B3B5F", "#1C2742", "#2B3857", "#55678F"),
            New Theme("Arctic", "#88C0D0", "#20252F", "#252B37", "#2D3442", "#1C212A", "#313949", "#364052", "#465269", "#323B4B", "#3D485C", "#66758F"),
            New Theme("Basalt", "#F2C94C", "#161513", "#1D1C19", "#262421", "#1A1917", "#2B2925", "#33302B", "#433F38", "#2E2B27", "#3E3A34", "#736C60"),
            New Theme("Ocean", "#3FD0C9", "#08171C", "#0C1F26", "#122A33", "#0A1B21", "#16323C", "#1A3A46", "#264E5D", "#17333E", "#244754", "#4E7F90", ColorfulGroup),
            New Theme("Forest", "#9BD770", "#0D1411", "#131D18", "#1A2620", "#101915", "#1F2D26", "#24352C", "#31473B", "#20302A", "#2E4237", "#587565", ColorfulGroup),
            CreateTerminal(),
            New Theme("Coffee", "#E0A96D", "#16110D", "#1E1813", "#29211A", "#1A1510", "#302720", "#382E25", "#4B3E32", "#31281F", "#453A2F", "#7D6A57", ColorfulGroup),
            New Theme("Ruby", "#FF7A85", "#150E11", "#1E1418", "#281B20", "#1A1115", "#302127", "#37262D", "#4A333C", "#30212A", "#443039", "#79596A", ColorfulGroup),
            New Theme("Sunset", "#FF7A59", "#1A1020", "#23152A", "#301D37", "#1E1224", "#382240", "#41284A", "#573763", "#382240", "#4E3158", "#8A5F95", ColorfulGroup),
            New Theme("Violet", "#C3A6FF", "#120F1C", "#191527", "#221D34", "#161224", "#2A2440", "#302949", "#40375F", "#2A2441", "#3B3357", "#6A5F92", ColorfulGroup),
            CreateNeon(),
            MakeLight(New Theme("Light", "#C2500A", "#F3F4F7", "#E9EBF0", "#FFFFFF", "#F6F7F9", "#E1E4EA", "#ECEEF3", "#DCE0E8", "#F1F3F7", "#D3D7DF", "#8F97A6", LightGroup)),
            MakeLight(New Theme("Sky", "#0B63B8", "#EDF3FA", "#DFE9F4", "#FFFFFF", "#F3F7FC", "#D5E2F0", "#E6EEF7", "#D2DFED", "#EFF5FB", "#C9D7E6", "#8398AE", LightGroup)),
            MakeLight(New Theme("Sand", "#A8500F", "#F6F1E7", "#ECE4D4", "#FFFCF5", "#F9F5EC", "#E6DCC9", "#F0E9DA", "#E0D5BF", "#F4EEE1", "#D9CDB6", "#9C8E74", LightGroup)),
            MakeLight(New Theme("Rose", "#B3316B", "#FBF1F5", "#F4E3EA", "#FFFFFF", "#FDF6F9", "#EFD8E2", "#F7E8EE", "#EDD5DF", "#FBF0F5", "#E6CCD7", "#A98796", LightGroup)),
            MakeLight(New Theme("Mint", "#0B7558", "#EEF7F3", "#DFEEE7", "#FFFFFF", "#F4FAF7", "#D3E7DE", "#E5F1EC", "#CFE3DA", "#EFF8F4", "#C5DBD1", "#7F9F92", LightGroup)),
            MakeLight(New Theme("Lavender", "#6A3FC0", "#F4F1FB", "#E8E2F6", "#FFFFFF", "#F8F6FD", "#DED6F0", "#ECE7F7", "#DAD1EE", "#F4F1FB", "#D1C7E8", "#9488B2", LightGroup)),
            CreateBlueprint(),
            CreateLava(),
            CreateCandy()
        }

        Public Shared Function Find(name As String) As Theme
            Return If(All.FirstOrDefault(Function(theme) theme.Name = name), All(0))
        End Function

        ''' <summary>Makes all shades from one color. Medium brightness would make text unreadable, so it becomes clearly dark or clearly light.</summary>
        Public Shared Function CreateCustom(color As String) As Theme
            Dim chosen = ColorMath.ToHsv(color)
            If ColorMath.PerceivedBrightness(color) > 0.55 Then
                Dim light = ColorMath.ToHex(New HsvColor(chosen.Hue, Math.Min(chosen.Saturation, 0.16), Math.Max(chosen.Brightness, 0.95)))
                Dim darker = Function(share As Double) ColorMath.Mix(light, "#000000", share)
                Return MakeLight(New Theme(Custom, "#C2500A", light, darker(0.05), ColorMath.Mix(light, "#FFFFFF", 0.8), ColorMath.Mix(light, "#FFFFFF", 0.4),
                                           darker(0.08), darker(0.04), darker(0.1), ColorMath.Mix(light, "#FFFFFF", 0.3), darker(0.13), darker(0.4), SpecialGroup))
            End If
            Dim dark = ColorMath.ToHex(New HsvColor(chosen.Hue, Math.Min(chosen.Saturation, 0.7), Math.Min(chosen.Brightness, 0.16)))
            Dim lighter = Function(share As Double) ColorMath.Mix(dark, "#FFFFFF", share)
            Return New Theme(Custom, "#FF8A3D", dark, lighter(0.03), lighter(0.065), lighter(0.015),
                             lighter(0.08), lighter(0.105), lighter(0.165), lighter(0.095), lighter(0.15), lighter(0.32), SpecialGroup)
        End Function

        Private Shared Function CreateNeon() As Theme
            Dim neon As New Theme("Neon", "#FF4FDB", "#0A0614", "#110A20", "#19102E", "#0D081A", "#20143A", "#271946", "#392563", "#21153C", "#352258", "#6B47A8", SpecialGroup)
            neon.Colors("GraphicsBrush") = "#00E5FF"
            neon.Colors("MemoryBrush") = "#39FF9E"
            neon.Colors("StorageBrush") = "#FFE600"
            Return neon
        End Function

        Private Shared Function CreateTerminal() As Theme
            Dim terminal As New Theme("Terminal", "#39FF6A", "#020703", "#061009", "#0B1A10", "#030A05", "#0E2115", "#122A1A", "#1B3F28", "#0F2416", "#1A3B25", "#3B7A50", SpecialGroup)
            For Each entry In New Dictionary(Of String, String) From {
                {"TextBrush", "#D8FFE3"}, {"SoftTextBrush", "#9FDDB1"}, {"MutedBrush", "#7DB98F"}, {"FaintBrush", "#5F9A72"},
                {"GraphicsBrush", "#B6FF3C"}, {"MemoryBrush", "#3CFFD0"}, {"StorageBrush", "#FFD23C"}}
                terminal.Colors(entry.Key) = entry.Value
            Next
            Return terminal
        End Function

        ''' <summary>White lines on blue paper.</summary>
        Private Shared Function CreateBlueprint() As Theme
            Dim blueprint As New Theme("Blueprint", "#7FDBFF", "#0C2D57", "#0A2549", "#113766", "#0B2950", "#153F72", "#1A477D", "#245893", "#153F72", "#2A5C95", "#6E9BCB", SpecialGroup)
            For Each entry In New Dictionary(Of String, String) From {
                {"TextBrush", "#F2F8FF"}, {"SoftTextBrush", "#CCDFF5"}, {"MutedBrush", "#AFC9E8"}, {"FaintBrush", "#8FB0D6"},
                {"GraphicsBrush", "#CDBBFF"}, {"MemoryBrush", "#86E8C4"}, {"StorageBrush", "#FFD166"}, {"ErrorBrush", "#FFA79E"}}
                blueprint.Colors(entry.Key) = entry.Value
            Next
            Return blueprint
        End Function

        Private Shared Function CreateLava() As Theme
            Dim lava As New Theme("Lava", "#FF5A1F", "#0D0605", "#160A07", "#20100B", "#120806", "#28140E", "#311911", "#47241A", "#2B160F", "#432217", "#8A4630", SpecialGroup)
            For Each entry In New Dictionary(Of String, String) From {
                {"TextBrush", "#FFF0E8"}, {"SoftTextBrush", "#DDB9A9"}, {"MutedBrush", "#BC9484"}, {"FaintBrush", "#9A7364"},
                {"GraphicsBrush", "#FFD84A"}, {"MemoryBrush", "#FF7FA0"}, {"StorageBrush", "#FF9E45"}}
                lava.Colors(entry.Key) = entry.Value
            Next
            Return lava
        End Function

        ''' <summary>The only light one in this group: pink menu on light blue.</summary>
        Private Shared Function CreateCandy() As Theme
            Dim candy = MakeLight(New Theme("Candy", "#C2187A", "#E6F5FB", "#FFDCEB", "#FFFFFF", "#F2FAFD", "#F9CFE2", "#DFF0F8", "#CBE6F2", "#F0F9FD", "#C3DDE9", "#8DA9B8", SpecialGroup))
            candy.Colors("GraphicsBrush") = "#7A3FD1"
            candy.Colors("MemoryBrush") = "#007A7A"
            candy.Colors("StorageBrush") = "#A34A00"
            Return candy
        End Function

        Private Shared Function MakeLight(theme As Theme) As Theme
            For Each entry In New Dictionary(Of String, String) From {
                {"ScrollBrush", ColorMath.Mix(theme.Colors("StrongLineBrush"), "#FFFFFF", 0.2)},
                {"TextBrush", "#1A1D24"}, {"SoftTextBrush", "#3F4653"}, {"MutedBrush", "#596171"}, {"FaintBrush", "#7A8291"},
                {"GraphicsBrush", "#6B4FD0"}, {"MemoryBrush", "#1B7350"}, {"StorageBrush", "#85590C"},
                {"SuccessBrush", "#1B7350"}, {"WarningBrush", "#85590C"}, {"ErrorBrush", "#B3261E"}}
                theme.Colors(entry.Key) = entry.Value
            Next
            Return theme
        End Function
    End Class
End Namespace
