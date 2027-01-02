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

        ''' <summary>The type filter. Only the page with all sensors offers it.</summary>
        Public ReadOnly Property ActiveFilter As String
            Get
                Return If(Page = AllSensors, KindFilter, "All")
            End Get
        End Property

        ''' <summary>True for a mixed selection, which is listed without a heading per type.</summary>
        Public ReadOnly Property IsSelection As Boolean
            Get
                Return Page = Favorites OrElse IsSearching OrElse ActiveFilter <> "All"
            End Get
        End Property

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
    ''' Turns the sensors into two lists: the groups on the left, and the lines of the chosen group on the right.
    ''' </summary>
    Public Class SensorTree
        ' Devices with so few sensors need no extra level for the sensor type.
        Private Const FewSensors As Integer = 8

        ' Rows are reused, so the window only has to add or remove what really changed.
        Private ReadOnly _rows As New Dictionary(Of String, TableRow)()
        ' The group the user has clicked, separately for every page and search.
        Private ReadOnly _chosen As New Dictionary(Of String, String)()

        ''' <summary>The order of the cards, chosen by the user.</summary>
        Public Property Order As New GroupOrder()
        ''' <summary>The list on the left.</summary>
        Public Property Groups As New List(Of TableRow)()
        ''' <summary>The group whose sensors are shown, or Nothing if there are no sensors.</summary>
        Public Property Selected As HeadingRow
        ''' <summary>Name of the device if the page shows only one, otherwise empty.</summary>
        Public Property DeviceName As String = ""
        ''' <summary>Number of sensors on the page, including those in other groups.</summary>
        Public Property VisibleCount As Integer
        ''' <summary>Number of sensors that were left out because they are inactive.</summary>
        Public Property InactiveCount As Integer
        ''' <summary>False if the column with the type of each sensor would be empty or the same everywhere.</summary>
        Public Property ShowsType As Boolean

        ''' <summary>Fills Groups and returns the lines of the chosen one.</summary>
        Public Function Build(sensors As IEnumerable(Of SensorModel), view As TreeQuery) As List(Of TableRow)
            Dim matching = sensors.Where(Function(sensor) BelongsToPage(sensor, view)).ToList()
            Dim visible = matching.Where(Function(sensor) view.ShowInactive OrElse sensor.IsActive OrElse sensor.IsFavorite).ToList()
            VisibleCount = visible.Count
            InactiveCount = matching.Where(Function(sensor) Not sensor.IsActive AndAlso Not sensor.IsFavorite).Count()

            Dim devices = GetDevices(visible)
            BuildGroups(devices, visible, view)

            Dim lines As New List(Of TableRow)()
            If TypeOf Selected Is KindRow Then
                AddSensors(lines, Selected.Sensors, view, False)
            ElseIf TypeOf Selected Is DeviceRow Then
                AddDevice(lines, Selected.Sensors, view)
            Else
                For Each device In devices
                    lines.Add(GetDevice(device, view))
                    AddDevice(lines, device, view)
                Next
            End If
            ShowsType = lines.OfType(Of SensorRow)().Where(Function(line) line.Detail <> "").Select(Function(line) line.Detail).Distinct().Count() > 1
            UpdateSummaries(Groups.Concat(lines))
            Return lines
        End Function

        ''' <summary>Refreshes the live texts in the headings.</summary>
        Public Shared Sub UpdateSummaries(rows As IEnumerable(Of TableRow))
            For Each heading In rows.OfType(Of HeadingRow)().Distinct()
                Dim readings = heading.Sensors.Select(Function(sensor) sensor.Reading).ToList()
                If TypeOf heading Is DeviceRow Then
                    heading.Summary = SensorPicker.Describe(DirectCast(heading, DeviceRow).Category, readings)
                ElseIf TypeOf heading Is KindRow Then
                    heading.Summary = SensorPicker.DescribeRange(DirectCast(heading, KindRow).Kind, readings)
                End If
            Next
        End Sub

        ''' <summary>Remembers which group the user wants to see on this page.</summary>
        Public Sub Choose(heading As HeadingRow, view As TreeQuery)
            _chosen(GetPlace(view)) = heading.Key
        End Sub

        ''' <summary>Remembers a new order of the cards: either of devices, or of the groups of one device.</summary>
        Public Sub Arrange(headings As List(Of HeadingRow), sensors As IEnumerable(Of SensorModel))
            If TypeOf headings(0) Is KindRow Then
                Dim id = headings(0).Sensors(0).Reading.HardwareId
                Dim kinds = SplitKinds(sensors.Where(Function(sensor) sensor.Reading.HardwareId = id), id).Select(Function(group) group.Key.ToString())
                Order.Kinds(id) = GroupOrder.Merge(Order.GetKinds(id), kinds, headings.Select(Function(heading) DirectCast(heading, KindRow).Kind.ToString()).ToList())
            Else
                Dim devices = GetDevices(sensors).Select(Function(device) device(0).Reading.HardwareId)
                Order.Devices = GroupOrder.Merge(Order.Devices, devices, headings.Select(Function(heading) heading.Sensors(0).Reading.HardwareId).ToList())
            End If
        End Sub

        Private Function GetDevices(sensors As IEnumerable(Of SensorModel)) As List(Of List(Of SensorModel))
            Dim devices = sensors.
                GroupBy(Function(sensor) sensor.Reading.HardwareId).
                OrderBy(Function(device) device.First().Reading.Category).
                ThenBy(Function(device) device.Min(Function(sensor) sensor.Index)).
                Select(Function(device) device.ToList())
            Return GroupOrder.Sort(devices, Order.Devices, Function(device) device(0).Reading.HardwareId)
        End Function

        Private Function SplitKinds(sensors As IEnumerable(Of SensorModel), deviceId As String) As List(Of IGrouping(Of ReadingKind, SensorModel))
            Dim kinds = sensors.GroupBy(Function(sensor) sensor.Reading.Kind).OrderBy(Function(group) SensorRules.KindOrder(group.Key))
            Return GroupOrder.Sort(kinds, Order.GetKinds(deviceId), Function(group) group.Key.ToString())
        End Function

        ''' <summary>The next larger group: from a type to its device, from a device to all devices.</summary>
        Public Function GetParent(heading As HeadingRow) As HeadingRow
            If TypeOf heading Is KindRow Then
                Dim id = heading.Sensors(0).Reading.HardwareId
                Return If(Groups.OfType(Of DeviceRow)().FirstOrDefault(Function(device) device.MarkKey = id), heading)
            End If
            Return If(DirectCast(Groups.OfType(Of AllRow)().FirstOrDefault(), HeadingRow), heading)
        End Function

        ''' <summary>Forgets all rows, needed after a language change. The chosen groups stay.</summary>
        Public Sub ClearRows()
            _rows.Clear()
        End Sub

        Private Sub BuildGroups(devices As List(Of List(Of SensorModel)), visible As List(Of SensorModel), view As TreeQuery)
            Groups = New List(Of TableRow)()
            Selected = Nothing
            DeviceName = ""
            If devices.Count = 0 Then Return

            Dim chosenKey As String = Nothing
            _chosen.TryGetValue(GetPlace(view), chosenKey)
            If devices.Count = 1 AndAlso Not view.IsSelection Then
                DeviceName = SensorNames.Display(devices(0)(0).Reading.Hardware)
                Groups.Add(GetDevice(devices(0), view, True))
                Dim kinds = GetKinds(devices(0), view, False)
                If kinds.Count > 1 Then Groups.AddRange(kinds)
                Selected = If(FindGroup(chosenKey), DirectCast(Groups(If(visible.Count > FewSensors AndAlso Groups.Count > 1, 1, 0)), HeadingRow))
            Else
                Dim allKey = GetScope(view) & "*"
                Dim all = GetRow(allKey, Function() New AllRow(allKey, Strings.T("Table.AllDevices")))
                FillHeading(all, visible)
                all.Summary = Strings.T(If(devices.Count = 1, "Table.OneDevice", "Table.Devices"), devices.Count)
                Groups.Add(all)
                For Each device In devices
                    Dim heading = GetDevice(device, view)
                    Groups.Add(heading)
                    ' Only the chosen device shows its types, so the list stays short.
                    If Not view.IsSelection AndAlso device.Count > FewSensors AndAlso IsInside(If(chosenKey, GetDefaultKey(devices, view)), heading.Key) Then
                        Groups.AddRange(GetKinds(device, view, True))
                    End If
                Next
                Selected = If(FindGroup(chosenKey), If(FindGroup(GetDefaultKey(devices, view)), all))
            End If
            ' A page with a single device needs no color to tell the devices apart.
            Dim open = If(DeviceName = "", TryCast(If(TypeOf Selected Is KindRow, GetParent(Selected), Selected), DeviceRow), Nothing)
            For Each heading In Groups.OfType(Of HeadingRow)()
                heading.IsSelected = heading Is Selected
                heading.Part = If(open IsNot Nothing AndAlso (heading Is open OrElse TypeOf heading Is KindRow), open.Category.ToString(), "")
            Next
        End Sub

        Private Function FindGroup(key As String) As HeadingRow
            Return Groups.OfType(Of HeadingRow)().FirstOrDefault(Function(heading) heading.Key = key)
        End Function

        Private Shared Function IsInside(key As String, deviceKey As String) As Boolean
            Return key = deviceKey OrElse key.StartsWith(deviceKey & "#", StringComparison.Ordinal)
        End Function

        ' A selection shows everything it found, a page starts with its first device.
        Private Shared Function GetDefaultKey(devices As List(Of List(Of SensorModel)), view As TreeQuery) As String
            Dim scope = GetScope(view)
            If view.IsSelection Then Return scope & "*"
            If view.Category.HasValue AndAlso view.Category.Value = HardwareCategory.Network Then
                ' Windows lists many unused adapters, often in front of the real one.
                Dim main = SensorPicker.MainNetwork(devices.SelectMany(Function(device) device).Select(Function(sensor) sensor.Reading).ToList())
                If main.Count > 0 Then Return scope & main(0).HardwareId
            End If
            Return scope & devices(0)(0).Reading.HardwareId
        End Function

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
            Return view.ActiveFilter = "All" OrElse view.ActiveFilter = GetFilterName(reading.Kind)
        End Function

        Private Shared Function GetFilterName(kind As ReadingKind) As String
            Select Case kind
                Case ReadingKind.Temperature, ReadingKind.Load, ReadingKind.Clock, ReadingKind.Fan, ReadingKind.Power, ReadingKind.Voltage
                    Return kind.ToString()
                Case Else
                    Return "Other"
            End Select
        End Function

        ' Everything of one device, with a heading per type if there are many sensors.
        Private Sub AddDevice(lines As List(Of TableRow), sensors As IReadOnlyList(Of SensorModel), view As TreeQuery)
            If view.IsSelection OrElse sensors.Count <= FewSensors Then
                AddSensors(lines, sensors, view, True)
                Return
            End If
            For Each kind In GetKinds(sensors, view, Nothing)
                lines.Add(kind)
                AddSensors(lines, kind.Sensors, view, False)
            Next
        End Sub

        Private Sub AddSensors(lines As List(Of TableRow), sensors As IReadOnlyList(Of SensorModel), view As TreeQuery, withType As Boolean)
            For Each sensor In Sorted(sensors, view)
                Dim detail = If(withType, Strings.T("Kind." & sensor.Reading.Kind.ToString()), "")
                lines.Add(GetRow($"{If(withType, "flat", "nested")}|{sensor.Reading.Id}",
                                 Function() New SensorRow(sensor, SensorNames.Display(sensor.Reading.Name), detail)))
            Next
        End Sub

        ''' <param name="isOnlyOne">True if the name of the device already stands above the table.</param>
        Private Function GetDevice(sensors As List(Of SensorModel), view As TreeQuery, Optional isOnlyOne As Boolean = False) As DeviceRow
            Dim first = sensors(0).Reading
            Dim key = GetScope(view) & first.HardwareId
            Dim title = If(isOnlyOne, Strings.T("Table.AllValues"), SensorNames.Display(first.Hardware))
            Dim heading = GetRow(If(isOnlyOne, "only|", "") & key, Function() New DeviceRow(key, title, first.Category))
            FillHeading(heading, sensors)
            Return heading
        End Function

        ''' <param name="isNested">Whether the group stands below its device on the left. Nothing leaves that as it is.</param>
        Private Function GetKinds(sensors As IReadOnlyList(Of SensorModel), view As TreeQuery, isNested As Boolean?) As List(Of KindRow)
            Dim result As New List(Of KindRow)()
            For Each group In SplitKinds(sensors, sensors(0).Reading.HardwareId)
                Dim kind = group.Key
                Dim key = $"{GetScope(view)}{sensors(0).Reading.HardwareId}#{kind}"
                Dim heading = GetRow(key, Function() New KindRow(key, Strings.T("Kind." & kind.ToString()), kind))
                If isNested.HasValue Then heading.IsNested = isNested.Value
                FillHeading(heading, group.ToList())
                result.Add(heading)
            Next
            Return result
        End Function

        Private Shared Sub FillHeading(heading As HeadingRow, sensors As List(Of SensorModel))
            heading.Sensors = sensors
            heading.Count = sensors.Count
            Dim favorites = sensors.Where(Function(sensor) sensor.IsFavorite).Count()
            heading.Favorites = If(favorites = 0, FavoriteShare.None, If(favorites = sensors.Count, FavoriteShare.All, FavoriteShare.Some))
        End Sub

        Private Function GetRow(Of T As TableRow)(key As String, create As Func(Of T)) As T
            Dim row As TableRow = Nothing
            If Not _rows.TryGetValue(key, row) Then
                row = create()
                _rows.Add(key, row)
            End If
            Return DirectCast(row, T)
        End Function

        Private Shared Function GetScope(view As TreeQuery) As String
            Return If(view.IsSearching, "Search", view.Page) & ":"
        End Function

        Private Shared Function GetPlace(view As TreeQuery) As String
            Return $"{view.Page}|{view.ActiveFilter}|{view.SearchText.Trim()}"
        End Function

        Private Shared Function Sorted(sensors As IReadOnlyList(Of SensorModel), view As TreeQuery) As IEnumerable(Of SensorModel)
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
