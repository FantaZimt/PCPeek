Imports PCPeek.Services
Imports PCPeek.Views

' Colors of the overlay.
Partial Class MainWindow
    Private Shared ReadOnly HudSwatches As String() = {"#FFFFFF", "#15181E", "#FF8A3D", "#FFE600", "#5CFF8F", "#5CE6FF", "#FF8AF3", "#FF5C5C"}

    Private ReadOnly _hudColorBoxes As New Dictionary(Of String, TextBox)()

    Private Sub SetUpHudColors()
        For Each palette In HudSettings.Palettes
            Dim label As New TextBlock() With {.Text = "123  ", .FontWeight = FontWeights.Bold, .Foreground = Appearance.CreateBrush(palette.Value.Value)}
            Dim preview As New Border() With {
                .Background = Appearance.CreateBrush(palette.Value.Background), .CornerRadius = New CornerRadius(5),
                .Padding = New Thickness(7, 2, 1, 2), .Margin = New Thickness(0, 0, 9, 0), .Child = label
            }
            Dim title As New TextBlock() With {.VerticalAlignment = VerticalAlignment.Center}
            title.SetResourceReference(TextBlock.TextProperty, "HudPalette." & palette.Key)
            Dim content As New StackPanel() With {.Orientation = Orientation.Horizontal}
            content.Children.Add(preview)
            content.Children.Add(title)
            Dim button As New Button() With {
                .Style = DirectCast(FindResource("ActionButton"), Style), .Tag = palette.Key, .Content = content,
                .Padding = New Thickness(7, 0, 12, 0), .Margin = New Thickness(0, 0, 8, 8)
            }
            AddHandler button.Click, AddressOf HudPalette_Click
            HudPalettes.Children.Add(button)
        Next
        For Each part In {"Background", "Value", "Label", "Graph"}
            AddHudColorRow(part)
        Next
        HudOutlineToggle.IsChecked = _settings.Hud.HasOutline
    End Sub

    Private Sub AddHudColorRow(part As String)
        Dim title As New TextBlock() With {.FontSize = 12, .Margin = New Thickness(0, 6, 0, 2)}
        title.SetResourceReference(TextBlock.TextProperty, "HudColor." & part)
        HudColorRows.Children.Add(title)

        Dim row As New WrapPanel()
        For Each color In HudSwatches
            Dim swatch As New Button() With {
                .Style = DirectCast(FindResource("PlainButton"), Style), .Tag = color, .ToolTip = color,
                .Content = New Shapes.Ellipse() With {
                    .Width = 20, .Height = 20, .Fill = Appearance.CreateBrush(color),
                    .Stroke = Appearance.CreateBrush("#808080"), .StrokeThickness = 1},
                .Margin = New Thickness(0, 0, 7, 0)
            }
            Automation.AutomationProperties.SetName(swatch, color)
            AddHandler swatch.Click, Sub(sender, e) _hudColorBoxes(part).Text = CStr(DirectCast(sender, Button).Tag)
            row.Children.Add(swatch)
        Next
        Dim box As New TextBox() With {
            .Style = DirectCast(FindResource("SearchTextBox"), Style), .Width = 88, .Height = 28, .FontSize = 12, .MaxLength = 7,
            .Text = GetHudColor(part), .Margin = New Thickness(4, 0, 0, 0)
        }
        _hudColorBoxes(part) = box
        AddHandler box.TextChanged, Sub() HudColorTyped(part, box.Text)
        row.Children.Add(box)
        ColorPicker.Attach(box)
        HudColorRows.Children.Add(row)
    End Sub

    Private Sub HudColorTyped(part As String, text As String)
        If Not _isReady Then Return
        Dim color = AppSettings.NormalizeColor(text)
        ' Only the graph may be empty; it then follows the accent color.
        If part = "Graph" AndAlso text.Trim() = "" Then color = ""
        If color Is Nothing OrElse color = GetHudColor(part) Then Return
        SetHudColor(part, color)
        ApplyHudColors()
    End Sub

    Private Sub HudPalette_Click(sender As Object, e As RoutedEventArgs)
        Dim palette = HudSettings.Palettes(CStr(DirectCast(sender, Button).Tag))
        SetHudColor("Background", palette.Background)
        SetHudColor("Value", palette.Value)
        SetHudColor("Label", palette.Label)
        SetHudColor("Graph", palette.Graph)
        For Each entry In _hudColorBoxes
            entry.Value.Text = GetHudColor(entry.Key)
        Next
        ApplyHudColors()
    End Sub

    Private Sub HudOutline_Click(sender As Object, e As RoutedEventArgs)
        _settings.Hud.HasOutline = HudOutlineToggle.IsChecked.GetValueOrDefault()
        ApplyHudColors()
    End Sub

    Private Sub ApplyHudColors()
        ApplyHudLook()
        ShowHudValues(False)
    End Sub

    Private Function GetHudColor(part As String) As String
        Select Case part
            Case "Background" : Return _settings.Hud.BackgroundColor
            Case "Value" : Return _settings.Hud.ValueColor
            Case "Label" : Return _settings.Hud.LabelColor
            Case Else : Return _settings.Hud.GraphColor
        End Select
    End Function

    Private Sub SetHudColor(part As String, color As String)
        Select Case part
            Case "Background" : _settings.Hud.BackgroundColor = color
            Case "Value" : _settings.Hud.ValueColor = color
            Case "Label" : _settings.Hud.LabelColor = color
            Case Else : _settings.Hud.GraphColor = color
        End Select
    End Sub
End Class
