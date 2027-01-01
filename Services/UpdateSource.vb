Imports System.Globalization
Imports System.IO
Imports System.Net
Imports System.Net.Http
Imports System.Security.Cryptography
Imports System.Text
Imports System.Threading

Namespace Services
    Public Enum UpdateProblem
        None
        ''' <summary>The download did not work.</summary>
        Connection
        ''' <summary>Not signed, signed by someone else, or changed afterwards.</summary>
        Untrusted
        ''' <summary>The files could not be written.</summary>
        Storage
    End Enum

    Public Class UpdateException
        Inherits Exception

        Public ReadOnly Property Problem As UpdateProblem

        Public Sub New(problem As UpdateProblem, message As String)
            MyBase.New(message)
            Me.Problem = problem
        End Sub
    End Class

    ''' <summary>
    ''' The signature of a package. It covers version, size and checksum, so neither another file nor an older version can be
    ''' passed off as the update. The secret key is not on GitHub: whoever takes over the account there cannot sign anything.
    ''' </summary>
    Public NotInheritable Class UpdateSeal
        ''' <summary>Checks signatures, but cannot create any.</summary>
        Public Const PublicKey As String = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEoZaGZ5niu3nTZfQq4b/fS0iudMrKfwk3Yiz/ZBrdGxuXd2JP1aycYs1BzH19zrvzxS6zpfKbuxxev8UBNySUxA=="
        Private Const Header As String = "PCPeek-Update-1"
        Private Const LargestPackage As Integer = 400 * 1024 * 1024

        Public ReadOnly Property Size As Integer
        Private ReadOnly _checksum As Byte()

        Private Sub New(size As Integer, checksum As Byte())
            Me.Size = size
            _checksum = checksum
        End Sub

        ''' <summary>Returns only what was really signed for this version. Everything else ends in an UpdateException.</summary>
        Public Shared Function Read(text As String, expected As Version, key As String) As UpdateSeal
            Dim lines = text.TrimEnd(ControlChars.Lf).Split(ControlChars.Lf)
            If lines.Length <> 5 Then Throw Untrusted("format")
            Dim signature(127) As Byte
            Dim length As Integer
            If Not Convert.TryFromBase64String(lines(4), signature, length) Then Throw Untrusted("format")
            Using checker = ECDsa.Create()
                Dim used As Integer
                checker.ImportSubjectPublicKeyInfo(Convert.FromBase64String(key), used)
                Dim signed = Encoding.ASCII.GetBytes(String.Join(vbLf, lines.Take(4)))
                If Not checker.VerifyData(signed, signature.AsSpan(0, length).ToArray(), HashAlgorithmName.SHA256) Then Throw Untrusted("signature")
            End Using
            ' From here on the text is known to be genuine.
            Dim size As Integer
            If lines(0) <> Header OrElse lines(1) <> expected.ToString() OrElse lines(3).Length <> 64 Then Throw Untrusted("version")
            If Not Integer.TryParse(lines(2), NumberStyles.None, CultureInfo.InvariantCulture, size) OrElse size > LargestPackage Then Throw Untrusted("size")
            Return New UpdateSeal(size, Convert.FromHexString(lines(3)))
        End Function

        Public Sub Check(package As Byte())
            If package.Length <> Size OrElse Not SHA256.HashData(package).SequenceEqual(_checksum) Then Throw Untrusted("checksum")
        End Sub

        Private Shared Function Untrusted(reason As String) As UpdateException
            Return New UpdateException(UpdateProblem.Untrusted, reason)
        End Function
    End Class

    ''' <summary>Loads a package from the releases of the project. It stays in memory until it is checked, so no one can exchange it in between.</summary>
    Public Module UpdateSource
        Private Const LongestSeal As Integer = 1000
        Private Const MostRedirects As Integer = 5
        Private ReadOnly Silence As TimeSpan = TimeSpan.FromSeconds(30)
        Private ReadOnly Client As HttpClient = CreateClient()

        Private Function CreateClient() As HttpClient
            ' Every redirect is checked below. A slow connection may take as long as it needs, only silence ends the download.
            Dim created As New HttpClient(New SocketsHttpHandler() With {.AllowAutoRedirect = False}) With {.Timeout = Timeout.InfiniteTimeSpan}
            created.DefaultRequestHeaders.UserAgent.ParseAdd("PCPeek")
            Return created
        End Function

        Public Async Function LoadAsync(version As Version, progress As IProgress(Of Double), cancel As CancellationToken) As Task(Of Byte())
            Dim address = $"{UpdateChecker.ProjectLink}/releases/download/v{version}/PCPeek-{version}-win-x64.zip"
            Dim note = Await FetchAsync(address & ".sig", LongestSeal, Nothing, cancel)
            Dim seal = UpdateSeal.Read(Encoding.ASCII.GetString(note), version, UpdateSeal.PublicKey)
            Dim package = Await FetchAsync(address, seal.Size, progress, cancel)
            Await Task.Run(Sub() seal.Check(package))
            Return package
        End Function

        ''' <summary>Only GitHub, and only encrypted.</summary>
        Public Function IsAllowed(address As Uri) As Boolean
            Return address.Scheme = Uri.UriSchemeHttps AndAlso address.IsDefaultPort AndAlso
                (address.Host = "github.com" OrElse address.Host.EndsWith(".githubusercontent.com", StringComparison.Ordinal))
        End Function

        ''' <param name="limit">Nothing longer is accepted, otherwise the memory could be filled.</param>
        Public Async Function FetchAsync(address As String, limit As Integer, progress As IProgress(Of Double), cancel As CancellationToken) As Task(Of Byte())
            Using patience = CancellationTokenSource.CreateLinkedTokenSource(cancel)
                Try
                    Dim target As New Uri(address)
                    For attempt = 0 To MostRedirects
                        If Not IsAllowed(target) Then Throw New UpdateException(UpdateProblem.Untrusted, target.Host)
                        patience.CancelAfter(Silence)
                        Using answer = Await Client.GetAsync(target, HttpCompletionOption.ResponseHeadersRead, patience.Token)
                            If CInt(answer.StatusCode) >= 300 AndAlso CInt(answer.StatusCode) < 400 AndAlso answer.Headers.Location IsNot Nothing Then
                                target = New Uri(target, answer.Headers.Location)
                                Continue For
                            End If
                            ' A release without a signature is as suspicious as one with a wrong signature.
                            If answer.StatusCode = HttpStatusCode.NotFound Then Throw New UpdateException(UpdateProblem.Untrusted, "missing")
                            answer.EnsureSuccessStatusCode()
                            Return Await ReadAsync(answer, limit, progress, patience)
                        End Using
                    Next
                    Throw New UpdateException(UpdateProblem.Connection, "redirects")
                Catch ex As Exception When TypeOf ex Is HttpRequestException OrElse TypeOf ex Is IOException OrElse
                                           (TypeOf ex Is OperationCanceledException AndAlso Not cancel.IsCancellationRequested)
                    Throw New UpdateException(UpdateProblem.Connection, ex.Message)
                End Try
            End Using
        End Function

        Private Async Function ReadAsync(answer As HttpResponseMessage, limit As Integer, progress As IProgress(Of Double), patience As CancellationTokenSource) As Task(Of Byte())
            Using stream = Await answer.Content.ReadAsStreamAsync(patience.Token), target As New MemoryStream()
                Dim buffer(81919) As Byte
                Do
                    patience.CancelAfter(Silence)
                    Dim count = Await stream.ReadAsync(buffer, patience.Token)
                    If count = 0 Then Return target.ToArray()
                    If target.Length + count > limit Then Throw New UpdateException(UpdateProblem.Untrusted, "too long")
                    target.Write(buffer, 0, count)
                    progress?.Report(target.Length / limit)
                Loop
            End Using
        End Function
    End Module
End Namespace
