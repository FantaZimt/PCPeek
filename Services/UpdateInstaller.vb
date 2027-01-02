Imports System.IO
Imports System.IO.Compression
Imports System.Security.Cryptography
Imports System.Text
Imports System.Threading

Namespace Services
    Public Enum UpdateRecovery
        NotNeeded
        ''' <summary>The old version is complete again. The app has to start once more, because it may have loaded files of both versions.</summary>
        Restored
        ''' <summary>Another PCPeek is updating at this moment.</summary>
        StillRunning
    End Enum

    ''' <summary>
    ''' Exchanges the files of the app. Windows allows to move files that are in use, so no second program is needed.
    ''' The old files stay in the folder ".update" until the new version has started; until then everything can be undone.
    ''' A list in the same folder says which files are exchanged. If the PC goes off in between, the next start finds it and tidies up.
    ''' </summary>
    Public NotInheritable Class UpdateInstaller
        Private Const WorkFolder As String = ".update"
        Private Const TopFolder As String = "PCPeek/"
        Private Const Program As String = "PCPeek.exe"
        Private Const ListName As String = "running.txt"
        Private Const ListEnd As String = "end"
        ''' <summary>Stands for the checksum of a file the old version did not have.</summary>
        Private Const NoFile As String = "-"

        ''' <summary>One file of the new version, with the checksums of both versions.</summary>
        Private NotInheritable Class Exchange
            Public Property Name As String
            Public Property NewChecksum As String
            Public Property OldChecksum As String
        End Class

        Private ReadOnly _target As String
        Private ReadOnly _work As String
        Private ReadOnly _fresh As String
        Private ReadOnly _old As String
        Private ReadOnly _list As String
        ''' <summary>Checksums of the files as they were in the checked package.</summary>
        Private ReadOnly _checksums As New Dictionary(Of String, String)()
        Private _exchanges As New List(Of Exchange)()
        ''' <summary>Open as long as this app is exchanging files, so a second start keeps its hands off.</summary>
        Private _listFile As FileStream

        Public Sub New(target As String)
            _target = target
            _work = Path.Combine(target, WorkFolder)
            _fresh = Path.Combine(_work, "new")
            _old = Path.Combine(_work, "old")
            _list = Path.Combine(_work, ListName)
        End Sub

        ''' <summary>False for a build from Visual Studio, for example. Its folder must not be overwritten with the finished program.</summary>
        Public Shared Function IsReleaseFolder(folder As String) As Boolean
            Return File.Exists(Path.Combine(folder, Program)) AndAlso File.Exists(Path.Combine(folder, "coreclr.dll"))
        End Function

        ''' <summary>Unpacks the checked package next to the app. Nothing of the running version is touched yet.</summary>
        Public Sub Unpack(package As Byte(), expected As Version)
            Try
                CleanUp()
                _checksums.Clear()
                Directory.CreateDirectory(_fresh)
                File.SetAttributes(_work, FileAttributes.Directory Or FileAttributes.Hidden)
                Using archive As New ZipArchive(New MemoryStream(package), ZipArchiveMode.Read)
                    For Each entry In archive.Entries
                        Dim name = entry.FullName.Replace("\"c, "/"c)
                        If name.EndsWith("/"c) Then Continue For
                        Dim safeName = GetSafeName(name)
                        Dim destination = Path.Combine(_fresh, safeName)
                        Directory.CreateDirectory(Path.GetDirectoryName(destination))
                        Using source = entry.Open(), content As New MemoryStream()
                            source.CopyTo(content)
                            WriteToDisk(destination, content.ToArray())
                            _checksums.Add(safeName, Convert.ToHexString(SHA256.HashData(content.ToArray())))
                        End Using
                        File.SetLastWriteTime(destination, entry.LastWriteTime.LocalDateTime)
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

        ' The old files are deleted soon afterwards, so the new ones must not only be in the memory of Windows.
        Private Shared Sub WriteToDisk(destination As String, content As Byte())
            Using target As New FileStream(destination, FileMode.CreateNew, FileAccess.Write)
                target.Write(content)
                target.Flush(True)
            End Using
        End Sub

        ''' <summary>Puts the new files in place. Returns False if that did not work; then Undo has to follow.</summary>
        Public Function Swap() As Boolean
            Dim held As New List(Of FileStream)()
            Try
                If Not HoldUnchanged(held) Then Return False
                WriteList()
                For Each exchange In _exchanges
                    Dim destination = Path.Combine(_target, exchange.Name)
                    If exchange.OldChecksum <> NoFile Then Move(destination, Path.Combine(_old, exchange.Name))
                    Move(Path.Combine(_fresh, exchange.Name), destination)
                Next
                Return True
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Debug.WriteLine($"Update: {ex.Message}")
                Return False
            Finally
                held.ForEach(Sub(file) file.Dispose())
            End Try
        End Function

        ' Between unpacking and exchanging, another program could have changed the files. While they are held, nobody can write to them.
        Private Function HoldUnchanged(held As List(Of FileStream)) As Boolean
            If Directory.GetFiles(_fresh, "*", SearchOption.AllDirectories).Length <> _checksums.Count Then Return False
            For Each entry In _checksums
                Dim file As New FileStream(Path.Combine(_fresh, entry.Key), FileMode.Open, FileAccess.Read, FileShare.Read Or FileShare.Delete)
                held.Add(file)
                If Convert.ToHexString(SHA256.HashData(file)) <> entry.Value Then Return False
            Next
            Return True
        End Function

        ' It has to be on the disk before the first file is moved.
        Private Sub WriteList()
            _exchanges = _checksums.Select(Function(entry) New Exchange() With {
                .Name = entry.Key, .NewChecksum = entry.Value, .OldChecksum = GetChecksum(Path.Combine(_target, entry.Key))}).ToList()
            Dim lines = _exchanges.Select(Function(exchange) $"{exchange.NewChecksum}|{exchange.OldChecksum}|{exchange.Name}").Append(ListEnd)
            _listFile = New FileStream(_list, FileMode.Create, FileAccess.ReadWrite, FileShare.Read Or FileShare.Delete)
            _listFile.Write(Encoding.UTF8.GetBytes(String.Join(vbLf, lines)))
            _listFile.Flush(True)
        End Sub

        Private Shared Function GetChecksum(path As String) As String
            If Not File.Exists(path) Then Return NoFile
            Using content As New FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite Or FileShare.Delete)
                Return Convert.ToHexString(SHA256.HashData(content))
            End Using
        End Function

        ''' <summary>Brings the old version back. Every file is tried, even if one of them fails.</summary>
        Public Function Undo() As Boolean
            Dim isComplete = True
            ' A new name each time: what was moved there before may still be running.
            Dim failed = Path.Combine(_work, "failed", Guid.NewGuid().ToString("N"))
            For Each exchange In _exchanges
                Dim place = Path.Combine(_target, exchange.Name)
                Dim saved = Path.Combine(_old, exchange.Name)
                Dim isSaved = File.Exists(saved)
                Dim isPlaced = Not File.Exists(Path.Combine(_fresh, exchange.Name))
                If File.Exists(place) AndAlso (isSaved OrElse (exchange.OldChecksum = NoFile AndAlso isPlaced)) Then
                    isComplete = TryMove(place, Path.Combine(failed, exchange.Name)) AndAlso isComplete
                End If
                If isSaved Then isComplete = TryMove(saved, place) AndAlso isComplete
            Next
            _listFile?.Dispose()
            _listFile = Nothing
            ' As long as the list is there, nothing is cleaned up and the next start tries again.
            If isComplete Then Confirm(_target)
            Return isComplete
        End Function

        ''' <summary>The exchange is over, one way or the other. From now on nothing is undone.</summary>
        Public Shared Sub Confirm(target As String)
            Try
                If Directory.Exists(Path.Combine(target, WorkFolder)) Then File.Delete(Path.Combine(target, WorkFolder, ListName))
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Debug.WriteLine($"Update: {ex.Message}")
            End Try
        End Sub

        ''' <summary>At the start: tidies up an exchange that was interrupted, for example by a power failure.</summary>
        Public Shared Function Recover(target As String) As UpdateRecovery
            Dim installer As New UpdateInstaller(target)
            If Not File.Exists(installer._list) Then Return UpdateRecovery.NotNeeded
            Try
                Using file As New FileStream(installer._list, FileMode.Open, FileAccess.ReadWrite, FileShare.None), reader As New StreamReader(file)
                    installer._exchanges = ReadList(reader.ReadToEnd())
                End Using
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                ' Another PCPeek is exchanging the files right now.
                Return UpdateRecovery.StillRunning
            Catch ex As UpdateException
                ' Incomplete, so no file had been moved yet.
                installer._exchanges.Clear()
            End Try
            Try
                If installer.IsFinished() OrElse Not installer.CanRestore() Then
                    Confirm(target)
                    Return UpdateRecovery.NotNeeded
                End If
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Return UpdateRecovery.NotNeeded
            End Try
            Return If(installer.Undo(), UpdateRecovery.Restored, UpdateRecovery.NotNeeded)
        End Function

        ''' <summary>The names are checked again: nothing outside the folder of the app may be moved.</summary>
        Private Shared Function ReadList(text As String) As List(Of Exchange)
            Dim lines = text.Split(ControlChars.Lf)
            If lines.Last() <> ListEnd Then Throw New UpdateException(UpdateProblem.Storage, "list")
            Return lines.SkipLast(1).Select(
                Function(line)
                    Dim parts = line.Split("|"c)
                    If parts.Length <> 3 Then Throw New UpdateException(UpdateProblem.Storage, "list")
                    Return New Exchange() With {.NewChecksum = parts(0), .OldChecksum = parts(1), .Name = GetSafeName(TopFolder & parts(2).Replace("\"c, "/"c))}
                End Function).ToList()
        End Function

        ''' <summary>Every new file is in place and intact, perhaps because the package was unpacked by hand.</summary>
        Private Function IsFinished() As Boolean
            Return _exchanges.All(Function(exchange) GetChecksum(Path.Combine(_target, exchange.Name)) = exchange.NewChecksum)
        End Function

        ''' <summary>Every old file is still there and intact. Otherwise undoing would mix two versions.</summary>
        Private Function CanRestore() As Boolean
            Return _exchanges.Where(Function(exchange) exchange.OldChecksum <> NoFile).All(
                Function(exchange)
                    Dim saved = Path.Combine(_old, exchange.Name)
                    Return GetChecksum(If(File.Exists(saved), saved, Path.Combine(_target, exchange.Name))) = exchange.OldChecksum
                End Function)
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
            If File.Exists(Path.Combine(target, WorkFolder, ListName)) Then Return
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
