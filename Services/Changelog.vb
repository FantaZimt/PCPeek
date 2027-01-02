Imports System.Globalization
Imports System.IO
Imports System.Reflection
Imports System.Text.RegularExpressions

Namespace Services
    ''' <summary>What has changed in one version.</summary>
    Public NotInheritable Class ChangelogEntry
        Public Property Version As Version
        Public Property ReleasedOn As Date
        Public ReadOnly Property Lines As New List(Of (Kind As ChangelogLine, Text As String))()

        ''' <summary>The bold beginnings of its points, for example "Changelog".</summary>
        Public Function GetTitles() As IEnumerable(Of String)
            Return Lines.Where(Function(line) line.Kind = ChangelogLine.Point AndAlso line.Text.StartsWith("**", StringComparison.Ordinal)).
                Select(Function(line) line.Text.Split("**")(1).TrimEnd(":"c))
        End Function
    End Class

    Public Enum ChangelogLine
        ''' <summary>For example "New" or "Fixed".</summary>
        Heading
        Point
        Text
    End Enum

    ''' <summary>Reads CHANGELOG.md and CHANGELOG.en.md, which are part of the program. So the page also works without the internet.</summary>
    Public Module Changelog
        ' "## 1.20.0 (2027-01-02)"
        Private ReadOnly VersionLine As New Regex("^## (\d+\.\d+\.\d+) \((\d{4}-\d{2}-\d{2})\)$", RegexOptions.CultureInvariant)

        ''' <summary>Newest first, in the language of the app.</summary>
        Public Function Read() As List(Of ChangelogEntry)
            Using stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(If(Strings.IsGerman, "CHANGELOG.md", "CHANGELOG.en.md"))
                Using reader As New StreamReader(stream)
                    Return Parse(reader.ReadToEnd())
                End Using
            End Using
        End Function

        Public Function Parse(text As String) As List(Of ChangelogEntry)
            Dim entries As New List(Of ChangelogEntry)()
            For Each rawLine In text.Split(CChar(vbLf))
                Dim line = rawLine.Trim()
                Dim match = VersionLine.Match(line)
                If match.Success Then
                    entries.Add(New ChangelogEntry() With {
                        .Version = Version.Parse(match.Groups(1).Value),
                        .ReleasedOn = Date.ParseExact(match.Groups(2).Value, "yyyy-MM-dd", CultureInfo.InvariantCulture)})
                ElseIf line <> "" AndAlso entries.Count > 0 Then
                    Dim lines = entries.Last().Lines
                    If line.StartsWith("### ", StringComparison.Ordinal) Then
                        lines.Add((ChangelogLine.Heading, line.Substring(4)))
                    ElseIf line.StartsWith("- ", StringComparison.Ordinal) Then
                        lines.Add((ChangelogLine.Point, line.Substring(2)))
                    Else
                        lines.Add((ChangelogLine.Text, line))
                    End If
                End If
            Next
            Return entries
        End Function
    End Module
End Namespace
