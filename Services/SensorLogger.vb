Imports System.Globalization
Imports System.IO
Imports System.Text
Imports PCPeek.Models

Namespace Services
    ''' <summary>Writes readings to a CSV file: one row per measurement, one column per sensor.</summary>
    Public Class SensorLogger
        Implements IDisposable

        Public Shared ReadOnly Folder As String = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "PCPeek")

        Private _writer As StreamWriter
        Private _sensorIds As List(Of String)

        Public ReadOnly Property IsRunning As Boolean
            Get
                Return _writer IsNot Nothing
            End Get
        End Property

        Public Property FilePath As String = ""
        Public Property RowCount As Integer
        Public Property StartedAt As Date
        ''' <summary>Nothing means: until stopped.</summary>
        Public Property EndsAt As Date?

        Public Sub Start(folderPath As String, sensors As IReadOnlyList(Of SensorReading), duration As TimeSpan?, now As Date)
            StopLogging()
            Directory.CreateDirectory(folderPath)
            FilePath = Path.Combine(folderPath, $"pcpeek_{now:yyyy-MM-dd_HH-mm-ss}.csv")
            RowCount = 0
            StartedAt = now
            EndsAt = If(duration.HasValue, now + duration.Value, CType(Nothing, Date?))
            _sensorIds = sensors.Select(Function(sensor) sensor.Id).ToList()

            ' The byte order mark tells Excel that the file is UTF-8, otherwise "°C" is garbled.
            _writer = New StreamWriter(FilePath, False, New UTF8Encoding(True)) With {.AutoFlush = True}
            Dim titles = sensors.Select(Function(sensor) $"{SensorNames.Display(sensor.Hardware)} | {SensorNames.Display(sensor.Name)} | {Strings.T("Kind." & sensor.Kind.ToString())} [{SensorFormat.Unit(sensor.Kind)}]")
            WriteRow({Strings.T("Log.Time")}.Concat(titles))
        End Sub

        ''' <summary>Adds one row. Stops by itself when the time is up.</summary>
        Public Sub Write(readings As IReadOnlyList(Of SensorReading), now As Date)
            If Not IsRunning Then Return
            If EndsAt.HasValue AndAlso now >= EndsAt.Value Then
                StopLogging()
                Return
            End If

            Dim values As New Dictionary(Of String, Single?)()
            For Each reading In readings
                values(reading.Id) = reading.Value
            Next
            Dim cells = _sensorIds.Select(
                Function(id)
                    Dim value As Single? = Nothing
                    values.TryGetValue(id, value)
                    Return If(value.HasValue, value.Value.ToString("0.###", CultureInfo.CurrentCulture), "")
                End Function)
            WriteRow({now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}.Concat(cells))
            RowCount += 1
        End Sub

        Public Sub StopLogging()
            Dim writer = _writer
            _writer = Nothing
            writer?.Dispose()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            StopLogging()
        End Sub

        Private Sub WriteRow(cells As IEnumerable(Of String))
            ' Countries with a decimal comma use the semicolon as separator, and so does their Excel.
            Dim separator = If(CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator = ",", ";", ",")
            _writer.WriteLine(String.Join(separator, cells.Select(Function(cell) Escape(cell, separator))))
        End Sub

        Private Shared Function Escape(cell As String, separator As String) As String
            If Not (cell.Contains(separator) OrElse cell.Contains(""""c) OrElse cell.Contains(vbLf)) Then Return cell
            Return """" & cell.Replace("""", """""") & """"
        End Function
    End Class
End Namespace
