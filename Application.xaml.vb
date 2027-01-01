Imports System.Threading
Imports PCPeek.Services

Class Application
    Private Const InstanceName As String = "Local\PCPeek-Instance"
    Private Const ShowSignalName As String = "Local\PCPeek-Show"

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

        Dim window As New MainWindow()
        MainWindow = window
        ThreadPool.RegisterWaitForSingleObject(_showSignal, Sub(state, timedOut) Dispatcher.BeginInvoke(Sub() window.ShowFromTray()), Nothing, Timeout.Infinite, False)
        window.Begin(isAutostart)
    End Sub

    ''' <summary>Opens the app once more while this one is ending.</summary>
    Public Sub StartAgain()
        ' The new one must not take this one for a running app.
        _instance.ReleaseMutex()
        _instance.Dispose()
        Try
            Process.Start(New ProcessStartInfo(Environment.ProcessPath) With {.UseShellExecute = True})
        Catch ex As ComponentModel.Win32Exception
            ' The user can still start it by hand.
            Debug.WriteLine($"Restart: {ex.Message}")
        End Try
    End Sub
End Class
