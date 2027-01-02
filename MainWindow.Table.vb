Imports System.Collections.ObjectModel
Imports PCPeek.Models
Imports PCPeek.Services

' The sensor page: groups on the left, their sensors on the right, with search, filter, sorting and favorites.
Partial Class MainWindow
    Private ReadOnly _sensorsById As New Dictionary(Of String, SensorModel)()
    Private ReadOnly _tree As New SensorTree()
    Private ReadOnly _query As New TreeQuery()
    Private ReadOnly _groups As New ObservableCollection(Of TableRow)()
    Private _rows As New ObservableCollection(Of TableRow)()
    Private _canReset As Boolean
    Private _nextIndex As Integer

    Private Sub UpdateTable(readings As List(Of SensorReading))
        Dim needsRebuild = False
        Dim present As New HashSet(Of String)()
        For Each reading In readings
            present.Add(reading.Id)
            Dim sensor As SensorModel = Nothing
            If _sensorsById.TryGetValue(reading.Id, sensor) Then
                If sensor.Update(reading) Then needsRebuild = True
            Else
                sensor = New SensorModel(reading, _nextIndex) With {.IsFavorite = _settings.Favorites.Contains(reading.Id)}
                _nextIndex += 1
                _sensorsById.Add(reading.Id, sensor)
                needsRebuild = True
            End If
        Next

        ' Devices can disappear while running, for example a USB network adapter.
        Dim gone = _sensorsById.Keys.Where(Function(id) Not present.Contains(id)).ToList()
        If gone.Count > 0 Then
            For Each id In gone
                _sensorsById.Remove(id)
            Next
            _tree.ClearRows()
            needsRebuild = True
        End If

        If needsRebuild Then
            MarkSensors()
            RebuildTable(False)
        Else
            SensorTree.UpdateSummaries(_groups.Concat(_rows))
        End If
        KeepHistory(readings)
        ShowSensorCard()
    End Sub

    ''' <param name="startAtTop">True for a new page; False keeps the scroll position.</param>
    ''' <param name="showsGroup">False leaves the list on the left where it is, because the user has just clicked there.</param>
    Private Sub RebuildTable(startAtTop As Boolean, Optional showsGroup As Boolean = True)
        If Not _isReady OrElse SensorPanel.Visibility <> Visibility.Visible Then Return
        If IsDraggingCard Then
            ' The list must not change under the mouse. Letting go catches up on it.
            If Not startAtTop Then Return
            EndCardDrag(False)
        End If
        _tree.Order = _settings.SensorOrder
        Dim lines = _tree.Build(_sensorsById.Values, _query)
        Dim typeWidth = If(_tree.ShowsType, New GridLength(1.2, GridUnitType.Star), New GridLength(0))
        If Not typeWidth.Equals(Resources("TypeColumn")) Then Resources("TypeColumn") = typeWidth
        ReplaceChangedLines(_groups, _tree.Groups)
        If startAtTop Then
            If showsGroup AndAlso _tree.Selected IsNot Nothing Then GroupList.ScrollIntoView(_tree.Selected)
            _rows = New ObservableCollection(Of TableRow)(lines)
            SensorList.ItemsSource = _rows
            If lines.Count > 0 Then SensorList.ScrollIntoView(lines(0))
        Else
            ReplaceChangedLines(_rows, lines)
        End If
        ApplyRowMarks()
        ShowSensorCard()
        ShowTableText()
    End Sub

    ' Leaves equal lines at the start and end alone and exchanges only the part between them.
    Private Shared Sub ReplaceChangedLines(shown As ObservableCollection(Of TableRow), lines As List(Of TableRow))
        Dim same = 0
        While same < lines.Count AndAlso same < shown.Count AndAlso lines(same) Is shown(same)
            same += 1
        End While
        Dim sameAtEnd = 0
        While sameAtEnd < lines.Count - same AndAlso sameAtEnd < shown.Count - same AndAlso
              lines(lines.Count - 1 - sameAtEnd) Is shown(shown.Count - 1 - sameAtEnd)
            sameAtEnd += 1
        End While

        For index = shown.Count - sameAtEnd - 1 To same Step -1
            shown.RemoveAt(index)
        Next
        For index = same To lines.Count - sameAtEnd - 1
            shown.Insert(index, lines(index))
        Next
    End Sub

    Private Sub ShowTableText()
        If Not _isReady Then Return
        If _query.IsSearching Then
            TableTitle.Text = Strings.T("Table.Results")
        Else
            TableTitle.Text = If(_tree.DeviceName <> "", _tree.DeviceName, Strings.T("Table.Sensors"))
        End If

        If _engineState = EngineState.Failed OrElse _engineState = EngineState.Retrying Then
            TableSubtitle.Text = _errorText
        ElseIf _sensorsById.Count = 0 Then
            TableSubtitle.Text = Strings.T("Table.Searching")
        Else
            TableSubtitle.Text = Strings.T("Table.Count", _tree.VisibleCount, _sensorsById.Count)
        End If

        Dim isEmpty = _rows.Count = 0 AndAlso _sensorsById.Count > 0
        EmptyText.Visibility = VisibleIf(isEmpty)
        If _query.IsSearching Then
            EmptyText.Text = Strings.T("Table.NoMatch")
        ElseIf _query.Page = TreeQuery.Favorites Then
            EmptyText.Text = Strings.T("Table.NoFavorites")
        Else
            EmptyText.Text = Strings.T("Table.Empty")
        End If
    End Sub

    Private Sub Group_Click(sender As Object, e As RoutedEventArgs)
        Dim heading = TryCast(DirectCast(sender, FrameworkElement).DataContext, HeadingRow)
        If heading Is Nothing Then Return
        ' A second click takes the choice back.
        _tree.Choose(If(heading.IsSelected, _tree.GetParent(heading), heading), _query)
        RebuildTable(True, False)
    End Sub

    Private Sub Favorite_Click(sender As Object, e As RoutedEventArgs)
        Dim row = TryCast(DirectCast(sender, FrameworkElement).DataContext, SensorRow)
        If row Is Nothing Then Return
        SetFavorites({row.Sensor}, Not row.Sensor.IsFavorite)
    End Sub

    ' The star of a device or group: adds everything below it, or removes it if all of it is already there.
    Private Sub GroupFavorite_Click(sender As Object, e As RoutedEventArgs)
        ' The star lies on the group, which would otherwise also be chosen.
        e.Handled = True
        Dim heading = TryCast(DirectCast(sender, FrameworkElement).DataContext, HeadingRow)
        If heading Is Nothing Then Return
        SetFavorites(heading.Sensors, heading.Favorites <> FavoriteShare.All)
    End Sub

    Private Sub SetFavorites(sensors As IEnumerable(Of SensorModel), isFavorite As Boolean)
        For Each sensor In sensors.ToList()
            Dim id = sensor.Reading.Id
            sensor.IsFavorite = isFavorite
            _settings.Favorites.Remove(id)
            If isFavorite Then _settings.Favorites.Add(id)
        Next
        _settings.Save()
        RebuildTable(False)
    End Sub

    Private Sub SearchBox_TextChanged(sender As Object, e As TextChangedEventArgs)
        SearchHint.Visibility = VisibleIf(SearchBox.Text.Length = 0)
        _query.SearchText = SearchBox.Text
        RebuildTable(True)
    End Sub

    Private Sub Kind_Checked(sender As Object, e As RoutedEventArgs)
        _query.KindFilter = CStr(DirectCast(sender, RadioButton).Tag)
        RebuildTable(True)
    End Sub

    ' ----- Menu with the three dots -----

    Private Sub TableMenu_Click(sender As Object, e As RoutedEventArgs)
        Dim menu = CreateTableMenu()
        menu.PlacementTarget = TableMenuButton
        menu.Placement = Primitives.PlacementMode.Bottom
        menu.IsOpen = True
    End Sub

    Private Function CreateTableMenu() As ContextMenu
        Dim menu As New ContextMenu() With {.Style = DirectCast(FindResource("TrayMenu"), Style)}
        Dim reset = AddMarkEntry(menu, Strings.T("Table.Reset"), AddressOf ResetStatistics)
        reset.ToolTip = Strings.T("Table.ResetHint")
        reset.IsEnabled = _canReset
        Dim inactive = AddMarkEntry(menu, Strings.T("Table.Inactive", _tree.InactiveCount) & If(_query.ShowInactive, "  ✓", ""), AddressOf ToggleInactive)
        inactive.ToolTip = Strings.T("Table.InactiveHint")
        If _settings.SensorOrder.IsChanged() Then AddMarkEntry(menu, Strings.T("Table.ResetOrder"), AddressOf ResetCardOrder)
        Return menu
    End Function

    Private Sub ToggleInactive()
        _query.ShowInactive = Not _query.ShowInactive
        _settings.ShowInactive = _query.ShowInactive
        _settings.Save()
        RebuildTable(True)
    End Sub

    Private Async Sub ResetStatistics()
        _canReset = False
        Await Task.Run(Sub() _hardwareService.ResetStatistics())
        _canReset = True
    End Sub

    ' ----- Sorting -----

    ' First click sorts numbers from high to low, the second click reverses, the third restores the standard order.
    Private Sub Sort_Click(sender As Object, e As RoutedEventArgs)
        Dim clicked = [Enum].Parse(Of SortColumn)(CStr(DirectCast(sender, Button).CommandParameter))
        Dim firstDescending = clicked <> SortColumn.Name
        If _query.Sort <> clicked Then
            _query.Sort = clicked
            _query.SortDescending = firstDescending
        ElseIf _query.SortDescending = firstDescending Then
            _query.SortDescending = Not firstDescending
        Else
            _query.Sort = SortColumn.None
        End If

        For Each heading In ColumnHeadings.Children.OfType(Of Button)()
            Dim isSorted = CStr(heading.CommandParameter) = _query.Sort.ToString()
            heading.Tag = If(isSorted, If(_query.SortDescending, "▼", "▲"), "")
        Next
        RebuildTable(True)
    End Sub
End Class
