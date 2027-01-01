Imports PCPeek.Models

Namespace Services
    Public Enum SortColumn
        None
        Name
        Value
        Minimum
        Average
        Maximum
    End Enum

    ''' <summary>What the user currently wants to see.</summary>
    Public Class TreeQuery
        Public Const Dashboard As String = "Dashboard"
        Public Const Favorites As String = "Favorites"
        Public Const AllSensors As String = "AllSensors"

        Public Property Page As String = Dashboard
        Public Property KindFilter As String = "All"
        Public Property SearchText As String = ""
        Public Property ShowInactive As Boolean
        Public Property Sort As SortColumn
        Public Property SortDescending As Boolean

        Public ReadOnly Property IsSearching As Boolean
            Get
                Return Not String.IsNullOrWhiteSpace(SearchText)
            End Get
        End Property

        ''' <summary>Nothing if the page is not limited to one category.</summary>
        Public ReadOnly Property Category As HardwareCategory?
            Get
                Dim parsed As HardwareCategory
                If [Enum].TryParse(Page, parsed) Then Return parsed
                Return Nothing
            End Get
        End Property
    End Class

    ''' <summary>
    ''' Turns the sensors into the flat list of lines the table shows. Closed sections produce no lines,
    ''' so the window never has to deal with sensors nobody is looking at.
    ''' </summary>
    Public Class SensorTree
        ' Small groups stay open and need no extra level for the sensor type.
        Private Const FewDevices As Integer = 3
        Private Const FewSensors As Integer = 8

        ' Rows are reused, so the window only has to add or remove what really changed.
        Private ReadOnly _rows As New Dictionary(Of String, TableRow)()
        Private ReadOnly _clicked As New Dictionary(Of String, Boolean)()
        Private ReadOnly _clickedAll As New Dictionary(Of String, Boolean)()

        ''' <summary>Number of sensors in the last result, including those in closed sections.</summary>
        Public Property VisibleCount As Integer
        ''' <summary>Number of sensors that were left out because they are inactive.</summary>
        Public Property InactiveCount As Integer
        ''' <summary>False if the column with the type of each sensor would be mostly empty or the same everywhere.</summary>
        Public Property ShowsType As Boolean

        Public Function Build(sensors As IEnumerable(Of SensorModel), view As TreeQuery) As List(Of TableRow)
            Dim result As New List(Of TableRow)()
            Dim matching = sensors.Where(Function(sensor) BelongsToPage(sensor, view)).ToList()
            Dim visible = matching.Where(Function(sensor) view.ShowInactive OrElse sensor.IsActive OrElse sensor.IsFavorite).ToList()
            VisibleCount = visible.Count
            InactiveCount = matching.Where(Function(sensor) Not sensor.IsActive AndAlso Not sensor.IsFavorite).Count()

            Dim devices = visible.
                GroupBy(Function(sensor) sensor.Reading.HardwareId).
                OrderBy(Function(device) device.First().Reading.Category).
                ThenBy(Function(device) device.Min(Function(sensor) sensor.Index)).
                Select(Function(device) device.ToList()).ToList()
            Dim withType = devices.Where(Function(device) device.Count <= FewSensors).Sum(Function(device) device.Count)
            ShowsType = Not view.Category.HasValue OrElse view.KindFilter = "Other" OrElse
                        (view.KindFilter = "All" AndAlso (view.IsSearching OrElse withType * 2 > visible.Count))
            For Each device In devices
                AddDevice(result, device, view, devices.Count)
            Next
            UpdateSummaries(result)
            Return result
        End Function

        ''' <summary>Refreshes the live texts in the headings.</summary>
        Public Shared Sub UpdateSummaries(rows As IEnumerable(Of TableRow))
            For Each heading In rows.OfType(Of HeadingRow)()
                Dim readings = heading.Sensors.Select(Function(sensor) sensor.Reading).ToList()
                Dim device = TryCast(heading, DeviceRow)
                If device IsNot Nothing Then
                    heading.Summary = SensorPicker.Describe(device.Category, readings)
                Else
                    heading.Summary = SensorPicker.DescribeRange(DirectCast(heading, KindRow).Kind, readings)
                End If
            Next
        End Sub

        Public Sub Toggle(heading As HeadingRow)
            _clicked(heading.Key) = Not heading.IsExpanded
        End Sub

        ''' <summary>Opens or closes everything on the current page.</summary>
        Public Sub SetAll(view As TreeQuery, expanded As Boolean)
            Dim scope = GetScope(view)
            For Each key In _clicked.Keys.Where(Function(clickedKey) clickedKey.StartsWith(scope, StringComparison.Ordinal)).ToList()
                _clicked.Remove(key)
            Next
            _clickedAll(scope) = expanded
        End Sub

        ''' <summary>Forgets all rows, needed after a language change. What is open stays open.</summary>
        Public Sub ClearRows()
            _rows.Clear()
        End Sub

        Private Shared Function BelongsToPage(sensor As SensorModel, view As TreeQuery) As Boolean
            Dim reading = sensor.Reading
            If view.IsSearching Then
                ' English names keep working in German, because guides and forums use them.
                Dim haystack = $"{reading.Hardware} {reading.Name} {SensorNames.Display(reading.Hardware)} {SensorNames.Display(reading.Name)} {Strings.T("Kind." & reading.Kind.ToString())} {reading.Kind}"
                Dim words = view.SearchText.Split(" "c, StringSplitOptions.RemoveEmptyEntries)
                If Not words.All(Function(word) haystack.Contains(word, StringComparison.OrdinalIgnoreCase)) Then Return False
            End If

            If view.Page = TreeQuery.Favorites Then Return sensor.IsFavorite
            If view.Category.HasValue AndAlso reading.Category <> view.Category.Value Then Return False
            Return view.KindFilter = "All" OrElse view.KindFilter = GetFilterName(reading.Kind)
        End Function

        Private Shared Function GetFilterName(kind As ReadingKind) As String
            Select Case kind
                Case ReadingKind.Temperature, ReadingKind.Load, ReadingKind.Clock, ReadingKind.Fan, ReadingKind.Power, ReadingKind.Voltage
                    Return kind.ToString()
                Case Else
                    Return "Other"
            End Select
        End Function

        Private Sub AddDevice(result As List(Of TableRow), sensors As List(Of SensorModel), view As TreeQuery, deviceCount As Integer)
            Dim first = sensors(0).Reading
            Dim isSelection = view.Page = TreeQuery.Favorites OrElse view.IsSearching
            Dim key = GetScope(view) & first.HardwareId
            Dim heading = GetRow(key, Function() New DeviceRow(key, SensorNames.Display(first.Hardware), Strings.T("Page." & first.Category.ToString()), first.Category))
            FillHeading(heading, sensors, isSelection OrElse view.KindFilter <> "All" OrElse
                                          (view.Page <> TreeQuery.AllSensors AndAlso deviceCount <= FewDevices))
            result.Add(heading)
            If Not heading.IsExpanded Then Return

            If isSelection OrElse view.KindFilter <> "All" OrElse sensors.Count <= FewSensors Then
                For Each sensor In Sorted(sensors, view)
                    result.Add(GetSensorRow("flat", sensor, Strings.T("Kind." & sensor.Reading.Kind.ToString()), False))
                Next
                Return
            End If

            For Each group In sensors.GroupBy(Function(sensor) sensor.Reading.Kind).OrderBy(Function(kindGroup) SensorRules.KindOrder(kindGroup.Key))
                Dim kind = group.Key
                Dim members = group.ToList()
                Dim kindKey = $"{key}#{kind}"
                Dim kindHeading = GetRow(kindKey, Function() New KindRow(kindKey, Strings.T("Kind." & kind.ToString()), kind))
                FillHeading(kindHeading, members, members.Count <= FewSensors)
                result.Add(kindHeading)
                If kindHeading.IsExpanded Then
                    For Each sensor In Sorted(members, view)
                        result.Add(GetSensorRow("nested", sensor, "", True))
                    Next
                End If
            Next
        End Sub

        Private Sub FillHeading(heading As HeadingRow, sensors As List(Of SensorModel), openByDefault As Boolean)
            heading.Sensors = sensors
            heading.Count = sensors.Count
            Dim favorites = sensors.Where(Function(sensor) sensor.IsFavorite).Count()
            heading.Favorites = If(favorites = 0, FavoriteShare.None, If(favorites = sensors.Count, FavoriteShare.All, FavoriteShare.Some))
            Dim scope = heading.Key.Substring(0, heading.Key.IndexOf(":"c) + 1)
            Dim expanded As Boolean
            If Not _clicked.TryGetValue(heading.Key, expanded) AndAlso Not _clickedAll.TryGetValue(scope, expanded) Then expanded = openByDefault
            heading.IsExpanded = expanded
        End Sub

        Private Function GetSensorRow(place As String, sensor As SensorModel, detail As String, isNested As Boolean) As TableRow
            Return GetRow($"{place}|{sensor.Reading.Id}", Function() New SensorRow(sensor, SensorNames.Display(sensor.Reading.Name), detail, isNested))
        End Function

        Private Function GetRow(Of T As TableRow)(key As String, create As Func(Of T)) As T
            Dim row As TableRow = Nothing
            If Not _rows.TryGetValue(key, row) Then
                row = create()
                _rows.Add(key, row)
            End If
            Return DirectCast(row, T)
        End Function

        ' Every page remembers separately what is open.
        Private Shared Function GetScope(view As TreeQuery) As String
            Return If(view.IsSearching, "Search", view.Page) & ":"
        End Function

        Private Shared Function Sorted(sensors As List(Of SensorModel), view As TreeQuery) As IEnumerable(Of SensorModel)
            If view.Sort = SortColumn.Name Then
                Dim comparer = StringComparer.CurrentCultureIgnoreCase
                Return If(view.SortDescending,
                          sensors.OrderByDescending(Function(sensor) SensorNames.Display(sensor.Reading.Name), comparer),
                          sensors.OrderBy(Function(sensor) SensorNames.Display(sensor.Reading.Name), comparer)).ThenBy(Function(sensor) sensor.Index)
            End If

            Dim standard = sensors.
                OrderBy(Function(sensor) SensorRules.KindOrder(sensor.Reading.Kind)).
                ThenBy(Function(sensor) If(view.Sort <> SortColumn.None AndAlso Not GetNumber(sensor, view.Sort).HasValue, 1, 0))
            If view.Sort = SortColumn.None Then Return standard.ThenBy(Function(sensor) sensor.Index)
            If view.SortDescending Then Return standard.ThenByDescending(Function(sensor) GetNumber(sensor, view.Sort)).ThenBy(Function(sensor) sensor.Index)
            Return standard.ThenBy(Function(sensor) GetNumber(sensor, view.Sort)).ThenBy(Function(sensor) sensor.Index)
        End Function

        Private Shared Function GetNumber(sensor As SensorModel, column As SortColumn) As Single?
            Select Case column
                Case SortColumn.Minimum : Return sensor.Reading.Minimum
                Case SortColumn.Average : Return sensor.Reading.Average
                Case SortColumn.Maximum : Return sensor.Reading.Maximum
                Case Else : Return sensor.Reading.Value
            End Select
        End Function
    End Class
End Namespace
