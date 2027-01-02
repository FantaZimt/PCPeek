Imports PCPeek.Models
Imports PCPeek.Services
Imports PCPeek.Views

' Own theme, colors of the overview tiles, and numbers that change their color with the temperature.
Partial Class MainWindow
    Private ReadOnly _cardColorBoxes As New Dictionary(Of String, TextBox)()
    ' Manufacturer color of each card, as far as the manufacturer is known.
    Private _vendorColors As New Dictionary(Of String, String)()

    Private Sub SetUpColors()
        ColorPicker.Recent = _settings.RecentColors
        ColorPicker.RecentChanged = AddressOf SaveSoon
        ColorPicker.Attach(AccentCode)
        ColorPicker.Attach(CustomThemeCode)
        For Each card In DetailBuilder.AllPages
            AddCardColorRow(card)
        Next
        For Each scale In HeatSettings.Scales
            Dim title As New TextBlock() With {.VerticalAlignment = VerticalAlignment.Center}
            title.SetResourceReference(TextBlock.TextProperty, "Heat." & scale)
            Dim content As New StackPanel() With {.Orientation = Orientation.Horizontal}
            content.Children.Add(New Border() With {
                .Width = 60, .Height = 14, .CornerRadius = New CornerRadius(4), .Margin = New Thickness(0, 0, 9, 0), .Background = HeatColors.CreatePreview(scale)})
            content.Children.Add(title)
            Dim choice As New RadioButton() With {
                .Style = DirectCast(FindResource("ChoiceButton"), Style), .GroupName = "HeatScale", .Tag = scale, .Content = content, .Margin = New Thickness(0, 0, 8, 8)}
            AddHandler choice.Checked, AddressOf HeatScale_Checked
            HeatScaleChoices.Children.Add(choice)
        Next
        HudHeatTemperatureToggle.IsChecked = _settings.Hud.HeatTemperatures
        HudHeatLoadToggle.IsChecked = _settings.Hud.HeatLoads
        ShowColorSettings()
        ShowScene()
    End Sub

    ''' <summary>Puts the current colors into the controls of the settings page.</summary>
    Private Sub ShowColorSettings()
        CustomThemeCode.Text = _settings.CustomThemeColor
        CheckChoice(EffectChoices, _settings.Effects)
        CheckChoice(CardColorChoices, _settings.CardColors.Mode)
        CardMakerToggle.IsChecked = _settings.CardColors.UsesCardMaker
        ShowCardColorMode()
        Dim heat = _settings.Heat
        HeatTemperatureToggle.IsChecked = heat.Temperatures
        HeatLoadToggle.IsChecked = heat.Loads
        CheckChoice(HeatScaleChoices, heat.Scale)
        HeatStartSlider.Value = heat.StartsAt
        HeatRedSlider.Value = heat.RedAt
        ShowHeatTexts()
    End Sub

    ''' <summary>Puts theme, accent and card colors on screen, including numbers that are colored right now.</summary>
    Private Sub ApplyColors()
        PutColorsOnScreen()
        ShowScene()
        _customPreview.Show(_settings.GetTheme(Theme.Custom))
        RefreshHeat()
    End Sub

    Private Sub PutColorsOnScreen()
        Appearance.ApplyColors(_settings.GetTheme(), _settings.AccentColor, GetCardColors(), _settings.CardColors.Mode = CardColorSettings.FromVendor)
        ThemeLook.Apply(_settings.GetTheme(), _settings.Effects <> ThemeEffects.Off)
    End Sub

    ''' <summary>Picture behind the window.</summary>
    Private Sub ShowScene()
        Scene.Ornament = SceneOrnament
        Scene.Show(_settings.ThemeName, DirectCast(FindResource("AccentBrush"), SolidColorBrush).Color, If(_settings.GetTheme().HasGlass, _settings.Effects, ThemeEffects.Off))
    End Sub

    Private Sub Effects_Checked(sender As Object, e As RoutedEventArgs)
        Dim effects = CStr(DirectCast(sender, RadioButton).Tag)
        If Not _isReady OrElse effects = _settings.Effects Then Return
        _settings.Effects = effects
        ApplyColors()
        SaveSoon()
    End Sub

    ' ----- Own theme -----

    Private Sub CustomTheme_TextChanged(sender As Object, e As TextChangedEventArgs)
        If Not _isReady Then Return
        Dim color = AppSettings.NormalizeColor(CustomThemeCode.Text)
        If color Is Nothing OrElse color = _settings.CustomThemeColor Then Return
        _settings.CustomThemeColor = color
        ApplyColors()
        SaveSoon()
    End Sub

    ' ----- Overview tiles -----

    Private Sub AddCardColorRow(card As String)
        Dim title As New TextBlock() With {.FontSize = 12, .Margin = New Thickness(0, 0, 0, 5)}
        title.SetResourceReference(TextBlock.TextProperty, "Page." & card)
        Dim box As New TextBox() With {
            .Style = DirectCast(FindResource("SearchTextBox"), Style), .Width = 92, .Height = 30, .FontSize = 12, .MaxLength = 7, .Text = GetShownCardColor(card)}
        box.SetResourceReference(Automation.AutomationProperties.NameProperty, "Page." & card)
        Dim line As New StackPanel() With {.Orientation = Orientation.Horizontal}
        line.Children.Add(box)
        ColorPicker.Attach(box)
        Dim part As New StackPanel() With {.Margin = New Thickness(0, 4, 24, 4)}
        part.Children.Add(title)
        part.Children.Add(line)
        CardColorRows.Children.Add(part)
        _cardColorBoxes(card) = box
        AddHandler box.TextChanged, Sub() CardColorTyped(card, box.Text)
    End Sub

    Private Sub CardColorTyped(card As String, text As String)
        If Not _isReady OrElse _settings.CardColors.Mode <> CardColorSettings.Own Then Return
        Dim color = AppSettings.NormalizeColor(text)
        If color Is Nothing Then Return
        _settings.CardColors.Colors(card) = color
        ApplyColors()
        SaveSoon()
    End Sub

    Private Sub CardColor_Checked(sender As Object, e As RoutedEventArgs)
        If Not _isReady Then Return
        Dim mode = CStr(DirectCast(sender, RadioButton).Tag)
        If mode = CardColorSettings.Own Then
            ' Own colors begin with what is on screen right now.
            For Each entry In _cardColorBoxes
                Dim color As String = Nothing
                If Not _settings.CardColors.Colors.TryGetValue(entry.Key, color) Then color = GetShownCardColor(entry.Key)
                _settings.CardColors.Colors(entry.Key) = color
                entry.Value.Text = color
            Next
        End If
        _settings.CardColors.Mode = mode
        ShowCardColorMode()
        ApplyColors()
        SaveSoon()
    End Sub

    Private Sub ShowCardColorMode()
        CardColorRows.Visibility = VisibleIf(_settings.CardColors.Mode = CardColorSettings.Own)
        CardMakerRow.Visibility = VisibleIf(_settings.CardColors.Mode = CardColorSettings.FromVendor)
    End Sub

    Private Sub CardMaker_Click(sender As Object, e As RoutedEventArgs)
        _settings.CardColors.UsesCardMaker = CardMakerToggle.IsChecked.GetValueOrDefault()
        UpdateVendors()
        SaveSoon()
    End Sub

    Private Function GetShownCardColor(card As String) As String
        Dim color As String = Nothing
        If _settings.CardColors.Mode = CardColorSettings.Own AndAlso _settings.CardColors.Colors.TryGetValue(card, color) Then Return color
        Return DirectCast(Application.Current.Resources(card & "Brush"), SolidColorBrush).Color.ToString().Remove(1, 2)
    End Function

    ''' <summary>Cards that differ from the theme.</summary>
    Private Function GetCardColors() As Dictionary(Of String, String)
        Select Case _settings.CardColors.Mode
            Case CardColorSettings.Own : Return _settings.CardColors.Colors
            Case CardColorSettings.FromVendor : Return _vendorColors
            Case Else : Return New Dictionary(Of String, String)()
        End Select
    End Function

    ''' <summary>Called with every measurement; changes something only if other hardware is shown than before.</summary>
    Private Sub UpdateVendors()
        Dim found As New Dictionary(Of String, String)()
        For Each entry In {(DetailBuilder.Processor, HardwareCategory.Processor), (DetailBuilder.Graphics, HardwareCategory.Graphics),
                           (DetailBuilder.Memory, HardwareCategory.Memory), (DetailBuilder.Storage, HardwareCategory.Storage)}
            Dim sensors = If(entry.Item2 = HardwareCategory.Graphics, SensorPicker.MainGpu(_readings), _readings.Where(Function(reading) reading.Category = entry.Item2))
            Dim color = sensors.Select(Function(reading) reading.Hardware).Distinct().Select(AddressOf VendorColors.Find).FirstOrDefault(Function(code) Not String.IsNullOrEmpty(code))
            If color IsNot Nothing Then found(entry.Item1) = color
        Next
        Dim card = _facts.FindGraphics(SensorPicker.MainGpu(_readings).FirstOrDefault()?.Hardware)
        If _settings.CardColors.UsesCardMaker AndAlso card IsNot Nothing Then
            Dim color = VendorColors.Find(card.Maker)
            If color IsNot Nothing Then found(DetailBuilder.Graphics) = color
        End If
        CardMakerText.Text = If(card Is Nothing OrElse card.Maker = "", Strings.T("Set.CardMakerHint"), Strings.T("Set.CardMakerFound", card.Maker))
        Dim network = SensorPicker.MainNetwork(_readings).FirstOrDefault()
        Dim adapter = If(network Is Nothing, Nothing, _facts.FindNetwork(network.HardwareId))
        ' The sensors of these parts have general names, so the facts about this PC tell the manufacturer.
        For Each entry In {(DetailBuilder.Motherboard, _facts.Board.Name), (DetailBuilder.Network, If(adapter?.Device, "")), (DetailBuilder.Memory, _facts.Memory.Maker)}
            Dim color = VendorColors.Find(entry.Item2)
            If color IsNot Nothing Then found.TryAdd(entry.Item1, color)
        Next
        If found.Count = _vendorColors.Count AndAlso Not found.Except(_vendorColors).Any() Then Return
        _vendorColors = found
        If _settings.CardColors.Mode = CardColorSettings.FromVendor Then ApplyColors()
    End Sub

    ' ----- Colored numbers -----

    Private Sub HeatToggle_Click(sender As Object, e As RoutedEventArgs)
        _settings.Heat.Temperatures = HeatTemperatureToggle.IsChecked.GetValueOrDefault()
        _settings.Heat.Loads = HeatLoadToggle.IsChecked.GetValueOrDefault()
        HeatChanged()
    End Sub

    Private Sub HudHeat_Click(sender As Object, e As RoutedEventArgs)
        _settings.Hud.HeatTemperatures = HudHeatTemperatureToggle.IsChecked.GetValueOrDefault()
        _settings.Hud.HeatLoads = HudHeatLoadToggle.IsChecked.GetValueOrDefault()
        HeatChanged()
    End Sub

    Private Sub HeatScale_Checked(sender As Object, e As RoutedEventArgs)
        If Not _isReady Then Return
        _settings.Heat.Scale = CStr(DirectCast(sender, RadioButton).Tag)
        HeatChanged()
    End Sub

    Private Sub HeatSlider_ValueChanged(sender As Object, e As RoutedPropertyChangedEventArgs(Of Double))
        If Not _isReady Then Return
        ' The two limits push each other, so "red" always stays above "start".
        If sender Is HeatStartSlider AndAlso HeatRedSlider.Value < HeatStartSlider.Value + 5 Then HeatRedSlider.Value = HeatStartSlider.Value + 5
        If sender Is HeatRedSlider AndAlso HeatStartSlider.Value > HeatRedSlider.Value - 5 Then HeatStartSlider.Value = HeatRedSlider.Value - 5
        _settings.Heat.StartsAt = CInt(HeatStartSlider.Value)
        _settings.Heat.RedAt = CInt(HeatRedSlider.Value)
        HeatChanged()
    End Sub

    Private Sub HeatChanged()
        ShowHeatTexts()
        RefreshHeat()
        SaveSoon()
    End Sub

    Private Sub ShowHeatTexts()
        HeatStartText.Text = $"{_settings.Heat.StartsAt} °C"
        HeatRedText.Text = $"{_settings.Heat.RedAt} °C"
    End Sub

    Private Sub RefreshHeat()
        If _readings.Count = 0 Then Return
        ShowOverview()
        ColorTable()
        ShowHudValues(False)
    End Sub

    Private Sub ColorTable()
        For Each sensor In _sensorsById.Values
            sensor.Heat = HeatColors.ForWindow(sensor.Reading.Kind, sensor.Reading.Category, sensor.Reading.Value)
        Next
    End Sub
End Class
