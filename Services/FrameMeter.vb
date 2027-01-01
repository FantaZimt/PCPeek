Imports System.IO

Namespace Services
    Public Enum FrameMeterState
        NotInstalled
        Idle
        Running
        Failed
    End Enum

    ''' <summary>
    ''' Measures FPS and latency with PresentMon by Intel. It listens to Windows events and does not touch the game.
    ''' PresentMon only runs while somebody wants to see its values.
    ''' </summary>
    Public Class FrameMeter
        Implements IDisposable

        Private Const SessionName As String = "PCPeek"
        Private Shared ReadOnly RetryDelay As TimeSpan = TimeSpan.FromSeconds(30)

        Private ReadOnly _statistics As New FrameStatistics()
        Private _process As Process
        Private _path As String = ""
        Private _failedAt As Date = Date.MinValue
        Private _stopping As Task = Task.CompletedTask

        Public Property ErrorText As String = ""

        ''' <summary>Gets every frame of its game, also after a restart of PresentMon. Nothing if no game is recorded.</summary>
        Public Property Record As FrameRecord
            Get
                Return _statistics.Record
            End Get
            Set(value As FrameRecord)
                _statistics.Record = value
            End Set
        End Property

        Public ReadOnly Property State As FrameMeterState
            Get
                If _process IsNot Nothing AndAlso Not _process.HasExited Then Return FrameMeterState.Running
                If FindProgram() = "" Then Return FrameMeterState.NotInstalled
                Return If(ErrorText = "", FrameMeterState.Idle, FrameMeterState.Failed)
            End Get
        End Property

        ''' <summary>"" if PresentMon is not installed.</summary>
        Public Function GetProgramVersion() As String
            Dim program = FindProgram()
            If program = "" Then Return ""
            Dim version = AboutInfo.GetFileVersion(program)
            ' Installed, but the file does not name its version.
            Return If(version = "", Strings.T("Info.Installed"), version)
        End Function

        ''' <summary>Starts or stops PresentMon, whatever is needed. Can be called again and again.</summary>
        Public Sub SetActive(isActive As Boolean)
            If Not isActive Then
                StopMeasuring()
                Return
            End If
            If _process IsNot Nothing Then
                If Not _process.HasExited Then Return
                If ErrorText = "" Then ErrorText = $"PresentMon: {_process.ExitCode}"
                _failedAt = Date.UtcNow
                _process.Dispose()
                _process = Nothing
            End If
            ' The old recording has to be closed completely before a new one with the same name begins.
            If Not _stopping.IsCompleted Then Return
            If Date.UtcNow - _failedAt < RetryDelay OrElse FindProgram() = "" Then Return
            Start()
        End Sub

        Public Function Read(processId As Integer) As FrameSummary
            If _process Is Nothing Then Return Nothing
            Return _statistics.Summarize(processId, Date.UtcNow)
        End Function

        Public Sub Dispose() Implements IDisposable.Dispose
            StopMeasuring()
            _stopping.Wait(TimeSpan.FromSeconds(4))
        End Sub

        Private Sub Start()
            ErrorText = ""
            _statistics.Clear()
            Try
                Dim process = StartProgram("--output_stdout", "--no_console_stats", "--v2_metrics", "--stop_existing_session",
                                           "--exclude", "dwm.exe", "--exclude", "PCPeek.exe")
                AddHandler process.OutputDataReceived, Sub(sender, e) _statistics.AddLine(e.Data, Date.UtcNow)
                AddHandler process.ErrorDataReceived,
                    Sub(sender, e)
                        If e.Data IsNot Nothing AndAlso e.Data.StartsWith("error", StringComparison.OrdinalIgnoreCase) Then ErrorText = e.Data
                    End Sub
                process.BeginOutputReadLine()
                process.BeginErrorReadLine()
                _process = process
            Catch ex As Exception When TypeOf ex Is ComponentModel.Win32Exception OrElse TypeOf ex Is InvalidOperationException
                ErrorText = ex.Message
                _failedAt = Date.UtcNow
            End Try
        End Sub

        Private Sub StopMeasuring()
            Dim process = _process
            _process = Nothing
            _statistics.Clear()
            If process Is Nothing Then Return
            ' Takes a moment, so it must not hold up the window.
            _stopping = Task.Run(Sub() EndProgram(process))
        End Sub

        Private Sub EndProgram(process As Process)
            Try
                ' Ending PresentMon the hard way would leave its recording session behind in Windows, so it is asked to close it first.
                If Not process.HasExited Then
                    Using terminator = StartProgram("--terminate_existing_session")
                        terminator.WaitForExit(1500)
                    End Using
                    If Not process.WaitForExit(1500) Then process.Kill()
                End If
            Catch ex As Exception When TypeOf ex Is ComponentModel.Win32Exception OrElse TypeOf ex Is InvalidOperationException
                Debug.WriteLine($"PresentMon: {ex.Message}")
            End Try
            process.Dispose()
        End Sub

        Private Function StartProgram(ParamArray arguments As String()) As Process
            Dim info As New ProcessStartInfo(FindProgram()) With {
                .UseShellExecute = False, .CreateNoWindow = True, .RedirectStandardOutput = True, .RedirectStandardError = True
            }
            For Each argument In arguments.Concat({"--session_name", SessionName})
                info.ArgumentList.Add(argument)
            Next
            Return Process.Start(info)
        End Function

        ' Next to this app, or where winget puts it.
        Private Function FindProgram() As String
            If _path <> "" AndAlso File.Exists(_path) Then Return _path
            Dim local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WinGet")
            Dim machine = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "WinGet")
            _path = If({
                FindFile(AppContext.BaseDirectory, "PresentMon*.exe"),
                FindFile(Path.Combine(machine, "Links"), "presentmon.exe"),
                FindInPackages(Path.Combine(machine, "Packages")),
                FindFile(Path.Combine(local, "Links"), "presentmon.exe"),
                FindInPackages(Path.Combine(local, "Packages"))
            }.FirstOrDefault(Function(candidate) candidate <> ""), "")
            Return _path
        End Function

        Private Shared Function FindInPackages(folder As String) As String
            If Not Directory.Exists(folder) Then Return ""
            Return If(Directory.EnumerateDirectories(folder, "Intel.PresentMon.Console_*").
                Select(Function(package) FindFile(package, "*.exe")).
                FirstOrDefault(Function(candidate) candidate <> ""), "")
        End Function

        Private Shared Function FindFile(folder As String, pattern As String) As String
            Try
                If Not Directory.Exists(folder) Then Return ""
                Return If(Directory.EnumerateFiles(folder, pattern).FirstOrDefault(), "")
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Return ""
            End Try
        End Function
    End Class
End Namespace
