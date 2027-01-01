Imports System.ComponentModel
Imports System.IO
Imports PCPeek.Models
Imports PCPeek.Services

' Recording to a file.
Partial Class MainWindow
    Private ReadOnly _logger As New SensorLogger()
    Private _logScope As String = "Key"
    Private _logMinutes As Integer = 5
    Private _logMessage As String = ""

    Private Sub LogScope_Checked(sender As Object, e As RoutedEventArgs)
        _logScope = CStr(DirectCast(sender, RadioButton).Tag)
    End Sub

    Private Sub LogDuration_Checked(sender As Object, e As RoutedEventArgs)
        _logMinutes = CInt(DirectCast(sender, RadioButton).Tag)
    End Sub

    Private Sub Log_Click(sender As Object, e As RoutedEventArgs)
        If _logger.IsRunning Then
            FinishLog()
        Else
            StartLog()
        End If
        ShowLogState()
    End Sub

    Private Sub StartLog()
        If _sensorsById.Count = 0 Then
            _logMessage = Strings.T("Log.NotReady")
            Return
        End If
        Dim chosen = _sensorsById.Values.
            Where(Function(sensor) _logScope = "All" OrElse
                                   (_logScope = "Favorites" AndAlso sensor.IsFavorite) OrElse
                                   (_logScope = "Key" AndAlso sensor.IsKeySensor)).
            OrderBy(Function(sensor) sensor.Index).
            Select(Function(sensor) sensor.Reading).ToList()
        If chosen.Count = 0 Then
            _logMessage = If(_logScope = "Favorites", Strings.T("Log.NoFavorites"), Strings.T("Log.NotReady"))
            Return
        End If

        Dim duration As TimeSpan? = Nothing
        If _logMinutes > 0 Then duration = TimeSpan.FromMinutes(_logMinutes)
        Try
            _logger.Start(SensorLogger.Folder, chosen, duration, Date.Now)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            _logMessage = Strings.T("Log.Failed", ex.Message)
        End Try
    End Sub

    Private Sub FinishLog()
        Try
            _logger.StopLogging()
            _logMessage = Strings.T("Log.Done", _logger.RowCount)
        Catch ex As IOException
            _logMessage = Strings.T("Log.Failed", ex.Message)
        End Try
    End Sub

    Private Sub WriteLog(readings As List(Of SensorReading))
        If Not _logger.IsRunning Then Return
        Try
            _logger.Write(readings, Date.Now)
            If Not _logger.IsRunning Then _logMessage = Strings.T("Log.Done", _logger.RowCount)
        Catch ex As IOException
            ' For example a full disk. Monitoring itself goes on.
            FinishLog()
            _logMessage = Strings.T("Log.Failed", ex.Message)
        End Try
        ShowLogState()
    End Sub

    Private Sub ShowLogState()
        Dim isRunning = _logger.IsRunning
        SidebarRecording.Visibility = VisibleIf(isRunning)
        LogChoices.IsEnabled = Not isRunning
        LogChoices.Opacity = If(isRunning, 0.45, 1)
        LogButton.Content = Strings.T(If(isRunning, "Log.Stop", "Log.Start"))
        LogFile.Text = _logger.FilePath

        If isRunning AndAlso _logger.EndsAt.HasValue Then
            Dim left = _logger.EndsAt.Value - Date.Now
            If left < TimeSpan.Zero Then left = TimeSpan.Zero
            LogStatus.Text = Strings.T("Log.Running", _logger.RowCount, left.ToString("h\:mm\:ss"))
        ElseIf isRunning Then
            LogStatus.Text = Strings.T("Log.RunningOpen", _logger.RowCount, _logger.StartedAt.ToString("t"))
        Else
            LogStatus.Text = If(_logMessage = "", Strings.T("Log.Idle"), _logMessage)
        End If
    End Sub

    Private Sub LogFolder_Click(sender As Object, e As RoutedEventArgs)
        Try
            Directory.CreateDirectory(SensorLogger.Folder)
            Process.Start(New ProcessStartInfo(SensorLogger.Folder) With {.UseShellExecute = True})
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is Win32Exception
            _logMessage = Strings.T("Log.Failed", ex.Message)
            ShowLogState()
        End Try
    End Sub
End Class
