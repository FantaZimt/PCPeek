Imports System.ComponentModel
Imports System.Windows.Interop
Imports PCPeek.Services
Imports PCPeek.Views

' Tray symbol with its menu, minimizing to the tray and starting with Windows.
Partial Class MainWindow
    Private _tray As TrayIcon
    Private _isExiting As Boolean
    ''' <summary>Ended from the tray. After an update the app then comes back there, without opening the window.</summary>
    Private _wasHidden As Boolean
    Private _stateBeforeTray As WindowState = WindowState.Normal

    ''' <summary>Starts everything. After a start by Windows the window can stay hidden in the tray.</summary>
    Public Async Sub Begin(isAutostart As Boolean, staysHidden As Boolean)
        ' The hotkey and the tray need the window handle, even if the window is never shown.
        Call New WindowInteropHelper(Me).EnsureHandle()
        If Not (staysHidden OrElse (isAutostart AndAlso _settings.AutostartInTray)) Then Show()
        ShowDriverState()
        CheckAutostart()
        Dim updates = CheckAfterStartAsync(UpdateDelays, Function() UpdateChecker.GetLatestAsync())
        Await MonitorAsync()
    End Sub

    Private Sub SetUpTray()
        _tray = New TrayIcon(_handle)
        AddHandler _tray.Clicked, Sub() ShowFromTray()
        AddHandler _tray.MenuRequested, Sub() OpenTrayMenu()
        ' When Windows shuts down, the app must not hide in the tray instead of ending.
        AddHandler Application.Current.SessionEnding, Sub() _isExiting = True
        ShowTraySettings()
    End Sub

    Private Sub ShowTraySettings()
        MinimizeToTrayToggle.IsChecked = _settings.MinimizeToTray
        CloseToTrayToggle.IsChecked = _settings.CloseToTray
        AutostartInTrayToggle.IsChecked = _settings.AutostartInTray
    End Sub

    Public Sub ShowFromTray()
        Show()
        If WindowState = WindowState.Minimized Then WindowState = _stateBeforeTray
        Activate()
    End Sub

    Private Sub ExitApp()
        _isExiting = True
        _wasHidden = Not IsVisible
        Close()
    End Sub

    Protected Overrides Sub OnClosing(e As CancelEventArgs)
        MyBase.OnClosing(e)
        RememberWindow()
        If _isExiting OrElse Not _settings.CloseToTray Then Return
        e.Cancel = True
        StopMovingHud()
        Hide()
    End Sub

    ' Called whenever the window is minimized, maximized or restored.
    Private Sub HideIfMinimized()
        If WindowState <> WindowState.Minimized Then
            _stateBeforeTray = WindowState
        ElseIf _settings.MinimizeToTray Then
            Hide()
        End If
    End Sub

    Private Sub ShowTrayTip()
        Dim parts = {("CPU", _snapshot.Find("auto:cpu.temperature")), ("GPU", _snapshot.Find("auto:gpu.temperature"))}.
            Where(Function(part) part.Item2 IsNot Nothing).
            Select(Function(part) $"{part.Item1}: {SensorPicker.Text(part.Item2)}")
        Dim news = If(_updateState = UpdateState.Available, {DescribeUpdate()}, Array.Empty(Of String)())
        _tray?.SetTip(String.Join(vbLf, {"PCPeek"}.Concat(news).Concat(parts)))
    End Sub

    ' ----- Menu -----

    Private Sub OpenTrayMenu()
        TrayIcon.OpenMenu(CreateTrayMenu())
    End Sub

    Private Function CreateTrayMenu() As ContextMenu
        Dim menu As New ContextMenu() With {.Style = DirectCast(FindResource("TrayMenu"), Style)}
        AddTrayItem(menu, Strings.T("Tray.Open"), AddressOf ShowFromTray).FontWeight = FontWeights.SemiBold
        If _updateState = UpdateState.Available Then AddTrayItem(menu, If(_updateProblem = UpdateProblem.Untrusted, DescribeUpdate(), Strings.T("Update.Show", _latestVersion)), AddressOf OpenUpdate)
        menu.Items.Add(CreateTraySeparator())
        AddTrayItem(menu, Strings.T(If(_settings.Hud.IsEnabled, "Hud.Hide", "Hud.Show")), Sub() ShowHud(Not _settings.Hud.IsEnabled))
        If _settings.ShowsRecording Then AddTrayItem(menu, Strings.T(If(_logger.IsRunning, "Log.Stop", "Log.Start")), AddressOf ToggleLogFromTray)
        AddTrayItem(menu, Strings.T("Page.Settings"), Sub() OpenPage(SettingsNav))
        menu.Items.Add(CreateTraySeparator())
        AddTrayItem(menu, Strings.T("Tray.Exit"), AddressOf ExitApp)
        Return menu
    End Function

    Private Function AddTrayItem(menu As ContextMenu, title As String, action As Action) As MenuItem
        Dim item As New MenuItem() With {.Header = title, .Style = DirectCast(FindResource("TrayMenuItem"), Style)}
        AddHandler item.Click, Sub() action()
        menu.Items.Add(item)
        Return item
    End Function

    Private Function CreateTraySeparator() As Separator
        Return New Separator() With {.Style = DirectCast(FindResource("TrayMenuSeparator"), Style)}
    End Function

    Private Sub OpenPage(entry As RadioButton)
        entry.IsChecked = True
        ShowFromTray()
    End Sub

    Private Sub ToggleLogFromTray()
        Dim wasRunning = _logger.IsRunning
        Log_Click(Me, New RoutedEventArgs())
        ' If it did not start, the page explains why.
        If Not wasRunning AndAlso Not _logger.IsRunning Then OpenPage(LoggingNav)
    End Sub

    ' ----- Settings -----

    Private Sub TrayOptions_Click(sender As Object, e As RoutedEventArgs)
        _settings.MinimizeToTray = MinimizeToTrayToggle.IsChecked.GetValueOrDefault()
        _settings.CloseToTray = CloseToTrayToggle.IsChecked.GetValueOrDefault()
        _settings.AutostartInTray = AutostartInTrayToggle.IsChecked.GetValueOrDefault()
        SaveSoon()
    End Sub

    Private Async Sub CheckAutostart()
        AutostartToggle.IsChecked = Await Task.Run(
            Function()
                Autostart.RepairPath()
                Return Autostart.IsEnabled()
            End Function)
        AutostartToggle.IsEnabled = True
    End Sub

    Private Async Sub Autostart_Click(sender As Object, e As RoutedEventArgs)
        Dim isWanted = AutostartToggle.IsChecked.GetValueOrDefault()
        AutostartToggle.IsEnabled = False
        Dim problem = Await Task.Run(Function() Autostart.SetEnabled(isWanted))
        AutostartError.Text = If(problem = "", "", Strings.T("Set.AutostartFailed", problem))
        AutostartError.Visibility = VisibleIf(problem <> "")
        ' Shows what is really set up, not what was clicked.
        AutostartToggle.IsChecked = Await Task.Run(Function() Autostart.IsEnabled())
        AutostartToggle.IsEnabled = True
    End Sub
End Class
