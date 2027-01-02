Imports System.Windows.Input
Imports PCPeek.Models
Imports PCPeek.Services
Imports PCPeek.Views

' The card above the sensor table: one sensor in large, with its graph.
Partial Class MainWindow
    ' For every sensor, so the graph is already filled when one is clicked.
    Private ReadOnly _history As New Dictionary(Of String, List(Of SeriesPoint))()
    ' The sensor the user has clicked, separately for every group.
    Private ReadOnly _chosenSensors As New Dictionary(Of String, String)()

    Private Sub KeepHistory(readings As List(Of SensorReading))
        Dim now = Date.UtcNow
        For Each reading In readings
            Dim points As List(Of SeriesPoint) = Nothing
            If Not _history.TryGetValue(reading.Id, points) Then
                points = New List(Of SeriesPoint)()
                _history.Add(reading.Id, points)
            End If
            points.Add(New SeriesPoint(now, reading.Value))
            Dim expired = 0
            While now - points(expired).Time > Sparkline.Window
                expired += 1
            End While
            If expired > 0 Then points.RemoveRange(0, expired)
        Next
        For Each id In _history.Keys.Where(Function(key) Not _sensorsById.ContainsKey(key)).ToList()
            _history.Remove(id)
        Next
    End Sub

    Private Sub ShowSensorCard()
        If Not SensorPanel.IsVisible Then Return
        Dim lines = _rows.OfType(Of SensorRow)().ToList()
        Dim chosenId As String = Nothing
        If _tree.Selected IsNot Nothing Then _chosenSensors.TryGetValue(_tree.Selected.Key, chosenId)
        Dim chosen = If(lines.FirstOrDefault(Function(line) line.Sensor.Reading.Id = chosenId),
                        If(lines.FirstOrDefault(Function(line) line.Sensor.IsKeySensor), lines.FirstOrDefault()))
        For Each line In lines
            line.IsSelected = line Is chosen
        Next
        SensorCard.Visibility = VisibleIf(chosen IsNot Nothing)
        SensorTable.Visibility = SensorCard.Visibility
        If chosen Is Nothing Then Return

        SensorCard.DataContext = chosen
        Dim reading = chosen.Sensor.Reading
        ' Where several devices are listed, the name alone does not say which one is meant.
        Dim isMixed = TypeOf _tree.Selected Is AllRow
        CardTitle.Text = If(isMixed, $"{SensorNames.Display(reading.Hardware)}  ·  {chosen.Name}", chosen.Name)
        ShowSensorGraph(reading)
    End Sub

    Private Sub ShowSensorGraph(reading As SensorReading)
        Dim points As List(Of SeriesPoint) = Nothing
        If Not _history.TryGetValue(reading.Id, points) Then points = New List(Of SeriesPoint)()
        Dim values = points.Where(Function(point) point.Value.HasValue).Select(Function(point) CDbl(point.Value.Value)).ToList()
        CardGraphArea.Visibility = If(values.Count > 1, Visibility.Visible, Visibility.Hidden)
        If values.Count < 2 Then Return

        Dim scale = GraphScale.Fit(reading.Kind, values.Min(), values.Max())
        CardGraph.Lowest = scale.Low
        CardGraph.Highest = scale.High
        CardGraphTop.Text = SensorFormat.Format(reading.Kind, CSng(scale.High))
        CardGraphBottom.Text = SensorFormat.Format(reading.Kind, CSng(scale.Low))
        CardGraphSpan.Text = Strings.T("Table.GraphSpan", CInt(Sparkline.Window.TotalMinutes))
        CardGraph.Show(points)
    End Sub

    Private Sub ChooseSensor(line As SensorRow)
        If line Is Nothing OrElse _tree.Selected Is Nothing Then Return
        _chosenSensors(_tree.Selected.Key) = line.Sensor.Reading.Id
        ShowSensorCard()
    End Sub

    Private Sub SensorList_Click(sender As Object, e As MouseButtonEventArgs)
        ChooseSensor(TryCast(TryCast(e.OriginalSource, FrameworkElement)?.DataContext, SensorRow))
        SensorList.Focus()
    End Sub

    Private Sub SensorList_KeyDown(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Up AndAlso e.Key <> Key.Down Then Return
        e.Handled = True
        Dim lines = _rows.OfType(Of SensorRow)().ToList()
        Dim target = lines.FindIndex(Function(line) line.IsSelected) + If(e.Key = Key.Down, 1, -1)
        If target < 0 OrElse target >= lines.Count Then Return
        ChooseSensor(lines(target))
        SensorList.ScrollIntoView(lines(target))
    End Sub
End Class
