Imports System.ComponentModel
Imports PCPeek.Services

' FPS and latency of the game in the foreground.
Partial Class MainWindow
    Private ReadOnly _frameMeter As New FrameMeter()
    Private _frames As FrameSummary

    ' PresentMon only runs while a value of it is in the visible HUD or in an active warning, or a game report is being written.
    Private Sub UpdateFrameMeter()
        Dim isWanted = _session IsNot Nothing OrElse
                       (_settings.Hud.IsEnabled AndAlso _settings.Hud.Items.Any(Function(item) IsGameSource(item.Source))) OrElse
                       _settings.Alerts.Any(Function(rule) rule.IsEnabled AndAlso IsGameSource(rule.Source))
        _frameMeter.SetActive(isWanted)
    End Sub

    Private Shared Function IsGameSource(source As String) As Boolean
        Return source.StartsWith(MetricSnapshot.GamePrefix, StringComparison.Ordinal)
    End Function

    Private Sub ShowFrameMeterState()
        Dim state = _frameMeter.State
        Dim isMissing = state = FrameMeterState.NotInstalled
        GameInstall.Visibility = VisibleIf(isMissing)
        GameDot.SetResourceReference(Shapes.Shape.FillProperty, If(isMissing, "WarningBrush", If(state = FrameMeterState.Failed, "ErrorBrush", "SuccessBrush")))
        If isMissing Then
            GameVersion.Text = ""
        ElseIf GameVersion.Text = "" Then
            GameVersion.Text = _frameMeter.GetProgramVersion()
        End If
        Select Case state
            Case FrameMeterState.Failed
                GameStatus.Text = Strings.T("Game.Failed", _frameMeter.ErrorText)
            Case FrameMeterState.Running
                GameStatus.Text = If(_frames Is Nothing, Strings.T("Game.Running"), Strings.T("Game.Measuring", _frames.Program))
            Case Else
                GameStatus.Text = Strings.T("Game." & state.ToString())
        End Select
        Dim isInHud = _settings.Hud.Items.Any(Function(item) IsGameSource(item.Source))
        GameNotice.Visibility = VisibleIf(isInHud AndAlso (isMissing OrElse state = FrameMeterState.Failed))
        GameNoticeText.Text = If(isMissing, Strings.T("Game.Needed"), GameStatus.Text)
        DriversMark.Visibility = VisibleIf(_driverState <> DriverState.Ready OrElse (isInHud AndAlso isMissing))
    End Sub

    ' Runs in a visible window, so every step and the license question of winget can be seen.
    ' This app runs as administrator, and from there winget only installs such tools for the whole computer (scope machine).
    Private Sub GameInstall_Click(sender As Object, e As RoutedEventArgs)
        Try
            Process.Start(New ProcessStartInfo("cmd.exe", "/c winget install --id Intel.PresentMon.Console -e --source winget --scope machine & pause") With {.UseShellExecute = True})
        Catch ex As Win32Exception
            GameStatus.Text = Strings.T("Game.Failed", ex.Message)
        End Try
    End Sub
End Class
