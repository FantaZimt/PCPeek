Imports System.Runtime.InteropServices
Imports PCPeek.Models
Imports PCPeek.Services

' Game reports: notices when a game starts, collects values while it runs and shows a summary afterwards.
Partial Class MainWindow
    ' Long enough to skip programs that are only in front for a moment.
    Private Const SecondsUntilStart As Double = 5
    ' A short look into the menu of a game is not worth a report.
    Private Const ShortestAutomaticSeconds As Double = 120
    Private Const ShortestManualSeconds As Double = 10
    ' After standby the time since the last measurement is not playing time.
    Private Const LongestGap As Double = 10

    Private _gameReports As GameReports
    Private _session As GameSession
    Private _limits As GameLimits
    Private _isWaitingForGame As Boolean
    Private _lastTrackedAt As Date
    Private _shownReport As GameReport
    Private _gameMessage As String = ""

    ' The program in front. Path and name are only looked up when it changes.
    Private _frontId As Integer
    Private _frontPath As String = ""
    Private _frontSeconds As Double
    ' Recording was stopped by hand. Without this the automatic would start again at once.
    Private _stoppedId As Integer
    Private _knownGames As New HashSet(Of String)()

    Private Sub SetUpGames()
        ReportAutomaticToggle.IsChecked = _settings.ReportsAutomatically
        ReportPopupToggle.IsChecked = _settings.ReportPopup
    End Sub

    ' ----- Noticing games -----

    ''' <summary>Called with every measurement.</summary>
    Private Sub TrackGame()
        Dim now = Date.UtcNow
        Dim seconds = Math.Clamp((now - _lastTrackedAt).TotalSeconds, 0, LongestGap)
        _lastTrackedAt = now
        If _session Is Nothing AndAlso Not _settings.ReportsAutomatically AndAlso Not _isWaitingForGame Then
            _frontId = 0
            Return
        End If
        Dim frontId = NativeMethods.GetForegroundProcessId()
        If _session IsNot Nothing Then
            If Not NativeMethods.IsProcessRunning(_session.ProcessId) Then
                FinishGame()
            Else
                Dim isInFront = frontId = _session.ProcessId
                _session.Frames.IsPaused = Not isInFront
                If isInFront Then _session.Add(_snapshot, _limits.Read(_readings), seconds)
            End If
        End If
        LookForGame(frontId, seconds)
        ShowGameState()
    End Sub

    Private Sub LookForGame(frontId As Integer, seconds As Double)
        ' A report started by hand goes on until it is stopped by hand or the game ends.
        If _session IsNot Nothing AndAlso Not _session.IsAutomatic Then Return
        If frontId <> _frontId Then
            _frontId = frontId
            _frontSeconds = 0
            _frontPath = If(frontId = 0 OrElse frontId = Environment.ProcessId, "", NativeMethods.GetProcessPath(frontId))
            If _frontPath <> "" Then _knownGames = GameFinder.ReadKnownGames()
            Return
        End If
        If _frontPath = "" OrElse (_session IsNot Nothing AndAlso _session.ProcessId = frontId) Then Return
        If frontId = _stoppedId AndAlso Not _isWaitingForGame Then Return
        Dim isWanted = If(_isWaitingForGame, GameFinder.IsProgram(_frontPath),
                          GameFinder.IsGame(_frontPath, NativeMethods.IsForegroundFullscreen(), _snapshot.Find("auto:gpu.load")?.Value, _knownGames))
        _frontSeconds = If(isWanted, _frontSeconds + seconds, 0)
        If _frontSeconds < SecondsUntilStart Then Return
        ' For example a launcher that stays open behind the game it has started.
        If _session IsNot Nothing Then FinishGame()
        StartGame(frontId, GameFinder.GetName(_frontPath), Not _isWaitingForGame)
    End Sub

    Private Sub StartGame(processId As Integer, name As String, isAutomatic As Boolean)
        _isWaitingForGame = False
        _gameMessage = ""
        _frontSeconds = 0
        _session = New GameSession(processId, name, Date.Now, isAutomatic)
        _limits = New GameLimits(_facts.FindGraphics(SensorPicker.MainGpu(_readings).FirstOrDefault()?.Hardware)?.Name)
        _frameMeter.Record = _session.Frames
        If _settings.ReportPopup Then ShowInformation(New AlertMessage() With {.IsInformation = True, .Title = name, .Detail = Strings.T("Report.Started")})
    End Sub

    Private Sub ShowInformation(message As AlertMessage)
        If _alertWindow Is Nothing Then _alertWindow = New Views.AlertWindow()
        _alertWindow.ShowMessages({message})
    End Sub

    ''' <summary>Creates the report, unless the game was only open for a moment.</summary>
    Private Sub FinishGame()
        Dim session = _session
        If session Is Nothing Then Return
        _session = Nothing
        _frameMeter.Record = Nothing
        _limits.Dispose()
        If IsTooShort(session) Then
            _gameMessage = Strings.T("Report.TooShort", session.Name)
            Return
        End If
        Dim report = session.CreateReport()
        Dim problem = GetReports().Add(report)
        _gameMessage = If(problem = "", "", Strings.T("Report.NotSaved", problem))
        _shownReport = report
        If _settings.ReportPopup AndAlso Not _closing.IsCancellationRequested Then AnnounceReport(report)
        If GamesPanel.Visibility = Visibility.Visible Then ShowReports()
    End Sub

    Private Shared Function IsTooShort(session As GameSession) As Boolean
        Return session.PlayedSeconds < If(session.IsAutomatic, ShortestAutomaticSeconds, ShortestManualSeconds)
    End Function

    Private Sub AnnounceReport(report As GameReport)
        Dim temperature = report.Find("gpu.temperature")
        Dim hasFps = report.AverageFps.HasValue
        ' Both would not fit on the card.
        Dim parts = {BenchmarkHistory.FormatTime(TimeSpan.FromSeconds(report.PlayedSeconds)),
                     If(hasFps OrElse temperature Is Nothing, "", $"GPU max. {GameVerdict.FormatValue("gpu.temperature", temperature.Highest)}")}
        ShowInformation(New AlertMessage() With {
            .IsInformation = True, .Title = report.Game, .Detail = $"{Strings.T("Report.Ready")}  ·  {String.Join("  ·  ", parts.Where(Function(part) part <> ""))}",
            .Value = If(hasFps, $"{report.AverageFps.Value:N0} FPS", "")})
    End Sub

    ' ----- Page -----

    Private Function GetReports() As GameReports
        If _gameReports Is Nothing Then _gameReports = New GameReports()
        Return _gameReports
    End Function

    Private Sub OpenGames()
        ShowGameState()
        ShowReports()
    End Sub

    Private Sub ShowGameState()
        SidebarGame.Visibility = VisibleIf(_session IsNot Nothing)
        If GamesPanel.Visibility <> Visibility.Visible Then Return
        Dim state = If(_session IsNot Nothing, "Running", If(_isWaitingForGame, "Waiting", If(_settings.ReportsAutomatically, "Automatic", "Off")))
        GameStateTitle.Text = If(_session Is Nothing, Strings.T("Report.State." & state), Strings.T("Report.State.Running", _session.Name, BenchmarkHistory.FormatTime(TimeSpan.FromSeconds(_session.PlayedSeconds))))
        GameStateHint.Text = If(_gameMessage <> "", _gameMessage, Strings.T("Report.Hint." & state))
        GameStateDot.SetResourceReference(Shapes.Shape.FillProperty, If(_session IsNot Nothing, "AccentBrush", If(state = "Off", "StrongLineBrush", "SuccessBrush")))
        GameButton.Content = Strings.T("Report.Button." & If(state = "Automatic", "Off", state))
        GamesMissing.Visibility = VisibleIf(_frameMeter.State = FrameMeterState.NotInstalled)
    End Sub

    Private Sub ShowReports()
        Dim reports = GetReports()
        If _shownReport Is Nothing OrElse Not reports.Items.Contains(_shownReport) Then _shownReport = reports.Items.FirstOrDefault()
        ReportList.Children.Clear()
        For Each report In reports.Items
            ReportList.Children.Add(CreateReportEntry(report))
        Next
        Dim hasReports = reports.Items.Count > 0
        ReportsEmpty.Visibility = VisibleIf(Not hasReports)
        ReportsArea.Visibility = VisibleIf(hasReports)
        ShowReport()
    End Sub

    Private Function CreateReportEntry(report As GameReport) As RadioButton
        Dim title As New TextBlock() With {.Text = report.Game, .FontWeight = FontWeights.SemiBold, .TextTrimming = TextTrimming.CharacterEllipsis}
        Dim fps As New TextBlock() With {
            .Text = If(report.AverageFps.HasValue, $"{report.AverageFps.Value:N0} FPS", ""), .FontSize = 12, .Margin = New Thickness(8, 0, 0, 0), .VerticalAlignment = VerticalAlignment.Center}
        fps.SetResourceReference(TextBlock.ForegroundProperty, "SoftTextBrush")
        DockPanel.SetDock(fps, Dock.Right)
        Dim firstLine As New DockPanel()
        firstLine.Children.Add(fps)
        firstLine.Children.Add(title)
        Dim details As New TextBlock() With {
            .Text = $"{report.StartedAt:g}  ·  {BenchmarkHistory.FormatTime(TimeSpan.FromSeconds(report.PlayedSeconds))}",
            .FontSize = 11, .Margin = New Thickness(0, 2, 0, 0), .TextTrimming = TextTrimming.CharacterEllipsis}
        details.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush")
        Dim content As New StackPanel()
        content.Children.Add(firstLine)
        content.Children.Add(details)
        Dim entry As New RadioButton() With {.Style = DirectCast(FindResource("NavButton"), Style), .GroupName = "Report", .Content = content, .IsChecked = report Is _shownReport}
        Automation.AutomationProperties.SetName(entry, $"{report.Game}, {details.Text}, {fps.Text}")
        AddHandler entry.Checked, Sub()
                                      _shownReport = report
                                      ShowReport()
                                  End Sub
        Return entry
    End Function

    Private Sub ShowReport()
        ReportDelete.Content = Strings.T("Report.Delete")
        ReportDelete.Tag = Nothing
        ReportCopy.Content = Strings.T("Report.Copy")
        If _shownReport Is Nothing Then Return
        ReportTitle.Text = _shownReport.Game
        ReportDate.Text = $"{_shownReport.StartedAt:g}  ·  {Strings.T("Report.Played")} {BenchmarkHistory.FormatTime(TimeSpan.FromSeconds(_shownReport.PlayedSeconds))}"
        ReportContent.Show(_shownReport, GetReports().FindPrevious(_shownReport))
        ReportScroll.ScrollToTop()
    End Sub

    ' ----- Buttons -----

    Private Sub Game_Click(sender As Object, e As RoutedEventArgs)
        If _session IsNot Nothing Then
            _stoppedId = _session.ProcessId
            FinishGame()
        Else
            _isWaitingForGame = Not _isWaitingForGame
            _gameMessage = ""
            _frontId = 0
        End If
        ShowGameState()
    End Sub

    Private Sub ReportOptions_Click(sender As Object, e As RoutedEventArgs)
        _settings.ReportsAutomatically = ReportAutomaticToggle.IsChecked.GetValueOrDefault()
        _settings.ReportPopup = ReportPopupToggle.IsChecked.GetValueOrDefault()
        _gameMessage = ""
        SaveSoon()
        ShowGameState()
    End Sub

    Private Sub ReportCopy_Click(sender As Object, e As RoutedEventArgs)
        If _shownReport Is Nothing Then Return
        Try
            Clipboard.SetText(GameVerdict.Describe(_shownReport))
            ReportCopy.Content = Strings.T("Info.Copied")
        Catch ex As ExternalException
            ' Another program is using the clipboard at this moment.
            ReportCopy.Content = Strings.T("Info.CopyFailed")
        End Try
    End Sub

    ' The first click only asks.
    Private Sub ReportDelete_Click(sender As Object, e As RoutedEventArgs)
        If _shownReport Is Nothing Then Return
        If ReportDelete.Tag Is Nothing Then
            ReportDelete.Tag = "asked"
            ReportDelete.Content = Strings.T("Report.DeleteSure")
            Return
        End If
        GetReports().Remove(_shownReport)
        ShowReports()
    End Sub
End Class
