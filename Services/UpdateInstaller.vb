Imports System.IO
Imports System.IO.Compression
Imports System.Threading

Namespace Services
    ''' <summary>
    ''' Exchanges the files of the app. Windows allows to move files that are in use, so no second program is needed.
    ''' The old files stay in the folder ".update" until the new version has started; until then everything can be undone.
    ''' </summary>
    Public NotInheritable Class UpdateInstaller
        Private Const WorkFolder As String = ".update"
        Private Const TopFolder As String = "PCPeek/"
        Private Const KeepFolder As String = "keep"
        Private Const Program As String = "PCPeek.exe"

        Private ReadOnly _target As String
        Private ReadOnly _work As String
        Private ReadOnly _fresh As String
        Private ReadOnly _old As String
        ' What has been done so far, for the way back.
        Private ReadOnly _savedFiles As New List(Of String)()
        Private ReadOnly _placedFiles As New List(Of String)()

        Public Sub New(target As String)
            _target = target
            _work = Path.Combine(target, WorkFolder)
            _fresh = Path.Combine(_work, "new")
            _old = Path.Combine(_work, "old")
        End Sub

        ''' <summary>False for a build from Visual Studio, for example. Its folder must not be overwritten with the finished program.</summary>
        Public Shared Function IsReleaseFolder(folder As String) As Boolean
            Return File.Exists(Path.Combine(folder, Program)) AndAlso File.Exists(Path.Combine(folder, "coreclr.dll"))
        End Function

        ''' <summary>Unpacks the checked package next to the app. Nothing of the running version is touched yet.</summary>
        Public Sub Unpack(package As Byte(), expected As Version)
            Try
                CleanUp()
                Directory.CreateDirectory(_fresh)
                File.SetAttributes(_work, FileAttributes.Directory Or FileAttributes.Hidden)
                Using archive As New ZipArchive(New MemoryStream(package), ZipArchiveMode.Read)
                    For Each entry In archive.Entries
                        Dim name = entry.FullName.Replace("\"c, "/"c)
                        If name.EndsWith("/"c) Then Continue For
                        Dim destination = Path.Combine(_fresh, GetSafeName(name))
                        Directory.CreateDirectory(Path.GetDirectoryName(destination))
                        entry.ExtractToFile(destination)
                    Next
                End Using
                Dim version As Version = Nothing
                Dim found = FileVersionInfo.GetVersionInfo(Path.Combine(_fresh, "PCPeek.dll")).FileVersion
                If Not File.Exists(Path.Combine(_fresh, Program)) OrElse Not Version.TryParse(found, version) OrElse version.ToString(3) <> expected.ToString(3) Then
                    Throw New UpdateException(UpdateProblem.Untrusted, "content")
                End If
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Throw New UpdateException(UpdateProblem.Storage, ex.Message)
            Catch ex As InvalidDataException
                Throw New UpdateException(UpdateProblem.Untrusted, ex.Message)
            End Try
        End Sub

        ''' <summary>Path inside the folder of the app. A name such as "../other" must never lead out of it.</summary>
        Public Shared Function GetSafeName(name As String) As String
            Dim parts = If(name.StartsWith(TopFolder, StringComparison.Ordinal), name.Substring(TopFolder.Length).Split("/"c), Array.Empty(Of String)())
            If parts.Length = 0 OrElse parts(0) = WorkFolder OrElse
                parts.Any(Function(part) part.Trim() = "" OrElse part.EndsWith("."c) OrElse part.EndsWith(" "c) OrElse part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) Then
                Throw New UpdateException(UpdateProblem.Untrusted, name)
            End If
            Return Path.Combine(parts)
        End Function

        ''' <summary>Puts the new files in place. Returns False if that did not work; then Undo has to follow.</summary>
        Public Function Swap() As Boolean
            Try
                For Each source In Directory.GetFiles(_fresh, "*", SearchOption.AllDirectories)
                    Dim name = Path.GetRelativePath(_fresh, source)
                    Dim destination = Path.Combine(_target, name)
                    If File.Exists(destination) Then
                        Move(destination, Path.Combine(_old, name))
                        _savedFiles.Add(name)
                    End If
                    Move(source, destination)
                    _placedFiles.Add(name)
                Next
                Return True
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Debug.WriteLine($"Update: {ex.Message}")
                Return False
            End Try
        End Function

        ''' <summary>Brings the old version back. Every file is tried, even if one of them fails.</summary>
        Public Function Undo() As Boolean
            Dim isComplete = True
            For Each name In _placedFiles
                isComplete = TryMove(Path.Combine(_target, name), Path.Combine(_work, "failed", name)) AndAlso isComplete
            Next
            For Each name In _savedFiles
                isComplete = TryMove(Path.Combine(_old, name), Path.Combine(_target, name)) AndAlso isComplete
            Next
            _placedFiles.Clear()
            _savedFiles.Clear()
            ' The rest of the old version is still in the folder. It must not be cleaned up.
            If Not isComplete Then Directory.CreateDirectory(Path.Combine(_work, KeepFolder))
            Return isComplete
        End Function

        Private Shared Sub Move(source As String, destination As String)
            Directory.CreateDirectory(Path.GetDirectoryName(destination))
            File.Move(source, destination)
        End Sub

        ' A virus scanner may hold a file for a moment.
        Private Shared Function TryMove(source As String, destination As String) As Boolean
            For attempt = 1 To 20
                Try
                    Move(source, destination)
                    Return True
                Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                    Thread.Sleep(250)
                End Try
            Next
            Return False
        End Function

        ''' <summary>Removes what an update left behind.</summary>
        Public Sub CleanUp()
            If Directory.Exists(_work) Then Directory.Delete(_work, True)
        End Sub

        ''' <summary>After the start. The version before may need a moment until it has ended and frees its files.</summary>
        Public Shared Sub CleanUpLater(target As String)
            If Directory.Exists(Path.Combine(target, WorkFolder, KeepFolder)) Then Return
            Dim installer As New UpdateInstaller(target)
            For attempt = 1 To 30
                Try
                    installer.CleanUp()
                    Return
                Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                    Thread.Sleep(1000)
                End Try
            Next
        End Sub
    End Class
End Namespace
