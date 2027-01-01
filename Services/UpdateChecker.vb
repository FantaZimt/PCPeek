Imports System.Net.Http
Imports System.Text.Json

Namespace Services
    Public Enum UpdateState
        ''' <summary>Nobody has asked yet.</summary>
        Unknown
        Checking
        UpToDate
        Available
        Failed
    End Enum

    ''' <summary>Asks GitHub for the newest version. Runs on a click and, if switched on, after the start. It sends nothing about this PC.</summary>
    Public Module UpdateChecker
        Public Const ProjectLink As String = "https://github.com/FantaZimt/PCPeek"
        Public Const DownloadLink As String = ProjectLink & "/releases/latest"
        Private Const LatestRelease As String = "https://api.github.com/repos/FantaZimt/PCPeek/releases/latest"

        Private ReadOnly Client As HttpClient = CreateClient()

        Private Function CreateClient() As HttpClient
            Dim created As New HttpClient() With {.Timeout = TimeSpan.FromSeconds(10)}
            ' GitHub rejects requests without a name.
            created.DefaultRequestHeaders.UserAgent.ParseAdd("PCPeek")
            Return created
        End Function

        ''' <summary>Returns the newest published version, or Nothing if it could not be found out.</summary>
        Public Async Function GetLatestAsync(Optional address As String = LatestRelease) As Task(Of Version)
            Try
                Return ReadVersion(Await Client.GetStringAsync(address))
            Catch ex As Exception When TypeOf ex Is HttpRequestException OrElse TypeOf ex Is TaskCanceledException
                Debug.WriteLine($"Update check: {ex.Message}")
                Return Nothing
            End Try
        End Function

        ''' <summary>Reads the version from the answer of GitHub, for example 1.12.0 from the tag "v1.12.0".</summary>
        Public Function ReadVersion(answer As String) As Version
            Try
                Using document = JsonDocument.Parse(answer)
                    Dim tag As JsonElement = Nothing
                    If document.RootElement.ValueKind <> JsonValueKind.Object OrElse Not document.RootElement.TryGetProperty("tag_name", tag) OrElse tag.ValueKind <> JsonValueKind.String Then Return Nothing
                    Dim found As Version = Nothing
                    Return If(Version.TryParse(tag.GetString().TrimStart("v"c), found), found, Nothing)
                End Using
            Catch ex As JsonException
                Return Nothing
            End Try
        End Function

        Public Function Compare(latest As Version) As UpdateState
            If latest Is Nothing Then Return UpdateState.Failed
            Return If(latest > New Version(AboutInfo.AppVersion), UpdateState.Available, UpdateState.UpToDate)
        End Function
    End Module
End Namespace
