Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Windows.Controls.Primitives
Imports Microsoft.Win32
Imports PCPeek.Models
Imports PCPeek.Services
Imports PCPeek.Views

' The settings page. Its colors are in MainWindow.Colors.vb, starting with Windows and the tray in MainWindow.Tray.vb.
Partial Class MainWindow
    Private Const DriverDownloadUrl As String = "https://github.com/namazso/PawnIO.Setup/releases/latest"
    Private Const ThemesPerRow As Integer = 6
    ' Windows sends this when one of its own settings changes.
    Private Const SettingChangeMessage As Integer = &H1A

    Private ReadOnly _themeTiles As New List(Of RadioButton)()
    Private _customPreview As ThemePreview
    Private _isMarkingThemes As Boolean

    Private _driverState As DriverState = DriverState.Ready
    ' The sensors are opened only once, so a driver that is installed later needs a restart.
    Private _neededDriverAtStart As Boolean?
    Private _restarts As Boolean
    ' A loaded backup must not be overwritten by the settings that are still in use.
    Private _keepsSettingsFile As Boolean

    ''' <summary>Called once, before the window is shown.</summary>
    Private Sub SetUpSettings()
        For Each group In Theme.Groups
            AddThemeGroup(group)
        Next
        ShowSettings()
        StressMinutesBox.Text = _settings.StressMinutes.ToString()
        StressUnlimitedToggle.IsChecked = _settings.StressIsUnlimited
        ShowBenchmarkState()
        CheckChoice(LogScopeChoices, _logScope)
        CheckChoice(LogDurationChoices, CStr(_logMinutes))
        SettingsTabs.Children.OfType(Of RadioButton)().First().IsChecked = True
    End Sub

    ''' <summary>Puts the current settings into the controls, except colors and tray.</summary>
    Private Sub ShowSettings()
        ShowThemeChoice()
        CheckChoice(LanguageChoices, _settings.Language)
        CheckChoice(StartPageChoices, _settings.StartPage)
        CheckChoice(IntervalChoices, CStr(_settings.IntervalMilliseconds))
        CheckChoice(GraphChoices, CStr(_settings.GraphMinutes))
        Sparkline.Window = TimeSpan.FromMinutes(_settings.GraphMinutes)
        RememberWindowToggle.IsChecked = _settings.RemembersWindow
        AlwaysOnTopToggle.IsChecked = _settings.AlwaysOnTop
        Topmost = _settings.AlwaysOnTop
        ShowRecordingChoice()
        ShowUpdateState()
    End Sub

    Private Shared Sub CheckChoice(choices As Panel, tag As String)
        For Each choice In choices.Children.OfType(Of RadioButton)()
            choice.IsChecked = CStr(choice.Tag) = tag
        Next
    End Sub

    Private Sub SettingsTab_Checked(sender As Object, e As RoutedEventArgs)
        Dim tab = CStr(DirectCast(sender, RadioButton).Tag)
        For Each page In SettingsPages.Children.OfType(Of StackPanel)()
            page.Visibility = VisibleIf(CStr(page.Tag) = tab)
        Next
        SettingsScroll.ScrollToTop()
        If _isReady AndAlso tab = "Drivers" Then ShowDriverState()
        If _isReady AndAlso tab = "Changelog" Then OpenChangelog()
        If _isReady AndAlso tab = "Info" Then OpenInfo()
    End Sub

    Private Sub OpenDriverSettings_Click(sender As Object, e As RoutedEventArgs)
        SettingsNav.IsChecked = True
        CheckChoice(SettingsTabs, "Drivers")
    End Sub

    ' ----- Themes -----

    Private Sub AddThemeGroup(group As String)
        Dim title As New TextBlock() With {.FontSize = 12, .FontWeight = FontWeights.SemiBold, .Margin = New Thickness(0, 16, 0, 5)}
        title.SetResourceReference(TextBlock.TextProperty, "Theme.Group." & group)
        title.SetResourceReference(TextBlock.ForegroundProperty, "SoftTextBrush")
        ' The same number of columns everywhere, so all tiles stand exactly below each other.
        Dim tiles As New UniformGrid() With {.Columns = ThemesPerRow, .Margin = New Thickness(-4, 0, -4, 0)}
        For Each item In Theme.All.Append(_settings.GetTheme(Theme.Custom)).Where(Function(entry) entry.Group = group)
            tiles.Children.Add(CreateThemeTile(item))
        Next
        ThemeChoices.Children.Add(title)
        ThemeChoices.Children.Add(tiles)
    End Sub

    Private Function CreateThemeTile(item As Theme) As RadioButton
        Dim picture As New ThemePreview(item)
        If item.Name = Theme.Custom Then _customPreview = picture
        Dim label As New TextBlock() With {
            .FontSize = 11.5, .Margin = New Thickness(0, 6, 0, 2), .HorizontalAlignment = HorizontalAlignment.Center, .TextTrimming = TextTrimming.CharacterEllipsis}
        label.SetResourceReference(TextBlock.TextProperty, "Theme." & item.Name)
        Dim content As New StackPanel()
        content.Children.Add(picture)
        content.Children.Add(label)
        ' Each tile is its own group: while the app follows Windows, a light and a dark theme are selected at once.
        Dim tile As New RadioButton() With {
            .Style = DirectCast(FindResource("ThemeTile"), Style), .GroupName = "Theme" & item.Name, .Tag = item.Name, .Content = content}
        tile.SetResourceReference(Automation.AutomationProperties.NameProperty, "Theme." & item.Name)
        AddHandler tile.Checked, AddressOf Theme_Checked
        _themeTiles.Add(tile)
        Return tile
    End Function

    Private Sub Theme_Checked(sender As Object, e As RoutedEventArgs)
        If Not _isReady OrElse _isMarkingThemes Then Return
        Dim name = CStr(DirectCast(sender, RadioButton).Tag)
        If _settings.FollowsWindows Then
            Dim isLight = _settings.GetTheme(name).IsLight
            If isLight Then _settings.LightTheme = name Else _settings.DarkTheme = name
            If isLight <> IsWindowsLight() Then
                ' This one is only needed later, when Windows changes.
                _settings.Save()
                ShowThemeChoice()
                Return
            End If
        End If
        _settings.ThemeName = name
        ' The own theme keeps the accent color that is set right now.
        If name <> Theme.Custom Then _settings.AccentColor = _settings.GetTheme().Accent
        ThemeChanged()
    End Sub

    Private Sub ThemeChanged()
        _settings.Save()
        ApplyColors()
        ShowThemeChoice()
    End Sub

    ''' <summary>Marks the selected themes and the accent color.</summary>
    Private Sub ShowThemeChoice()
        Dim chosen = If(_settings.FollowsWindows, {_settings.LightTheme, _settings.DarkTheme}, {_settings.ThemeName})
        _isMarkingThemes = True
        For Each tile In _themeTiles
            tile.IsChecked = chosen.Contains(CStr(tile.Tag))
        Next
        _isMarkingThemes = False
        CustomThemeRow.Visibility = VisibleIf(chosen.Contains(Theme.Custom))
        FollowWindowsToggle.IsChecked = _settings.FollowsWindows
        FollowWindowsText.Text = If(_settings.FollowsWindows,
            Strings.T("Set.FollowWindowsOn", Strings.T("Theme." & _settings.LightTheme), Strings.T("Theme." & _settings.DarkTheme)),
            Strings.T("Set.FollowWindowsOff"))
        AccentCode.Text = _settings.AccentColor
        CheckChoice(AccentChoices, _settings.AccentColor)
    End Sub

    Private Sub FollowWindows_Click(sender As Object, e As RoutedEventArgs)
        _settings.FollowsWindows = FollowWindowsToggle.IsChecked.GetValueOrDefault()
        If _settings.FollowsWindows Then
            ' The current theme keeps its place; the other one is a suggestion that can be changed.
            If _settings.GetTheme().IsLight Then _settings.LightTheme = _settings.ThemeName Else _settings.DarkTheme = _settings.ThemeName
            _settings.FollowWindows(IsWindowsLight())
        End If
        ThemeChanged()
    End Sub

    ''' <summary>Called with every message to the window.</summary>
    Private Sub NoticeWindowsTheme(message As Integer, details As IntPtr)
        If message <> SettingChangeMessage OrElse details = IntPtr.Zero Then Return
        If Marshal.PtrToStringAuto(details) = "ImmersiveColorSet" AndAlso _settings.FollowWindows(IsWindowsLight()) Then ThemeChanged()
    End Sub

    Private Shared Function IsWindowsLight() As Boolean
        Using key = Registry.CurrentUser.OpenSubKey("Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")
            Dim value = key?.GetValue("AppsUseLightTheme")
            Return Not (TypeOf value Is Integer AndAlso CInt(value) = 0)
        End Using
    End Function

    Private Sub Swatch_Checked(sender As Object, e As RoutedEventArgs)
        If _isReady Then AccentCode.Text = CStr(DirectCast(sender, RadioButton).Tag)
    End Sub

    Private Sub AccentCode_TextChanged(sender As Object, e As TextChangedEventArgs)
        If Not _isReady Then Return
        Dim color = AppSettings.NormalizeColor(AccentCode.Text)
        If color Is Nothing OrElse color = _settings.AccentColor Then Return
        _settings.AccentColor = color
        SaveSoon()
        ApplyColors()
        CheckChoice(AccentChoices, color)
    End Sub

    ' ----- General -----

    Private Sub Language_Checked(sender As Object, e As RoutedEventArgs)
        Dim language = CStr(DirectCast(sender, RadioButton).Tag)
        If Not _isReady OrElse language = _settings.Language Then Return
        _settings.Language = language
        _settings.Save()

        Appearance.ApplyLanguage(language)
        ' The names of the SMART values are translated while reading.
        _drivesCheckedAt = Date.MinValue
        ShowUpdateState()
        _logMessage = ""
        BackupText.Visibility = Visibility.Collapsed
        _tree.ClearRows()
        BuildDetails()
        ShowOverview()
        ShowThemeChoice()
        ShowDriverState()
        ShowStatus()
        ShowHudTexts()
        ShowAlertTexts()
        ShowPage()
    End Sub

    Private Sub Interval_Checked(sender As Object, e As RoutedEventArgs)
        Dim milliseconds = CInt(DirectCast(sender, RadioButton).Tag)
        If milliseconds = _settings.IntervalMilliseconds Then Return
        _settings.IntervalMilliseconds = milliseconds
        _settings.Save()
    End Sub

    Private Sub GraphMinutes_Checked(sender As Object, e As RoutedEventArgs)
        If Not _isReady Then Return
        _settings.GraphMinutes = CInt(DirectCast(sender, RadioButton).Tag)
        Sparkline.Window = TimeSpan.FromMinutes(_settings.GraphMinutes)
        SaveSoon()
    End Sub

    Private Sub ShowRecordingChoice()
        RecordingToggle.IsChecked = _settings.ShowsRecording
        LoggingNav.Visibility = VisibleIf(_settings.ShowsRecording)
        ' Without its page a running recording could not be stopped anymore.
        If Not _settings.ShowsRecording AndAlso _logger.IsRunning Then Log_Click(Me, New RoutedEventArgs())
    End Sub

    Private Sub Recording_Click(sender As Object, e As RoutedEventArgs)
        _settings.ShowsRecording = RecordingToggle.IsChecked.GetValueOrDefault()
        ShowRecordingChoice()
        SaveSoon()
    End Sub

    Private Sub StartPage_Checked(sender As Object, e As RoutedEventArgs)
        If Not _isReady Then Return
        _settings.StartPage = CStr(DirectCast(sender, RadioButton).Tag)
        SaveSoon()
    End Sub

    Private Sub OpenStartPage()
        Dim page = If(_settings.StartPage = AppSettings.LastOpenPage, _settings.LastPage, _settings.StartPage)
        Dim entry = FindNavigation(RootGrid).FirstOrDefault(Function(button) CStr(button.Tag) = page AndAlso button.Visibility = Visibility.Visible)
        If entry Is Nothing Then entry = DashboardNav
        entry.IsChecked = True
    End Sub

    Private Shared Function FindNavigation(parent As DependencyObject) As IEnumerable(Of RadioButton)
        Return LogicalTreeHelper.GetChildren(parent).OfType(Of DependencyObject)().SelectMany(
            Function(child)
                Dim button = TryCast(child, RadioButton)
                Return If(button IsNot Nothing AndAlso button.GroupName = NavigationGroup, {button}, FindNavigation(child))
            End Function)
    End Function

    ' ----- Window -----

    Private Sub WindowOptions_Click(sender As Object, e As RoutedEventArgs)
        _settings.RemembersWindow = RememberWindowToggle.IsChecked.GetValueOrDefault()
        _settings.AlwaysOnTop = AlwaysOnTopToggle.IsChecked.GetValueOrDefault()
        Topmost = _settings.AlwaysOnTop
        SaveSoon()
    End Sub

    Private Sub RestoreWindow()
        Dim place = _settings.Window
        If Not _settings.RemembersWindow OrElse place Is Nothing Then Return
        Dim screens As New Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight)
        Width = Math.Clamp(place.Width, MinWidth, Math.Max(MinWidth, screens.Width))
        Height = Math.Clamp(place.Height, MinHeight, Math.Max(MinHeight, screens.Height))
        ' A monitor may have been unplugged. The title bar has to be within reach, otherwise the window opens in the center.
        Dim titleBar As New Rect(place.Left + 60, place.Top + 5, Math.Max(1, Width - 120), 25)
        If Rect.Intersect(screens, titleBar) = titleBar Then
            WindowStartupLocation = WindowStartupLocation.Manual
            Left = place.Left
            Top = place.Top
        End If
        If Not place.IsMaximized Then Return
        WindowState = WindowState.Maximized
        _stateBeforeTray = WindowState.Maximized
        FitToState()
    End Sub

    Private Sub RememberWindow()
        ' Empty if the window was never shown because it stayed in the tray.
        Dim bounds = RestoreBounds
        If Not _settings.RemembersWindow OrElse bounds.IsEmpty OrElse Not Double.IsFinite(bounds.Left) OrElse Not Double.IsFinite(bounds.Top) Then Return
        Dim isMaximized = If(WindowState = WindowState.Minimized, _stateBeforeTray, WindowState) = WindowState.Maximized
        _settings.Window = New WindowPlace() With {.Left = bounds.Left, .Top = bounds.Top, .Width = bounds.Width, .Height = bounds.Height, .IsMaximized = isMaximized}
        SaveSoon()
    End Sub

    ' ----- Drivers -----

    Private Sub ShowDriverState()
        _driverState = HardwareService.GetDriverState()
        Dim isReady = _driverState = DriverState.Ready
        If Not _neededDriverAtStart.HasValue Then _neededDriverAtStart = Not isReady
        DriverVersion.Text = HardwareService.GetDriverVersion()
        DriverText.Text = Strings.T("Driver." & _driverState.ToString())
        DriverDot.SetResourceReference(Shapes.Shape.FillProperty, If(isReady, "SuccessBrush", "WarningBrush"))
        DriverHelp.Visibility = VisibleIf(Not isReady)
        DriverRestart.Visibility = VisibleIf(isReady AndAlso _neededDriverAtStart.Value)
        DriverNoticeTitle.Text = DriverText.Text
        ShowDriverNotice()
        ShowFrameMeterState()
    End Sub

    ''' <summary>The notice above all pages. The settings have their own card for it.</summary>
    Private Sub ShowDriverNotice()
        DriverNotice.Visibility = VisibleIf(_driverState <> DriverState.Ready AndAlso _query.Page <> "Settings")
    End Sub

    Private Sub CheckDrivers_Click(sender As Object, e As RoutedEventArgs)
        ShowDriverState()
    End Sub

    Private Sub GetDriver_Click(sender As Object, e As RoutedEventArgs)
        OpenLink(DriverDownloadUrl)
    End Sub

    Private Sub Restart_Click(sender As Object, e As RoutedEventArgs)
        RestartApp()
    End Sub

    Private Sub RestartApp()
        _restarts = True
        ExitApp()
    End Sub

    ' ----- Backup and reset -----

    Private Sub BackupSave_Click(sender As Object, e As RoutedEventArgs)
        Dim dialog As New SaveFileDialog() With {.Filter = "JSON|*.json", .FileName = $"PCPeek {Date.Now:yyyy-MM-dd}.json"}
        If dialog.ShowDialog(Me).GetValueOrDefault() Then SaveBackup(dialog.FileName)
    End Sub

    Private Sub SaveBackup(file As String)
        Try
            _settings.WriteBackup(file)
            ShowBackupText(Strings.T("Set.BackupSaved", file))
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            ShowBackupText(ex.Message)
        End Try
    End Sub

    Private Sub BackupLoad_Click(sender As Object, e As RoutedEventArgs)
        Dim dialog As New OpenFileDialog() With {.Filter = "JSON|*.json"}
        If Not dialog.ShowDialog(Me).GetValueOrDefault() Then Return
        If Views.AskWindow.Ask(Me, Strings.T("Set.BackupAsk"), Strings.T("Set.BackupQuestion"), Strings.T("Set.BackupUse"), Strings.T("Update.Cancel")) = 0 Then LoadBackup(dialog.FileName)
    End Sub

    ''' <summary>Takes over a backup. Everything in the window depends on the settings, so the app starts again.</summary>
    Private Sub LoadBackup(file As String)
        Try
            Dim loaded = AppSettings.ReadBackup(file)
            If loaded Is Nothing Then
                ShowBackupText(Strings.T("Set.BackupWrong"))
                Return
            End If
            loaded.Save()
            _keepsSettingsFile = True
            RestartApp()
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            ShowBackupText(ex.Message)
        End Try
    End Sub

    Private Sub ShowBackupText(text As String)
        BackupText.Text = text
        BackupText.Visibility = Visibility.Visible
    End Sub

    Private Sub ResetSettings_Click(sender As Object, e As RoutedEventArgs)
        If Views.AskWindow.Ask(Me, Strings.T("Set.ResetAsk"), Strings.T("Set.ResetQuestion"), Strings.T("Set.Reset"), Strings.T("Update.Cancel")) = 0 Then ResetSettings()
    End Sub

    Private Sub ResetSettings()
        _settings.ResetOptions()
        HeatColors.Settings = _settings.Heat
        ' Otherwise every control that changes here would count as a click.
        _isReady = False
        ShowSettings()
        ShowColorSettings()
        ShowTraySettings()
        _isReady = True
        _settings.Save()
        ApplyColors()
    End Sub
End Class
