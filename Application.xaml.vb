Imports System.Threading
Imports System.Windows.Threading
Imports PCPeek.Services

Class Application
    Private Const InstanceName As String = "Local\PCPeek-Instance"
    Private Const ShowSignalName As String = "Local\PCPeek-Show"
    Private Const ReadySignalName As String = "Local\PCPeek-Ready"
    Private Const UpdatedArgument As String = "--updated"
    Private Const UpdateFailedArgument As String = "--update-failed"
    Private Const HiddenArgument As String = "--hidden"
    Private Shared ReadOnly LongestStart As TimeSpan = TimeSpan.FromMinutes(2)

    ' Kept for the whole life of the app, otherwise the second start would not notice the first one.
    Private _instance As Mutex
    Private _showSignal As EventWaitHandle

    Protected Overrides Sub OnStartup(e As StartupEventArgs)
        MyBase.OnStartup(e)
        Dim isAutostart = e.Args.Contains(Autostart.StartArgument)
        Dim isFirst As Boolean
        _instance = New Mutex(True, InstanceName, isFirst)
        _showSignal = New EventWaitHandle(False, EventResetMode.AutoReset, ShowSignalName)
        If Not isFirst Then
            ' Already running, perhaps in the tray: bring that window up instead of starting twice.
            If Not isAutostart Then _showSignal.Set()
            Shutdown()
            Return
        End If
        ' A new version that was just put in place is not an interrupted one.
        Dim recovery = If(e.Args.Contains(UpdatedArgument), UpdateRecovery.NotNeeded, UpdateInstaller.Recover(AppContext.BaseDirectory))
        If recovery <> UpdateRecovery.NotNeeded Then
            ReleaseInstance()
            If recovery = UpdateRecovery.Restored Then StartProgram(e.Args.Union({UpdateFailedArgument}).ToArray())?.Dispose()
            Shutdown()
            Return
        End If

        Dim window As New MainWindow()
        MainWindow = window
        ThreadPool.RegisterWaitForSingleObject(_showSignal, Sub(state, timedOut) Dispatcher.BeginInvoke(Sub() window.ShowFromTray()), Nothing, Timeout.Infinite, False)
        window.Begin(isAutostart, e.Args.Contains(HiddenArgument))
        ' Only when the window is really there, the version before this one may go.
        Dispatcher.BeginInvoke(Sub() FinishUpdate(window, e.Args), DispatcherPriority.ApplicationIdle)
    End Sub

    Private Shared Sub FinishUpdate(window As MainWindow, arguments As String())
        If arguments.Contains(UpdatedArgument) Then
            UpdateInstaller.Confirm(AppContext.BaseDirectory)
            Dim ready As EventWaitHandle = Nothing
            If EventWaitHandle.TryOpenExisting(ReadySignalName, ready) Then
                ready.Set()
                ready.Dispose()
            End If
            window.ShowUpdateResult(True)
        ElseIf arguments.Contains(UpdateFailedArgument) Then
            window.ShowUpdateResult(False)
        End If
        Task.Run(Sub() UpdateInstaller.CleanUpLater(AppContext.BaseDirectory))
    End Sub

    ''' <summary>Opens the app once more while this one is ending.</summary>
    Public Sub StartAgain()
        ReleaseInstance()
        StartProgram()?.Dispose()
    End Sub

    ''' <summary>
    ''' Exchanges the files and starts the new version. This one waits without a window until the new one is there.
    ''' If it does not start, the old files come back.
    ''' </summary>
    Public Sub StartUpdated(installer As UpdateInstaller, staysHidden As Boolean)
        Dim extra = If(staysHidden, {HiddenArgument}, Array.Empty(Of String)())
        ReleaseInstance()
        If installer.Swap() AndAlso WaitForNewVersion(extra) Then Return
        installer.Undo()
        StartProgram(extra.Prepend(UpdateFailedArgument).ToArray())?.Dispose()
    End Sub

    Private Shared Function WaitForNewVersion(extra As String()) As Boolean
        Using ready As New EventWaitHandle(False, EventResetMode.ManualReset, ReadySignalName), started = StartProgram(extra.Prepend(UpdatedArgument).ToArray())
            If started Is Nothing Then Return False
            Dim watch = Stopwatch.StartNew()
            While watch.Elapsed < LongestStart
                If ready.WaitOne(200) Then Return True
                If started.HasExited Then Return False
            End While
            ' It hangs. Its files could not be moved back while it runs.
            started.Kill()
            started.WaitForExit(10000)
            Return False
        End Using
    End Function

    ' The new one must not take this one for a running app.
    Private Sub ReleaseInstance()
        _instance.ReleaseMutex()
        _instance.Dispose()
    End Sub

    Private Shared Function StartProgram(ParamArray arguments As String()) As Process
        Try
            ' Without the shell, so the new process can be watched. It inherits the administrator rights.
            Dim info As New ProcessStartInfo(Environment.ProcessPath) With {.UseShellExecute = False, .WorkingDirectory = AppContext.BaseDirectory}
            For Each argument In arguments
                info.ArgumentList.Add(argument)
            Next
            Return Process.Start(info)
        Catch ex As ComponentModel.Win32Exception
            ' The user can still start it by hand.
            Debug.WriteLine($"Restart: {ex.Message}")
            Return Nothing
        End Try
    End Function
End Class
