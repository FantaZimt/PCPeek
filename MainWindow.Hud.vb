Imports System.Collections.ObjectModel
Imports System.Windows.Input
Imports System.Windows.Interop
Imports System.Windows.Threading
Imports PCPeek.Models
Imports PCPeek.Services
Imports PCPeek.Views

' The overlay for games and its settings page.
Partial Class MainWindow
    Private Const HotkeyId As Integer = 1

    ' Modifiers: 1 = Alt, 2 = Ctrl, 4 = Shift. Second number: key code of Windows.
    Private Shared ReadOnly Hotkeys As New Dictionary(Of String, (Modifiers As UInteger, Key As UInteger)) From {
        {"CtrlShiftH", (6UI, &H48UI)}, {"CtrlAltH", (3UI, &H48UI)}, {"F8", (0UI, &H77UI)}, {"F10", (0UI, &H79UI)}}

    Private ReadOnly _saveTimer As New DispatcherTimer() With {.Interval = TimeSpan.FromMilliseconds(700)}
    Private _hudItems As ObservableCollection(Of HudItem)
    Private _hud As HudWindow
    Private _handle As IntPtr

    ' Distance from the edge in which dragging scrolls the page, and how far.
    Private Const ScrollZone As Double = 30
    Private Const ScrollStep As Double = 12
    Private _draggedItem As HudItem
    Private _dragOffset As Double

    Private Sub SetUpHud()
        Dim hud = _settings.Hud
        AddHandler _saveTimer.Tick, Sub() SaveNow()

        _hudItems = New ObservableCollection(Of HudItem)(hud.Items)
        AddHandler _hudItems.CollectionChanged, Sub() HudItemsChanged()
        HudItemList.ItemsSource = _hudItems

        If Not Hotkeys.ContainsKey(hud.Hotkey) Then hud.Hotkey = "None"
        CheckChoice(HotkeyChoices, hud.Hotkey)
        CheckChoice(AnchorChoices, hud.Anchor)
        CheckChoice(HudLayoutChoices, If(hud.IsHorizontal, "Horizontal", "Vertical"))
        HudMarginSlider.Value = hud.Margin
        HudSizeSlider.Value = Math.Round(hud.Scale * 100)
        HudOpacitySlider.Value = Math.Round(hud.Opacity * 100)
        CheckChoice(OledChoices, hud.OledProtection)
        OnlyFullscreenToggle.IsChecked = hud.OnlyFullscreen
        SetUpHudColors()
        AddSourceButtons(HudAddButtons, MetricSnapshot.StandardSources, AddressOf HudAdd_Click)
        ShowHudTexts()
    End Sub

    ' Buttons that add a standard value, used by the HUD page and the warnings page.
    Private Sub AddSourceButtons(panel As Panel, sources As IEnumerable(Of String), handler As RoutedEventHandler)
        For Each source In sources
            Dim title As New TextBlock()
            title.SetResourceReference(TextBlock.TextProperty, "Metric." & source.Substring(MetricSnapshot.Prefix.Length))
            Dim content As New StackPanel() With {.Orientation = Orientation.Horizontal}
            content.Children.Add(New TextBlock() With {.Text = "+  "})
            content.Children.Add(title)
            Dim button As New Button() With {
                .Style = DirectCast(FindResource("ActionButton"), Style), .Tag = source, .Content = content,
                .Height = 28, .Padding = New Thickness(11, 0, 11, 0), .Margin = New Thickness(0, 0, 6, 6)
            }
            AddHandler button.Click, handler
            panel.Children.Add(button)
        Next
    End Sub

    ''' <summary>Several quick changes, for example while a slider moves, are written to disk only once.</summary>
    Private Sub SaveSoon()
        _saveTimer.Stop()
        _saveTimer.Start()
    End Sub

    Private Sub SaveNow()
        If Not _saveTimer.IsEnabled Then Return
        _saveTimer.Stop()
        If Not _keepsSettingsFile Then _settings.Save()
    End Sub

    ' ----- Window and hotkey -----

    Protected Overrides Sub OnSourceInitialized(e As EventArgs)
        MyBase.OnSourceInitialized(e)
        _handle = New WindowInteropHelper(Me).Handle
        HwndSource.FromHwnd(_handle).AddHook(AddressOf HandleWindowMessage)
        RegisterHotkey()
        SetUpTray()
        If _settings.Hud.IsEnabled Then ShowHud(True)
    End Sub

    Private Function HandleWindowMessage(window As IntPtr, message As Integer, wParam As IntPtr, lParam As IntPtr, ByRef handled As Boolean) As IntPtr
        If message = NativeMethods.HotkeyMessage AndAlso wParam.ToInt32() = HotkeyId Then
            ShowHud(Not _settings.Hud.IsEnabled)
            handled = True
        End If
        NoticeWindowsTheme(message, lParam)
        Return IntPtr.Zero
    End Function

    Private Sub RegisterHotkey()
        If _handle = IntPtr.Zero Then Return
        NativeMethods.UnregisterHotkey(_handle, HotkeyId)
        Dim hotkey As (Modifiers As UInteger, Key As UInteger) = Nothing
        Dim isFree = True
        If Hotkeys.TryGetValue(_settings.Hud.Hotkey, hotkey) Then
            isFree = NativeMethods.RegisterHotkey(_handle, HotkeyId, hotkey.Modifiers, hotkey.Key)
        End If
        HotkeyWarning.Visibility = VisibleIf(Not isFree)
    End Sub

    Private Sub ShowHud(isEnabled As Boolean)
        _settings.Hud.IsEnabled = isEnabled
        SaveSoon()
        If isEnabled Then
            If _hud Is Nothing Then
                _hud = New HudWindow(_settings.Hud)
                AddHandler _hud.Moved, AddressOf Hud_Moved
                _hud.RebuildEntries()
            End If
            ShowHudValues(False)
            ApplyHudVisibility()
        Else
            StopMovingHud()
            _hud?.Hide()
        End If
        UpdateFrameMeter()
        ShowHudTexts()
    End Sub

    ' With "only fullscreen" the HUD comes and goes by itself. On its own settings page it always stays visible as a preview.
    Private Sub ApplyHudVisibility()
        If _hud Is Nothing OrElse Not _settings.Hud.IsEnabled Then Return
        Dim isWanted = Not _settings.Hud.OnlyFullscreen OrElse _hud.IsMoving OrElse
                       (HudPanel.IsVisible AndAlso IsActive) OrElse NativeMethods.IsForegroundFullscreen()
        If isWanted = _hud.IsVisible Then Return
        If isWanted Then
            _hud.Show()
            _hud.UpdatePosition()
        Else
            _hud.Hide()
        End If
    End Sub

    Private Sub CloseHud()
        _frameMeter.Dispose()
        If _handle <> IntPtr.Zero Then NativeMethods.UnregisterHotkey(_handle, HotkeyId)
        _hud?.Close()
        _alertWindow?.Close()
    End Sub

    Private Sub ShowHudValues(isNewMeasurement As Boolean)
        ApplyHudVisibility()
        If _hud IsNot Nothing Then
            Dim warnings = _settings.Alerts.Where(Function(rule) rule.IsActive).Select(Function(rule) rule.Source).ToHashSet()
            If Date.UtcNow < _alertTestUntil AndAlso _settings.Hud.Items.Count > 0 Then warnings.Add(_settings.Hud.Items(0).Source)
            _hud.ShowValues(_snapshot, warnings, isNewMeasurement)
        End If
        If HudPanel.IsVisible Then
            NameHudItems()
            ShowFrameMeterState()
        ElseIf SettingsPanel.IsVisible Then
            ShowFrameMeterState()
        End If
    End Sub

    Private Sub ShowHudTexts()
        HudButton.Content = Strings.T(If(_settings.Hud.IsEnabled, "Hud.Hide", "Hud.Show"))
        HudMarginText.Text = $"{_settings.Hud.Margin} px"
        HudSizeText.Text = $"{_settings.Hud.Scale * 100:0} %"
        HudOpacityText.Text = $"{_settings.Hud.Opacity * 100:0} %"
        NameHudItems()
        ShowFrameMeterState()
    End Sub

    Private Sub NameHudItems()
        For Each item In _hudItems
            item.Title = _snapshot.GetTitle(item.Source)
            item.Detail = _snapshot.GetDetail(item.Source)
        Next
    End Sub

    ' ----- Settings page -----

    Private Sub HudToggle_Click(sender As Object, e As RoutedEventArgs)
        ShowHud(Not _settings.Hud.IsEnabled)
    End Sub

    Private Sub Hotkey_Checked(sender As Object, e As RoutedEventArgs)
        If Not _isReady Then Return
        _settings.Hud.Hotkey = CStr(DirectCast(sender, RadioButton).Tag)
        RegisterHotkey()
        SaveSoon()
    End Sub

    Private Sub Anchor_Checked(sender As Object, e As RoutedEventArgs)
        If Not _isReady Then Return
        _settings.Hud.Anchor = CStr(DirectCast(sender, RadioButton).Tag)
        ApplyHudLook()
    End Sub

    ' Monitors can be plugged in at any time, so the list is made whenever the page opens.
    Private Sub ShowMonitorChoices()
        Dim count = NativeMethods.GetMonitors().Count
        MonitorChoices.Children.Clear()
        MonitorChoices.Visibility = VisibleIf(count > 1)
        For index = 0 To count - 1
            Dim choice As New RadioButton() With {
                .Style = DirectCast(FindResource("ChoiceButton"), Style), .GroupName = "Monitor", .Tag = index.ToString(),
                .Content = Strings.T("Hud.Monitor", index + 1), .Margin = New Thickness(0, 0, 8, 8),
                .IsChecked = index = Math.Min(_settings.Hud.Monitor, count - 1)
            }
            AddHandler choice.Checked, AddressOf Monitor_Checked
            MonitorChoices.Children.Add(choice)
        Next
        NameHudItems()
    End Sub

    Private Sub Monitor_Checked(sender As Object, e As RoutedEventArgs)
        _settings.Hud.Monitor = CInt(DirectCast(sender, RadioButton).Tag)
        ' A place chosen with the mouse belongs to one monitor, so choosing a monitor returns to a fixed spot.
        If _settings.Hud.Anchor = HudLayout.Custom Then
            _settings.Hud.Anchor = "TopLeft"
            CheckChoice(AnchorChoices, "TopLeft")
        End If
        ApplyHudLook()
    End Sub

    Private Sub HudMove_Click(sender As Object, e As RoutedEventArgs)
        Dim isMoving = HudMoveToggle.IsChecked.GetValueOrDefault()
        If isMoving AndAlso Not _settings.Hud.IsEnabled Then ShowHud(True)
        If _hud IsNot Nothing Then _hud.IsMoving = isMoving
    End Sub

    Private Sub StopMovingHud()
        HudMoveToggle.IsChecked = False
        If _hud IsNot Nothing AndAlso _hud.IsMoving Then _hud.IsMoving = False
    End Sub

    Private Sub Hud_Moved(sender As Object, e As EventArgs)
        CheckChoice(AnchorChoices, HudLayout.Custom)
        SaveSoon()
    End Sub

    Private Sub HudLayout_Checked(sender As Object, e As RoutedEventArgs)
        If Not _isReady Then Return
        _settings.Hud.IsHorizontal = CStr(DirectCast(sender, RadioButton).Tag) = "Horizontal"
        ApplyHudLook()
    End Sub

    Private Sub HudSlider_ValueChanged(sender As Object, e As RoutedPropertyChangedEventArgs(Of Double))
        If Not _isReady Then Return
        _settings.Hud.Margin = CInt(HudMarginSlider.Value)
        _settings.Hud.Scale = HudSizeSlider.Value / 100
        _settings.Hud.Opacity = HudOpacitySlider.Value / 100
        ShowHudTexts()
        ApplyHudLook()
    End Sub

    Private Sub Oled_Checked(sender As Object, e As RoutedEventArgs)
        If Not _isReady Then Return
        _settings.Hud.OledProtection = CStr(DirectCast(sender, RadioButton).Tag)
        ApplyHudLook()
    End Sub

    Private Sub OnlyFullscreen_Click(sender As Object, e As RoutedEventArgs)
        _settings.Hud.OnlyFullscreen = OnlyFullscreenToggle.IsChecked.GetValueOrDefault()
        ApplyHudVisibility()
        SaveSoon()
    End Sub

    Private Sub ApplyHudLook()
        _hud?.ApplyLook()
        SaveSoon()
    End Sub

    ' ----- Values in the HUD -----

    Private Sub HudItemsChanged()
        _settings.Hud.Items = _hudItems.ToList()
        MarkSensors()
        NameHudItems()
        UpdateFrameMeter()
        _hud?.RebuildEntries()
        ShowHudValues(False)
        SaveSoon()
    End Sub

    ''' <summary>Shows in the sensor lists which sensors are in the HUD or have a warning.</summary>
    Private Sub MarkSensors()
        Dim inHud = _settings.Hud.Items.Select(Function(item) item.Source).ToHashSet()
        Dim withAlert = _settings.Alerts.Select(Function(rule) rule.Source).ToHashSet()
        For Each entry In _sensorsById
            entry.Value.IsInHud = inHud.Contains(entry.Key)
            entry.Value.HasAlert = withAlert.Contains(entry.Key)
        Next
    End Sub

    Private Sub HudAdd_Click(sender As Object, e As RoutedEventArgs)
        AddHudItem(CStr(DirectCast(sender, Button).Tag))
    End Sub

    Private Sub AddHudItem(source As String)
        If _hudItems.Any(Function(item) item.Source = source) Then Return
        _hudItems.Add(New HudItem() With {.Source = source})
    End Sub

    Private Sub RowHud_Click(sender As Object, e As RoutedEventArgs)
        Dim row = TryCast(DirectCast(sender, FrameworkElement).DataContext, SensorRow)
        If row IsNot Nothing Then ToggleInHud(row.Sensor)
    End Sub

    Private Sub ToggleInHud(sensor As SensorModel)
        Dim existing = _hudItems.FirstOrDefault(Function(item) item.Source = sensor.Reading.Id)
        If existing Is Nothing Then
            AddHudItem(sensor.Reading.Id)
        Else
            _hudItems.Remove(existing)
        End If
    End Sub

    Private Sub HudRemove_Click(sender As Object, e As RoutedEventArgs)
        Dim item = TryCast(DirectCast(sender, FrameworkElement).DataContext, HudItem)
        If item IsNot Nothing Then _hudItems.Remove(item)
    End Sub

    ' ----- Changing the order with the mouse -----

    ' Buttons and the text box handle their own clicks, so they never get here.
    Private Sub HudTile_MouseDown(sender As Object, e As MouseButtonEventArgs)
        Dim item = TryCast(DirectCast(sender, FrameworkElement).DataContext, HudItem)
        ' The list keeps the mouse, because the entries change places while dragging.
        If item Is Nothing OrElse Not HudItemList.CaptureMouse() Then Return
        StartHudDrag(item, e.GetPosition(HudItemList).Y)
        e.Handled = True
    End Sub

    Private Sub HudItemList_MouseMove(sender As Object, e As MouseEventArgs)
        If _draggedItem Is Nothing Then Return
        DragHudItem(e.GetPosition(HudItemList).Y)
        ' Scrolls along if the list is longer than the window.
        Dim y = e.GetPosition(HudPanel).Y
        If y < ScrollZone Then HudPanel.ScrollToVerticalOffset(HudPanel.VerticalOffset - ScrollStep)
        If y > HudPanel.ActualHeight - ScrollZone Then HudPanel.ScrollToVerticalOffset(HudPanel.VerticalOffset + ScrollStep)
    End Sub

    Private Sub HudItemList_MouseUp(sender As Object, e As MouseButtonEventArgs)
        HudItemList.ReleaseMouseCapture()
    End Sub

    Private Sub HudItemList_LostMouseCapture(sender As Object, e As MouseEventArgs)
        EndHudDrag()
    End Sub

    Private Function GetHudTile(item As HudItem) As FrameworkElement
        Return DirectCast(HudItemList.ItemContainerGenerator.ContainerFromItem(item), FrameworkElement)
    End Function

    ''' <param name="y">Position of the mouse in the list.</param>
    Private Sub StartHudDrag(item As HudItem, y As Double)
        _draggedItem = item
        _dragOffset = y - VisualTreeHelper.GetOffset(GetHudTile(item)).Y
        DragHudItem(y)
    End Sub

    Private Sub DragHudItem(y As Double)
        Dim tile = GetHudTile(_draggedItem)
        Dim top = Math.Clamp(y - _dragOffset, 0, Math.Max(0, HudItemList.ActualHeight - tile.ActualHeight))
        ' An entry makes room as soon as half of it is covered.
        Dim target = 0
        Dim bottom = 0.0
        For Each other In _hudItems.Where(Function(item) item IsNot _draggedItem)
            bottom += GetHudTile(other).ActualHeight
            If top + tile.ActualHeight / 2 > bottom Then target += 1
        Next
        Dim index = _hudItems.IndexOf(_draggedItem)
        If target <> index Then
            _hudItems.Move(index, target)
            HudItemList.UpdateLayout()
            tile = GetHudTile(_draggedItem)
        End If
        Panel.SetZIndex(tile, 1)
        ' Lifts the entry visibly above the others.
        tile.Effect = New Effects.DropShadowEffect() With {.ShadowDepth = 2, .BlurRadius = 14, .Opacity = 0.6}
        DirectCast(VisualTreeHelper.GetChild(tile, 0), Border).SetResourceReference(Border.BackgroundProperty, "HoverBrush")
        tile.RenderTransform = New TranslateTransform(0, top - VisualTreeHelper.GetOffset(tile).Y)
    End Sub

    Private Sub EndHudDrag()
        If _draggedItem Is Nothing Then Return
        _draggedItem = Nothing
        For Each item In _hudItems
            Dim tile = GetHudTile(item)
            tile.ClearValue(Panel.ZIndexProperty)
            tile.ClearValue(EffectProperty)
            DirectCast(VisualTreeHelper.GetChild(tile, 0), Border).ClearValue(Border.BackgroundProperty)
            tile.ClearValue(RenderTransformProperty)
        Next
    End Sub

    ' Own label or graph switch. The item itself is already up to date through the binding.
    Private Sub HudItem_Changed(sender As Object, e As RoutedEventArgs)
        If Not _isReady Then Return
        ShowHudValues(False)
        SaveSoon()
    End Sub
End Class
