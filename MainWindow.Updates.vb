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
        UpdateText.Text = Strings.T("Update." & _updateState.ToString(), If(_latestVersion?.ToString(), ""), AboutInfo.AppVersion)
        UpdateButton.IsEnabled = _updateState <> UpdateState.Checking
        UpdateToggle.IsChecked = _settings.ChecksForUpdates
        Dim isAvailable = _updateState = UpdateState.Available
        UpdateDownload.Visibility = VisibleIf(isAvailable)
        SidebarUpdate.Visibility = VisibleIf(isAvailable)
        If isAvailable Then
            SidebarUpdateText.Text = Strings.T("Update.Short", _latestVersion)
            UpdateNoticeTitle.Text = Strings.T("Update.New", _latestVersion)
            UpdateNoticeText.Text = Strings.T("Update.Notice", AboutInfo.AppVersion)
        End If
        ShowUpdateNotice()
    End Sub

    ''' <summary>The settings have their own line about updates, so the notice is not needed there.</summary>
    Private Sub ShowUpdateNotice()
        UpdateNotice.Visibility = VisibleIf(_updateState = UpdateState.Available AndAlso Not _isUpdatePostponed AndAlso _query.Page <> "Settings")
    End Sub

    Private Async Sub Update_Click(sender As Object, e As RoutedEventArgs)
        _updateState = UpdateState.Checking
        ShowUpdateState()
        TakeOverResult(Await UpdateChecker.GetLatestAsync())
    End Sub

    Private Sub UpdateToggle_Click(sender As Object, e As RoutedEventArgs)
        _settings.ChecksForUpdates = UpdateToggle.IsChecked.GetValueOrDefault()
        SaveSoon()
    End Sub

    Private Sub UpdateDownload_Click(sender As Object, e As RoutedEventArgs)
        OpenLink(UpdateChecker.DownloadLink)
    End Sub

    Private Sub UpdateLater_Click(sender As Object, e As RoutedEventArgs)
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
