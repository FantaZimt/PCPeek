Imports System.IO
Imports System.Text.Json
Imports PCPeek.Models

Namespace Services
    ''' <summary>The stored reports, one file each in %LocalAppData%\PCPeek\games.</summary>
    Public Class GameReports
        ''' <summary>The oldest ones make room for new ones.</summary>
        Public Const MostReports As Integer = 200

        Private Shared ReadOnly Folder As String = Path.Combine(AppSettings.Folder, "games")

        ''' <summary>Newest first.</summary>
        Public ReadOnly Property Items As New List(Of GameReport)()

        Public Sub New()
            If Not Directory.Exists(Folder) Then Return
            For Each file In Directory.EnumerateFiles(Folder, "*.json")
                Try
                    Dim report = JsonSerializer.Deserialize(Of GameReport)(IO.File.ReadAllText(file))
                    ' The files can be edited by hand, so nothing in them is taken for granted.
                    If report Is Nothing OrElse String.IsNullOrEmpty(report.Game) OrElse report.Values Is Nothing OrElse report.Series Is Nothing Then Continue For
                    report.Values.RemoveAll(Function(entry) entry Is Nothing)
                    ' The app could not name unknown benchmarks or results.
                    If report.Benchmark.HasValue AndAlso Not [Enum].IsDefined(report.Benchmark.Value) Then Continue For
                    If report.Results Is Nothing Then report.Results = New List(Of BenchmarkValue)()
                    report.Results.RemoveAll(Function(entry) entry Is Nothing OrElse Not Strings.Has("Bench." & entry.Key))
                    report.FilePath = file
                    Items.Add(report)
                Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is JsonException OrElse TypeOf ex Is UnauthorizedAccessException
                    Debug.WriteLine($"Report not loaded: {ex.Message}")
                End Try
            Next
            Items.Sort(Function(first, second) second.StartedAt.CompareTo(first.StartedAt))
        End Sub

        ''' <summary>Returns an empty text, or why the report could not be stored.</summary>
        Public Function Add(report As GameReport) As String
            Items.Insert(0, report)
            Try
                Directory.CreateDirectory(Folder)
                report.FilePath = FindFreePath(report.StartedAt)
                IO.File.WriteAllText(report.FilePath, JsonSerializer.Serialize(report))
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Return ex.Message
            End Try
            While Items.Count > MostReports
                Remove(Items(Items.Count - 1))
            End While
            Return ""
        End Function

        ' An existing report is never overwritten.
        Private Shared Function FindFreePath(startedAt As Date) As String
            Dim name = startedAt.ToString("yyyy-MM-dd_HH-mm-ss", Globalization.CultureInfo.InvariantCulture)
            Dim candidate = Path.Combine(Folder, name & ".json")
            Dim number = 2
            While IO.File.Exists(candidate)
                candidate = Path.Combine(Folder, $"{name}_{number}.json")
                number += 1
            End While
            Return candidate
        End Function

        Public Sub Remove(report As GameReport)
            Items.Remove(report)
            Try
                If report.FilePath <> "" Then IO.File.Delete(report.FilePath)
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Debug.WriteLine($"Report not deleted: {ex.Message}")
            End Try
        End Sub

        ''' <summary>The report of the same game before this one, or Nothing.</summary>
        Public Function FindPrevious(report As GameReport) As GameReport
            Return Items.Where(Function(other) other.Game = report.Game AndAlso other.StartedAt < report.StartedAt).OrderByDescending(Function(other) other.StartedAt).FirstOrDefault()
        End Function
    End Class
End Namespace
