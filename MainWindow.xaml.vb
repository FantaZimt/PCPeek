Imports System.Collections.ObjectModel
Imports System.Threading
Imports PCPeek.Models
Imports PCPeek.Services
Imports PCPeek.Views

' Reading sensors, navigation and window frame.
' Other parts: MainWindow.Table.vb (sensor table), MainWindow.SensorCard.vb (graph above it),
' MainWindow.Logging.vb (recording), MainWindow.Options.vb (settings),
' MainWindow.Hud.vb and MainWindow.HudColors.vb (overlay), MainWindow.Alerts.vb (warnings),
' MainWindow.Drives.vb (SMART values), MainWindow.Frames.vb (FPS and latency),
' MainWindow.Benchmarks.vb, MainWindow.Tray.vb,
' MainWindow.Overview.vb (big tiles and preview),
' MainWindow.Detail.vb (page behind each tile),
' MainWindow.Notices.vb (what is wrong, at the top of these pages),
' MainWindow.Colors.vb (own theme, card colors, colored numbers),
' MainWindow.Marks.vb (rows and columns in own colors),
' MainWindow.Games.vb (game reports),
' MainWindow.Info.vb (version, this PC and software in use, part of the settings)
' and MainWindow.Self.vb (what the app itself uses).
Class MainWindow
    Private Enum EngineState
        Starting
        Live
        Retrying
        Failed
    End Enum

    Private Const NavigationGroup As String = "Navigation"
    Private Const LowWindow As Double = 835

    Private ReadOnly _hardwareService As New HardwareService()
    ' Finding the hardware takes a while, so it already runs while the window is being built.
    Private ReadOnly _findingHardware As Task(Of HardwareFacts) = Task.Run(AddressOf FindHardware)
    Private ReadOnly _firstReading As Task(Of List(Of SensorReading)) = ReadFirstAsync()
    Private ReadOnly _settings As AppSettings = AppSettings.Load()
    Private ReadOnly _closing As New CancellationTokenSource()

    Private _engineState As EngineState = EngineState.Starting
    Private _errorText As String = ""
    ' For everything that rarely changes: drives, network addresses and the connection of the graphics card.
    Private Shared ReadOnly DriveCheckInterval As TimeSpan = TimeSpan.FromMinutes(1)
    Private _facts As New HardwareFacts()
    Private _drivesCheckedAt As Date
    Private _readings As New List(Of SensorReading)()
    Private _snapshot As New MetricSnapshot(Array.Empty(Of SensorReading)())
    Private _isReady As Boolean

    Public Sub New()
        ' Before the window is built, so it never shows the wrong language or color.
        Appearance.ApplyLanguage(_settings.Language)
        HeatColors.Settings = _settings.Heat
        _settings.FollowWindows(IsWindowsLight())
        PutColorsOnScreen()
        InitializeComponent()
        RestoreWindow()

        _query.ShowInactive = _settings.ShowInactive
        GroupList.ItemsSource = _groups
        SensorList.ItemsSource = _rows
        SetUpSettings()
        SetUpOverview()
        SetUpColors()
        SetUpMarks()
        SetUpHud()
        SetUpAlerts()
        SetUpSelfUsage()
        SetUpGames()
        StorageSensorsChoice.IsChecked = True
        AllKinds.IsChecked = True
        HardwareToggle.IsChecked = _settings.ShowsHardwareMenu
        OpenStartPage()

        _isReady = True
        ShowPage()
        ShowStatus()
    End Sub

    Protected Overrides Sub OnClosed(e As EventArgs)
        _closing.Cancel()
        SaveNow()
        FinishGame()
        StopBenchmark()
        _tray?.Dispose()
        CloseHud()
        _logger.Dispose()
        _hardwareService.Dispose()
        MyBase.OnClosed(e)
        If _installer IsNot Nothing Then
            DirectCast(Application.Current, Application).StartUpdated(_installer, _wasHidden)
        ElseIf _restarts Then
            DirectCast(Application.Current, Application).StartAgain()
        End If
        ' Also ends the app if the window was never shown because it stayed in the tray.
        Application.Current.Shutdown()
    End Sub

    ' ----- Reading sensors -----

    Private Function FindHardware() As HardwareFacts
        _hardwareService.Start()
        Return _hardwareService.GetFacts()
    End Function

    Private Async Function ReadFirstAsync() As Task(Of List(Of SensorReading))
        Await _findingHardware.ConfigureAwait(False)
        Return _hardwareService.Read()
    End Function

    Private Async Function MonitorAsync() As Task
        Try
            _facts = Await _findingHardware
        Catch ex As Exception
            If _closing.IsCancellationRequested Then Return
            _errorText = ex.Message
            SetEngineState(EngineState.Failed)
            Return
        End Try

        Dim early = _firstReading
        Do Until _closing.IsCancellationRequested
            Try
                Dim reading = If(early, Task.Run(Function() _hardwareService.Read()))
                early = Nothing
                Dim readings = Await reading
                If _closing.IsCancellationRequested Then Return
                If Date.UtcNow - _drivesCheckedAt >= DriveCheckInterval Then
                    _facts.Drives = Await Task.Run(Function() _hardwareService.ReadDrives())
                    _facts.Networks = Await Task.Run(AddressOf NetworkReader.Read)
                    _facts.RefreshGraphics(Await Task.Run(AddressOf HardwareService.ReadGraphics))
                    _drivesCheckedAt = Date.UtcNow
                    If _closing.IsCancellationRequested Then Return
                End If
                TakeReadings(readings)
                If SmartPanel.IsVisible Then Await ShowDrivesAsync()
            Catch ex As Exception
                If _closing.IsCancellationRequested Then Return
                _errorText = ex.Message
                SetEngineState(EngineState.Retrying)
            End Try

            Try
                Await Task.Delay(_settings.IntervalMilliseconds, _closing.Token)
            Catch ex As OperationCanceledException
                Return
            End Try
        Loop
    End Function

    Private Sub TakeReadings(readings As List(Of SensorReading))
        _readings = readings
        UpdateTable(readings)
        ColorTable()
        UpdateDetails(readings)
        ShowOverview()
        UpdateFrameMeter()
        _frames = _frameMeter.Read(NativeMethods.GetForegroundProcessId())
        UpdateSync()
        _snapshot = New MetricSnapshot(readings, _frames, _facts.Sync)
        TrackGame()
        ContinueWaitingUpdate(AddressOf UpdateSource.LoadAsync)
        CheckAlerts()
        SampleBenchmark()
        ShowHudValues(True)
        ShowTrayTip()
        WriteLog(readings)
        _canReset = True
        SetEngineState(EngineState.Live)
    End Sub

    Private Sub SetEngineState(state As EngineState)
        _engineState = state
        ShowStatus()
        ShowTableText()
    End Sub

    Private Sub ShowStatus()
        Dim text As String
        Dim brushKey As String
        Select Case _engineState
            Case EngineState.Live
                text = Strings.T("Status.Live", _sensorsById.Count)
                brushKey = "SuccessBrush"
            Case EngineState.Failed
                text = Strings.T("Status.Failed")
                brushKey = "ErrorBrush"
            Case EngineState.Retrying
                text = Strings.T("Status.Retrying")
                brushKey = "ErrorBrush"
            Case Else
                text = Strings.T("Status.Starting")
                brushKey = "WarningBrush"
        End Select
        SidebarStatus.Text = "●  " & text
        SidebarStatus.SetResourceReference(TextBlock.ForegroundProperty, brushKey)
        HeaderStatus.Text = "●  " & text.ToUpperInvariant()
        HeaderStatus.SetResourceReference(TextBlock.ForegroundProperty, brushKey)
    End Sub

    ' ----- Navigation -----

    Private Sub Navigation_Checked(sender As Object, e As RoutedEventArgs)
        _detailPage = ""
        _query.Page = CStr(DirectCast(sender, RadioButton).Tag)
        ' The open page must be visible in the menu, also when it was opened from the overview.
        HardwareToggle.Tag = _query.Category.HasValue
        If _query.Category.HasValue Then HardwareToggle.IsChecked = True
        If _isReady Then
            _settings.LastPage = _query.Page
            If _settings.StartPage = AppSettings.LastOpenPage Then SaveSoon()
        End If
        ShowPage()
    End Sub

    Private Sub HardwareToggle_Click(sender As Object, e As RoutedEventArgs)
        ' Opening the group is not a click on one of its pages.
        e.Handled = True
        _settings.ShowsHardwareMenu = HardwareToggle.IsChecked.GetValueOrDefault()
        SaveSoon()
    End Sub

    Private Sub ShowPage()
        If Not _isReady Then Return
        Dim page = _query.Page
        Dim isDetail = _detailPage <> ""
        Dim isDashboard = page = TreeQuery.Dashboard AndAlso Not isDetail
        Dim isLogging = page = "Logging"
        Dim isSettings = page = "Settings"
        Dim isHud = page = "Hud"
        Dim isAlerts = page = "Alerts"
        Dim isBenchmark = page = "Benchmark"
        Dim isGames = page = "Games"
        Dim isTable = Not isDashboard AndAlso Not isBenchmark AndAlso Not isGames AndAlso Not isLogging AndAlso Not isSettings AndAlso Not isHud AndAlso Not isAlerts AndAlso Not isDetail
        Dim isStorage = page = "Storage" AndAlso Not isDetail
        Dim isSmart = isStorage AndAlso StorageSmartChoice.IsChecked.GetValueOrDefault()
        If isSmart Then isTable = False

        PageTitle.Text = Strings.T("Page." & If(isDetail, _detailPage, page))
        PageSubtitle.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush")
        PageSubtitle.Text = Strings.T("Sub." & If(_query.Category.HasValue, "Category", page))

        HidePreview(False)
        OverviewPanel.Visibility = VisibleIf(isDashboard)
        KindFilters.Visibility = VisibleIf(page = TreeQuery.AllSensors)
        SensorPanel.Visibility = VisibleIf(isTable)
        StorageViews.Visibility = VisibleIf(isStorage)
        SmartPanel.Visibility = VisibleIf(isSmart)
        DetailPanel.Visibility = VisibleIf(isDetail)
        DetailBack.Visibility = VisibleIf(isDetail)
        Dim isFromOverview = page = TreeQuery.Dashboard
        DetailBack.Content = Strings.T(If(isFromOverview, "Detail.Back", "Detail.BackSensors"))
        DetailBack.ToolTip = Strings.T(If(isFromOverview, "Detail.BackHint", "Detail.BackSensorsHint"))
        DetailSensors.Visibility = VisibleIf(isDetail AndAlso isFromOverview)
        MoreDetails.Visibility = VisibleIf(Not isDetail AndAlso DetailBuilder.AllPages.Contains(page))
        GamesPanel.Visibility = VisibleIf(isGames)
        BenchmarkPanel.Visibility = VisibleIf(isBenchmark)
        HudPanel.Visibility = VisibleIf(isHud)
        AlertsPanel.Visibility = VisibleIf(isAlerts)
        LoggingPanel.Visibility = VisibleIf(isLogging)
        SettingsPanel.Visibility = VisibleIf(isSettings)

        If isDashboard Then ShowOverview()
        If isDetail Then OpenDetail()
        If isTable Then RebuildTable(True)
        If isLogging Then ShowLogState()
        If isSmart Then OpenDrives()
        If isBenchmark Then OpenBenchmarks()
        If isGames Then OpenGames()
        If isSettings Then
            ShowDriverState()
            OpenInfo()
            OpenChangelog()
        End If
        ShowDriverNotice()
        ShowUpdateNotice()
        If isHud Then ShowMonitorChoices()
        ' The HUD can only be dragged while its page is open, otherwise it would block clicks in a game.
        If Not isHud Then StopMovingHud()
    End Sub

    Protected Overrides Sub OnRenderSizeChanged(sizeInfo As SizeChangedInfo)
        MyBase.OnRenderSizeChanged(sizeInfo)
        FitMenu()
    End Sub

    ' In a low window the entries move closer together instead of disappearing behind a scroll bar.
    Private Sub FitMenu()
        Dim padding As New Thickness(14, If(ActualHeight < LowWindow, 4, 7), 14, If(ActualHeight < LowWindow, 4, 7))
        If Not padding.Equals(Resources("NavPadding")) Then Resources("NavPadding") = padding
    End Sub

    Private Shared Function VisibleIf(condition As Boolean) As Visibility
        Return If(condition, Visibility.Visible, Visibility.Collapsed)
    End Function

    ' ----- Title bar -----

    Private Sub Minimize_Click(sender As Object, e As RoutedEventArgs)
        SystemCommands.MinimizeWindow(Me)
    End Sub

    Private Sub Maximize_Click(sender As Object, e As RoutedEventArgs)
        If WindowState = WindowState.Maximized Then
            SystemCommands.RestoreWindow(Me)
        Else
            SystemCommands.MaximizeWindow(Me)
        End If
    End Sub

    Private Sub Close_Click(sender As Object, e As RoutedEventArgs)
        SystemCommands.CloseWindow(Me)
    End Sub

    Protected Overrides Sub OnStateChanged(e As EventArgs)
        MyBase.OnStateChanged(e)
        HideIfMinimized()
        FitToState()
    End Sub

    Private Sub FitToState()
        Dim isMaximized = WindowState = WindowState.Maximized
        ' Windows places a maximized window slightly beyond the screen edge; the margin brings the content back.
        RootGrid.Margin = New Thickness(If(isMaximized, 8, 0))
        MaximizeButton.Content = CStr(If(isMaximized, ChrW(&HE923), ChrW(&HE922)))
        MaximizeButton.SetResourceReference(ToolTipProperty, If(isMaximized, "Window.Restore", "Window.Maximize"))
    End Sub
End Class
