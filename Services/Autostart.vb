Imports System.IO
Imports System.Security.Principal
Imports System.Text
Imports System.Xml.Linq

Namespace Services
    ''' <summary>
    ''' Start with Windows. The usual autostart ignores programs that need administrator rights,
    ''' so this uses a task in the Windows Task Scheduler. It starts at sign-in without a question.
    ''' </summary>
    Public Module Autostart
        ''' <summary>Tells the app that Windows started it, not the user.</summary>
        Public Const StartArgument As String = "--autostart"
        Private Const TaskName As String = "PCPeek"
        Private ReadOnly Ns As XNamespace = "http://schemas.microsoft.com/windows/2004/02/mit/task"

        Public Function IsEnabled() As Boolean
            Return RunScheduler("/Query", "/TN", TaskName).ExitCode = 0
        End Function

        ''' <summary>Returns an empty text, or the reason why it did not work.</summary>
        Public Function SetEnabled(isEnabled As Boolean) As String
            If Not isEnabled Then
                Dim removed = RunScheduler("/Delete", "/TN", TaskName, "/F")
                Return If(removed.ExitCode = 0, "", removed.Output)
            End If

            Dim filePath = Path.GetTempFileName()
            Try
                File.WriteAllText(filePath, CreateTask(Environment.ProcessPath, WindowsIdentity.GetCurrent().User.Value).ToString(), Encoding.Unicode)
                Dim created = RunScheduler("/Create", "/TN", TaskName, "/XML", filePath, "/F")
                Return If(created.ExitCode = 0, "", created.Output)
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Return ex.Message
            Finally
                File.Delete(filePath)
            End Try
        End Function

        ''' <summary>If the app was moved to another folder, the task still points to the old one. This corrects it.</summary>
        Public Sub RepairPath()
            Dim query = RunScheduler("/Query", "/TN", TaskName, "/XML")
            If query.ExitCode = 0 AndAlso Not query.Output.Contains(Environment.ProcessPath, StringComparison.OrdinalIgnoreCase) Then SetEnabled(True)
        End Sub

        Public Function CreateTask(programPath As String, userId As String) As XDocument
            Return New XDocument(
                New XElement(Ns + "Task", New XAttribute("version", "1.2"),
                    New XElement(Ns + "Triggers",
                        New XElement(Ns + "LogonTrigger",
                            New XElement(Ns + "Enabled", "true"),
                            New XElement(Ns + "UserId", userId))),
                    New XElement(Ns + "Principals",
                        New XElement(Ns + "Principal", New XAttribute("id", "Author"),
                            New XElement(Ns + "UserId", userId),
                            New XElement(Ns + "LogonType", "InteractiveToken"),
                            New XElement(Ns + "RunLevel", "HighestAvailable"))),
                    New XElement(Ns + "Settings",
                        New XElement(Ns + "MultipleInstancesPolicy", "IgnoreNew"),
                        New XElement(Ns + "DisallowStartIfOnBatteries", "false"),
                        New XElement(Ns + "StopIfGoingOnBatteries", "false"),
                        New XElement(Ns + "ExecutionTimeLimit", "PT0S"),
                        New XElement(Ns + "Priority", "5")),
                    New XElement(Ns + "Actions", New XAttribute("Context", "Author"),
                        New XElement(Ns + "Exec",
                            New XElement(Ns + "Command", programPath),
                            New XElement(Ns + "Arguments", StartArgument),
                            New XElement(Ns + "WorkingDirectory", Path.GetDirectoryName(programPath))))))
        End Function

        Private Function RunScheduler(ParamArray arguments As String()) As (ExitCode As Integer, Output As String)
            Dim info As New ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "schtasks.exe")) With {
                .UseShellExecute = False, .CreateNoWindow = True, .RedirectStandardOutput = True, .RedirectStandardError = True
            }
            For Each argument In arguments
                info.ArgumentList.Add(argument)
            Next
            Try
                Using process = System.Diagnostics.Process.Start(info)
                    Dim errors = process.StandardError.ReadToEndAsync()
                    Dim output = process.StandardOutput.ReadToEnd()
                    process.WaitForExit()
                    Return (process.ExitCode, (output & errors.Result).Trim())
                End Using
            Catch ex As ComponentModel.Win32Exception
                Return (-1, ex.Message)
            End Try
        End Function
    End Module
End Namespace
