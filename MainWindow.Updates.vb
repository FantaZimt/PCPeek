Imports System.Threading
Imports System.Windows.Media.Animation
Imports System.Windows.Threading
Imports PCPeek.Models
Imports PCPeek.Services

' New versions: the check after the start or on a click, and everything that points to an update.
Partial Class MainWindow
    ' Right after sign-in there may be no connection yet, so a failed check is repeated twice.
    Private Shared ReadOnly UpdateDelays As TimeSpan() = {TimeSpan.FromSeconds(5), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5)}

    Private _updateState As UpdateState
    Private _latestVersion As Version
    ''' <summary>"Later" was clicked. The notice comes back after the next start.</summary>
    Private _isUpdatePostponed As Boolean
    ''' <summary>Nothing unless an update is being loaded.</summary>
    Private _loading As CancellationTokenSource
    Private _loadedPercent As Integer
    Private _updateProblem As UpdateProblem
    ' After the game. A short pause follows, in case the game is only restarted, and so the report can be seen.
    Private Shared ReadOnly PauseAfterGame As TimeSpan = TimeSpan.FromSeconds(30)
    ''' <summary>What the update waits for: Game, Busy or Soon. Empty if it does not wait.</summary>
    Private _waitsFor As String = ""
    Private _waitingGameId As Integer
    Private _gameEndedAt As Date
    ''' <summary>Unpacked and checked. The files are exchanged when the window has closed.</summary>
    Private _installer As UpdateInstaller
    ''' <summary>Runs while the check mark in the sidebar tells that there is nothing new.</summary>
    Private _checkMark As DispatcherTimer

    ''' <summary>The automatic check. It stays silent unless there is something new.</summary>
    Private Async Function CheckAfterStartAsync(delays As IEnumerable(Of TimeSpan), ask As Func(Of Task(Of Version))) As Task
        For Each delay In delays
            Try
                Await Task.Delay(delay, _closing.Token)
            Catch ex As TaskCanceledException
                Return
            End Try
            ' A click on the button may have been faster.
            If Not _settings.ChecksForUpdates OrElse _updateState <> UpdateState.Unknown Then Return
            Dim latest = Await ask()
            If _closing.IsCancellationRequested OrElse _updateState <> UpdateState.Unknown Then Return
            If latest Is Nothing Then Continue For
            TakeOverResult(latest)
            AnnounceUpdate()
            Return
        Next
    End Function

    Private Sub TakeOverResult(latest As Version)
        _latestVersion = latest
        _updateState = UpdateChecker.Compare(latest)
        _updateProblem = UpdateProblem.None
        ShowUpdateState()
    End Sub

    ''' <summary>While the window is hidden in the tray, a small card tells about the update, once for each version.</summary>
    Private Sub AnnounceUpdate()
        If _updateState <> UpdateState.Available OrElse IsVisible OrElse _settings.AnnouncedVersion = _latestVersion.ToString() Then Return
        _settings.AnnouncedVersion = _latestVersion.ToString()
        SaveSoon()
        ShowInformation(New AlertMessage() With {
            .IsInformation = True, .Symbol = ChrW(&HE896), .Title = Strings.T("Update.New", _latestVersion), .Detail = Strings.T("Update.TrayHint")})
    End Sub

    Private Sub ShowUpdateState()
        Dim isLoading = _loading IsNot Nothing
        Dim isAvailable = _updateState = UpdateState.Available
        ' Nobody should be sent to a file that did not pass the check.
        Dim isUntrusted = _updateProblem = UpdateProblem.Untrusted
        Dim canCancel = isLoading OrElse _waitsFor <> ""
        Dim isOffered = isAvailable AndAlso Not canCancel AndAlso Not isUntrusted
        Dim progress = DescribeProgress()
        UpdateText.Text = If(progress <> "", progress, Strings.T("Update." & _updateState.ToString(), If(_latestVersion?.ToString(), ""), AboutInfo.AppVersion))
        UpdateButton.IsEnabled = _updateState <> UpdateState.Checking AndAlso Not canCancel
        UpdateToggle.IsChecked = _settings.ChecksForUpdates
        CheckChoice(UpdateChoices, If(_settings.InstallsUpdates, "Install", "Download"))
        Dim action = Strings.T(If(InstallsOnClick(), "Update.Install", "Update.Download"))
        UpdateDownload.Content = action
        UpdateDownload.Visibility = VisibleIf(isOffered)
        UpdateNoticeButton.Content = action
        UpdateNoticeButton.Visibility = VisibleIf(isOffered)
        UpdateNoticeLater.Content = Strings.T(If(canCancel, "Update.Cancel", If(isUntrusted, "Update.Understood", "Update.Later")))
        UpdateCancel.Visibility = VisibleIf(canCancel)
        SidebarUpdate.Visibility = VisibleIf(isAvailable)
        If isAvailable Then
            SidebarUpdateText.Text = DescribeUpdate()
            UpdateNoticeTitle.Text = Strings.T(If(isUntrusted, "Update.Warning", "Update.New"), _latestVersion)
            UpdateNoticeText.Text = If(progress <> "", progress, Strings.T("Update.Notice", AboutInfo.AppVersion))
        End If
        ShowSidebarCheck()
        ShowUpdateWarning(isUntrusted)
        ShowUpdateNotice()
    End Sub

    ''' <summary>Version and symbol in the system status: turns while checking, then shows the result.</summary>
    Private Sub ShowSidebarCheck()
        Dim isChecking = _updateState = UpdateState.Checking
        Dim isConfirmed = _updateState = UpdateState.UpToDate AndAlso _checkMark IsNot Nothing
        Dim hasFailed = _updateState = UpdateState.Failed
        SidebarVersion.Text = AboutInfo.AppVersion
        SidebarCheck.IsEnabled = UpdateButton.IsEnabled
        SidebarCheck.ToolTip = If(_updateState = UpdateState.Unknown, Strings.T("Update.Check"), UpdateText.Text)
        SidebarCheckSymbol.Text = ChrW(If(isConfirmed, &HE73E, If(hasFailed, &HE7BA, &HE72C)))
        SidebarCheckSymbol.SetResourceReference(TextBlock.ForegroundProperty, If(isConfirmed, "SuccessBrush", If(hasFailed, "WarningBrush", If(isChecking, "AccentBrush", "MutedBrush"))))
        If isChecking = SidebarCheckTurn.HasAnimatedProperties Then Return
        SidebarCheckTurn.BeginAnimation(RotateTransform.AngleProperty,
            If(isChecking, New DoubleAnimation(0, 360, TimeSpan.FromSeconds(1)) With {.RepeatBehavior = RepeatBehavior.Forever}, Nothing))
    End Sub

    Private Sub ShowCheckMark()
        _checkMark?.Stop()
        Dim timer As New DispatcherTimer() With {.Interval = TimeSpan.FromSeconds(4)}
        AddHandler timer.Tick,
            Sub()
                timer.Stop()
                If _checkMark Is timer Then _checkMark = Nothing
                ShowUpdateState()
            End Sub
        _checkMark = timer
        timer.Start()
    End Sub

    ''' <summary>A wrong signature must not look like an ordinary message.</summary>
    Private Sub ShowUpdateWarning(isUntrusted As Boolean)
        Dim strong = If(isUntrusted, "ErrorBrush", "AccentBrush")
        UpdateNotice.SetResourceReference(Border.BorderBrushProperty, strong)
        UpdateNotice.BorderThickness = New Thickness(If(isUntrusted, 2, 1))
        UpdateNoticeSymbol.Visibility = VisibleIf(isUntrusted)
        UpdateNoticeTitle.SetResourceReference(TextBlock.ForegroundProperty, If(isUntrusted, "ErrorBrush", "TextBrush"))
        UpdateNoticeText.SetResourceReference(TextBlock.ForegroundProperty, If(isUntrusted, "TextBrush", "MutedBrush"))
        SidebarUpdateText.SetResourceReference(TextBlock.ForegroundProperty, strong)
        UpdateText.SetResourceReference(TextBlock.ForegroundProperty, If(isUntrusted, "ErrorBrush", "MutedBrush"))
        UpdateText.FontWeight = If(isUntrusted, FontWeights.SemiBold, FontWeights.Normal)
    End Sub

    ''' <summary>The short line for the sidebar and the symbol next to the clock.</summary>
    Private Function DescribeUpdate() As String
        Return Strings.T(If(_updateProblem = UpdateProblem.Untrusted, "Update.ShortWarning", "Update.Short"), _latestVersion)
    End Function

    Private Function DescribeProgress() As String
        If _installer IsNot Nothing Then Return Strings.T("Update.Restart")
        If _loading IsNot Nothing Then Return Strings.T("Update.Loading", _latestVersion, _loadedPercent)
        If _waitsFor <> "" Then Return Strings.T("Update.Waiting." & _waitsFor, _latestVersion)
        Return If(_updateProblem = UpdateProblem.None, "", Strings.T("Update.Problem." & _updateProblem.ToString()))
    End Function

    ''' <summary>After a failed attempt the download page is the way out.</summary>
    Private Function InstallsOnClick() As Boolean
        Return _settings.InstallsUpdates AndAlso _updateProblem = UpdateProblem.None AndAlso UpdateInstaller.IsReleaseFolder(AppContext.BaseDirectory)
    End Function

    Private Async Function InstallUpdateAsync(load As Func(Of Version, IProgress(Of Double), CancellationToken, Task(Of Byte()))) As Task
        If _loading IsNot Nothing Then Return
        Dim version = _latestVersion
        Using loading = CancellationTokenSource.CreateLinkedTokenSource(_closing.Token)
            _loading = loading
            _loadedPercent = 0
            ShowUpdateState()
            Try
                Dim package = Await load(version, New Progress(Of Double)(AddressOf ShowLoaded), loading.Token)
                Dim installer As New UpdateInstaller(AppContext.BaseDirectory)
                Await Task.Run(Sub() installer.Unpack(package, version))
                If Not loading.IsCancellationRequested Then _installer = installer
            Catch ex As UpdateException
                Debug.WriteLine($"Update: {ex.Problem} {ex.Message}")
                _updateProblem = ex.Problem
                ' The warning appears even if the notice was put off before.
                If ex.Problem = UpdateProblem.Untrusted Then _isUpdatePostponed = False
            Catch ex As OperationCanceledException
                ' The user has changed their mind.
            End Try
            _loading = Nothing
        End Using
        If _closing.IsCancellationRequested Then Return
        ShowUpdateState()
        If _installer IsNot Nothing Then
            ExitApp()
        ElseIf _updateProblem <> UpdateProblem.None AndAlso Not IsVisible Then
            ShowInformation(New AlertMessage() With {
                .IsInformation = True, .Symbol = ChrW(&HE7BA), .Title = Strings.T("Update.Undone"), .Detail = Strings.T("Update.TrayHint")})
        End If
    End Function

    Private Sub WaitForGame(processId As Integer)
        _waitingGameId = processId
        _gameEndedAt = Date.MinValue
        _waitsFor = "Game"
        ShowUpdateState()
    End Sub

    Private Sub StopWaiting()
        _waitsFor = ""
        ShowUpdateState()
    End Sub

    ''' <summary>Called with every measurement. Starts the update as soon as it disturbs nothing anymore.</summary>
    Private Sub ContinueWaitingUpdate(load As Func(Of Version, IProgress(Of Double), CancellationToken, Task(Of Byte())))
        If _waitsFor = "" Then Return
        If _session IsNot Nothing Then _waitingGameId = _session.ProcessId
        Dim before = _waitsFor
        ' The report may have been stopped by hand while the game goes on.
        If _session IsNot Nothing OrElse NativeMethods.IsProcessRunning(_waitingGameId) Then
            _waitsFor = "Game"
        ElseIf IsBenchmarkRunning OrElse _logger.IsRunning Then
            _waitsFor = "Busy"
        Else
            If before <> "Soon" Then _gameEndedAt = Date.UtcNow
            _waitsFor = "Soon"
        End If
        If _waitsFor = "Soon" AndAlso Date.UtcNow - _gameEndedAt >= PauseAfterGame Then
            _waitsFor = ""
            Dim installing = InstallUpdateAsync(load)
        ElseIf _waitsFor <> before Then
            ShowUpdateState()
        End If
    End Sub

    Private Sub ShowLoaded(share As Double)
        Dim percent = CInt(Math.Floor(share * 100))
        If _loading Is Nothing OrElse percent = _loadedPercent Then Return
        _loadedPercent = percent
        ShowUpdateState()
    End Sub

    ''' <summary>The first start after an update, or after an attempt that was undone.</summary>
    Public Sub ShowUpdateResult(isUpdated As Boolean)
        ShowInformation(New AlertMessage() With {
            .IsInformation = True, .Symbol = ChrW(If(isUpdated, &HE73E, &HE7BA)),
            .Title = Strings.T(If(isUpdated, "Update.Done", "Update.Undone")),
            .Detail = Strings.T(If(isUpdated, "Update.DoneHint", "Update.UndoneHint"), AboutInfo.AppVersion)})
    End Sub

    ''' <summary>The settings have their own line about updates, so the notice is not needed there.</summary>
    Private Sub ShowUpdateNotice()
        UpdateNotice.Visibility = VisibleIf(_updateState = UpdateState.Available AndAlso Not _isUpdatePostponed AndAlso _query.Page <> "Settings")
    End Sub

    Private Async Sub Update_Click(sender As Object, e As RoutedEventArgs)
        _updateState = UpdateState.Checking
        ShowUpdateState()
        Dim latest = Await UpdateChecker.GetLatestAsync()
        If _closing.IsCancellationRequested Then Return
        ShowCheckMark()
        TakeOverResult(latest)
    End Sub

    Private Sub UpdateToggle_Click(sender As Object, e As RoutedEventArgs)
        _settings.ChecksForUpdates = UpdateToggle.IsChecked.GetValueOrDefault()
        SaveSoon()
    End Sub

    Private Sub UpdateChoice_Checked(sender As Object, e As RoutedEventArgs)
        Dim installs = CStr(DirectCast(sender, RadioButton).Tag) = "Install"
        If Not _isReady OrElse installs = _settings.InstallsUpdates Then Return
        _settings.InstallsUpdates = installs
        If Not installs Then _waitsFor = ""
        SaveSoon()
        ShowUpdateState()
    End Sub

    Private Async Sub UpdateDownload_Click(sender As Object, e As RoutedEventArgs)
        If Not InstallsOnClick() Then
            OpenLink(UpdateChecker.DownloadLink)
            Return
        End If
        If MayUpdateNow() Then Await InstallUpdateAsync(AddressOf UpdateSource.LoadAsync)
    End Sub

    ''' <summary>The restart ends a game report, a benchmark and a recording, so it asks first.</summary>
    Private Function MayUpdateNow() As Boolean
        Dim session = _session
        Dim reasons As New List(Of String)()
        If session IsNot Nothing Then reasons.Add(Strings.T(If(IsTooShort(session), "Update.AskShortGame", "Update.AskGame"), session.Name))
        If IsBenchmarkRunning OrElse _logger.IsRunning Then reasons.Add(Strings.T("Update.AskBusy"))
        If reasons.Count = 0 Then Return True
        Dim title = Strings.T("Update.Ask", _latestVersion)
        Dim text = String.Join(vbLf, reasons)
        If session Is Nothing Then Return Views.AskWindow.Ask(Me, title, text, Strings.T("Update.Install"), Strings.T("Update.Cancel")) = 0
        Dim answer = Views.AskWindow.Ask(Me, title, text, Strings.T("Update.AfterGame"), Strings.T("Update.Install"), Strings.T("Update.Cancel"))
        If answer = 0 Then WaitForGame(session.ProcessId)
        Return answer = 1
    End Function

    ' A click opens it too, for touch and keyboard.
    Private Sub UpdateHelp_Open(sender As Object, e As RoutedEventArgs)
        UpdateHelpCard.IsOpen = True
    End Sub

    Private Sub UpdateHelp_Close(sender As Object, e As RoutedEventArgs)
        UpdateHelpCard.IsOpen = False
    End Sub

    Private Sub UpdateHelp_IsVisibleChanged(sender As Object, e As DependencyPropertyChangedEventArgs)
        If Not UpdateHelp.IsVisible Then UpdateHelpCard.IsOpen = False
    End Sub

    Private Sub UpdateCancel_Click(sender As Object, e As RoutedEventArgs)
        _loading?.Cancel()
        StopWaiting()
    End Sub

    Private Sub UpdateLater_Click(sender As Object, e As RoutedEventArgs)
        If _loading IsNot Nothing Then
            _loading.Cancel()
            Return
        End If
        If _waitsFor <> "" Then
            StopWaiting()
            Return
        End If
        _isUpdatePostponed = True
        ShowUpdateNotice()
    End Sub

    Private Sub SidebarUpdate_Click(sender As Object, e As RoutedEventArgs)
        OpenUpdate()
    End Sub

    Private Sub OpenUpdate()
        OpenPage(SettingsNav)
        CheckChoice(SettingsTabs, "Info")
    End Sub

    Private Sub Project_Click(sender As Object, e As RoutedEventArgs)
        OpenLink(UpdateChecker.ProjectLink)
    End Sub
End Class
