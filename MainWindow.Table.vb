Imports System.Collections.ObjectModel
Imports PCPeek.Models
Imports PCPeek.Services

' The sensor tree with search, filters, sorting and favorites.
Partial Class MainWindow
    Private ReadOnly _sensorsById As New Dictionary(Of String, SensorModel)()
    Private ReadOnly _tree As New SensorTree()
    Private ReadOnly _query As New TreeQuery()
    Private _rows As New ObservableCollection(Of TableRow)()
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
            SensorTree.UpdateSummaries(_rows)
        End If
    End Sub

    ''' <param name="startAtTop">True for a new page; False keeps the scroll position.</param>
    Private Sub RebuildTable(startAtTop As Boolean)
        If Not _isReady OrElse SensorPanel.Visibility <> Visibility.Visible Then Return
        Dim lines = _tree.Build(_sensorsById.Values, _query)
        Dim typeWidth = If(_tree.ShowsType, New GridLength(1.3, GridUnitType.Star), New GridLength(0))
        If Not typeWidth.Equals(Resources("TypeColumn")) Then Resources("TypeColumn") = typeWidth
        If startAtTop Then
            _rows = New ObservableCollection(Of TableRow)(lines)
            SensorList.ItemsSource = _rows
            If lines.Count > 0 Then SensorList.ScrollIntoView(lines(0))
        Else
            ReplaceChangedLines(lines)
        End If
        ApplyRowMarks()
        ShowTableText()
    End Sub

    ' Leaves equal lines at the start and end alone and exchanges only the part between them.
    Private Sub ReplaceChangedLines(lines As List(Of TableRow))
        Dim same = 0
        While same < lines.Count AndAlso same < _rows.Count AndAlso lines(same) Is _rows(same)
            same += 1
        End While
        Dim sameAtEnd = 0
        While sameAtEnd < lines.Count - same AndAlso sameAtEnd < _rows.Count - same AndAlso
              lines(lines.Count - 1 - sameAtEnd) Is _rows(_rows.Count - 1 - sameAtEnd)
            sameAtEnd += 1
        End While

        For index = _rows.Count - sameAtEnd - 1 To same Step -1
            _rows.RemoveAt(index)
        Next
        For index = same To lines.Count - sameAtEnd - 1
            _rows.Insert(index, lines(index))
        Next
    End Sub

    Private Sub ShowTableText()
        If Not _isReady Then Return
        If _query.IsSearching Then
            TableTitle.Text = Strings.T("Table.Results")
        Else
            TableTitle.Text = Strings.T("Table.Sensors")
        End If
        InactiveToggle.Content = Strings.T("Table.Inactive", _tree.InactiveCount)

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

    Private Sub Heading_Click(sender As Object, e As RoutedEventArgs)
        Dim heading = TryCast(DirectCast(sender, FrameworkElement).DataContext, HeadingRow)
        If heading Is Nothing Then Return
        _tree.Toggle(heading)
        RebuildTable(False)
    End Sub

    Private Sub ExpandAll_Click(sender As Object, e As RoutedEventArgs)
        _tree.SetAll(_query, True)
        RebuildTable(True)
    End Sub

    Private Sub CollapseAll_Click(sender As Object, e As RoutedEventArgs)
        _tree.SetAll(_query, False)
        RebuildTable(True)
    End Sub

    Private Sub Favorite_Click(sender As Object, e As RoutedEventArgs)
        Dim row = TryCast(DirectCast(sender, FrameworkElement).DataContext, SensorRow)
        If row Is Nothing Then Return
        SetFavorites({row.Sensor}, Not row.Sensor.IsFavorite)
    End Sub

    ' The star of a device or group: adds everything below it, or removes it if all of it is already there.
    Private Sub GroupFavorite_Click(sender As Object, e As RoutedEventArgs)
        ' The star lies on the heading, which would otherwise also open or close.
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

    Private Sub Inactive_Click(sender As Object, e As RoutedEventArgs)
        _query.ShowInactive = InactiveToggle.IsChecked.GetValueOrDefault()
        _settings.ShowInactive = _query.ShowInactive
        _settings.Save()
        RebuildTable(True)
    End Sub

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

    Private Async Sub Reset_Click(sender As Object, e As RoutedEventArgs)
        ResetButton.IsEnabled = False
        Await Task.Run(Sub() _hardwareService.ResetStatistics())
        ResetButton.IsEnabled = True
    End Sub
End Class
