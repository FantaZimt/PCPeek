Imports System.Windows.Input
Imports System.Windows.Threading
Imports PCPeek.Models
Imports PCPeek.Services
Imports PCPeek.Views

' Rows and columns of the sensor table and the SMART table in colors the user chooses.
Partial Class MainWindow
    Private Shared ReadOnly MarkColors As (Name As String, Code As String)() = {
        ("Red", "#F0524F"), ("Orange", "#FF8A3D"), ("Yellow", "#F2D14B"), ("Green", "#4CC38A"),
        ("Cyan", "#3CCFCF"), ("Blue", "#4C8DFF"), ("Purple", "#A98BFF"), ("Pink", "#FF6FB0")}

    ' In the order of the grid columns. An empty key is a column without a heading.
    Private Shared ReadOnly SensorColumns As (Key As String, Title As String)() = {
        ("", ""), ("Name", "Column.Sensor"), ("Type", "Column.Type"), ("Value", "Column.Current"),
        ("Minimum", "Column.Minimum"), ("Average", "Column.Average"), ("Maximum", "Column.Maximum"), ("", "")}
    Private Shared ReadOnly SmartColumns As (Key As String, Title As String)() = {
        ("", ""), ("SmartName", "Smart.Column.Name"), ("SmartRaw", "Smart.Column.Raw"), ("SmartCurrent", "Smart.Column.Current"),
        ("SmartWorst", "Smart.Column.Worst"), ("SmartThreshold", "Smart.Column.Threshold")}

    ' The color wheel writes into this box, which is never on screen.
    Private ReadOnly _markBox As New TextBox()
    Private _wheelColors As Dictionary(Of String, String)
    Private _wheelKey As String = ""

    Private Sub SetUpMarks()
        AddHandler _markBox.TextChanged, Sub()
                                             Dim color = AppSettings.NormalizeColor(_markBox.Text)
                                             If _wheelColors IsNot Nothing AndAlso color IsNot Nothing Then SetMark(_wheelColors, _wheelKey, color)
                                         End Sub
        ApplyColumnMarks()
    End Sub

    ' ----- Showing the colors -----

    Private Sub ApplyRowMarks()
        Dim colors = _settings.TableColors.Rows
        Dim device As TableRow = Nothing
        For Each row In _rows
            If TypeOf row Is DeviceRow Then device = row
            row.Mark = If(ColorMark.Find(colors, row.MarkKey), ColorMark.FindSoft(colors, GetParentKeys(row, device)))
        Next
        For Each attribute In SmartList.Items.OfType(Of DriveAttribute)()
            attribute.Mark = ColorMark.Find(_settings.TableColors.Rows, attribute.MarkKey)
        Next
    End Sub

    ' A row without its own color takes a weaker one from the group or the device it belongs to, the nearest first.
    Private Shared Iterator Function GetParentKeys(row As TableRow, device As TableRow) As IEnumerable(Of String)
        If TypeOf row Is SensorRow Then
            Dim reading = DirectCast(row, SensorRow).Sensor.Reading
            ' Also on pages that leave out the heading of the group.
            Yield $"{reading.HardwareId}#{reading.Kind}"
        End If
        If device IsNot Nothing AndAlso device IsNot row Then Yield device.MarkKey
    End Function

    Private Sub ApplyColumnMarks()
        For Each column In SensorColumns.Concat(SmartColumns).Where(Function(entry) entry.Key <> "")
            Dim mark = ColorMark.Find(_settings.TableColors.Columns, column.Key)
            SetColumnBrush("ColumnFill." & column.Key, mark?.Fill)
            SetColumnBrush("ColumnLine." & column.Key, mark?.Line)
        Next
    End Sub

    Private Sub SetColumnBrush(key As String, brush As Brush)
        Dim wanted = If(brush, Brushes.Transparent)
        If Resources(key) IsNot wanted Then Resources(key) = wanted
    End Sub

    ''' <param name="color">Nothing removes the color.</param>
    Private Sub SetMark(colors As Dictionary(Of String, String), key As String, color As String)
        If color Is Nothing Then
            colors.Remove(key)
        Else
            colors(key) = color
        End If
        ShowMarks()
    End Sub

    Private Sub ShowMarks()
        ApplyRowMarks()
        ApplyColumnMarks()
        SaveSoon()
    End Sub

    ' ----- Menu -----

    Private Sub Table_RightClick(sender As Object, e As MouseButtonEventArgs)
        Dim line = TryCast(e.OriginalSource, FrameworkElement)?.DataContext
        If ShowRowMenu(line) Then e.Handled = True
    End Sub

    Private Sub RowMark_Click(sender As Object, e As RoutedEventArgs)
        ShowRowMenu(DirectCast(sender, FrameworkElement).DataContext)
    End Sub

    Private Function ShowRowMenu(line As Object) As Boolean
        Dim title As String
        Dim key As String
        If TypeOf line Is SensorRow Then
            title = DirectCast(line, SensorRow).Name
            key = DirectCast(line, SensorRow).MarkKey
        ElseIf TypeOf line Is HeadingRow Then
            title = DirectCast(line, HeadingRow).Title
            key = DirectCast(line, HeadingRow).MarkKey
        ElseIf TypeOf line Is DriveAttribute Then
            title = DirectCast(line, DriveAttribute).Name
            key = DirectCast(line, DriveAttribute).MarkKey
        Else
            Return False
        End If
        CreateMarkMenu(title, Strings.T("Mark.Row"), _settings.TableColors.Rows, key, TryCast(line, TableRow)).IsOpen = True
        Return True
    End Function

    Private Sub Columns_RightClick(sender As Object, e As MouseButtonEventArgs)
        Dim headings = DirectCast(sender, Grid)
        Dim column = FindColumn(headings, e.GetPosition(headings).X)
        If column.Key = "" Then Return
        CreateMarkMenu(Strings.T(column.Title), Strings.T("Mark.Column"), _settings.TableColors.Columns, column.Key).IsOpen = True
        e.Handled = True
    End Sub

    Private Function FindColumn(headings As Grid, x As Double) As (Key As String, Title As String)
        Dim columns = If(headings Is ColumnHeadings, SensorColumns, SmartColumns)
        Dim right = 0.0
        For index = 0 To columns.Length - 1
            right += headings.ColumnDefinitions(index).ActualWidth
            If x < right Then
                ' The last three SMART columns are empty for NVMe drives.
                If columns Is SmartColumns AndAlso index > 2 AndAlso SmartCurrentHeading.Visibility <> Visibility.Visible Then Return ("", "")
                Return columns(index)
            End If
        Next
        Return ("", "")
    End Function

    ''' <param name="line">Line of the sensor table, which also offers favorites, HUD and warnings.</param>
    Private Function CreateMarkMenu(title As String, colorTitle As String, colors As Dictionary(Of String, String), key As String, Optional line As TableRow = Nothing) As ContextMenu
        Dim menu As New ContextMenu() With {.Style = DirectCast(FindResource("TrayMenu"), Style)}
        If line IsNot Nothing Then
            AddMenuHeading(menu, title)
            AddLineActions(menu, line)
            menu.Items.Add(New Separator() With {.Style = DirectCast(FindResource("TrayMenuSeparator"), Style)})
            AddMenuHeading(menu, colorTitle)
        Else
            AddMenuHeading(menu, $"{colorTitle}: {title}")
        End If

        Dim current As String = Nothing
        colors.TryGetValue(key, current)
        For Each color In MarkColors
            Dim code = color.Code
            AddMarkEntry(menu, CreateColorLabel(code, Strings.T("Mark." & color.Name), code = current), Sub() SetMark(colors, key, code))
        Next
        Dim isOwnColor = current IsNot Nothing AndAlso Not MarkColors.Any(Function(color) color.Code = current)
        AddMarkEntry(menu, CreateColorLabel(If(isOwnColor, current, Nothing), Strings.T("Mark.Wheel"), isOwnColor), Sub() OpenMarkWheel(colors, key, current))

        Dim count = _settings.TableColors.Rows.Count + _settings.TableColors.Columns.Count
        If count > 0 Then menu.Items.Add(New Separator() With {.Style = DirectCast(FindResource("TrayMenuSeparator"), Style)})
        If current IsNot Nothing Then AddMarkEntry(menu, Strings.T("Mark.Remove"), Sub() SetMark(colors, key, Nothing))
        If count > If(current Is Nothing, 0, 1) Then AddMarkEntry(menu, Strings.T("Mark.RemoveAll", count), AddressOf RemoveAllMarks)
        Return menu
    End Function

    Private Sub AddMenuHeading(menu As ContextMenu, text As String)
        Dim heading As New TextBlock() With {.Text = text, .FontSize = 11, .MaxWidth = 260, .TextTrimming = TextTrimming.CharacterEllipsis}
        heading.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush")
        AddMarkEntry(menu, heading, Nothing).IsEnabled = False
    End Sub

    Private Sub AddLineActions(menu As ContextMenu, line As TableRow)
        Dim row = TryCast(line, SensorRow)
        If row Is Nothing Then
            Dim group = DirectCast(line, HeadingRow)
            Dim hasAll = group.Favorites = FavoriteShare.All
            AddMarkEntry(menu, Strings.T(If(hasAll, "Menu.GroupFavoriteOff", "Menu.GroupFavoriteOn")), Sub() SetFavorites(group.Sensors, Not hasAll))
            Return
        End If
        Dim sensor = row.Sensor
        AddMarkEntry(menu, Strings.T(If(sensor.IsFavorite, "Menu.FavoriteOff", "Menu.FavoriteOn")), Sub() SetFavorites({sensor}, Not sensor.IsFavorite))
        AddMarkEntry(menu, Strings.T(If(sensor.IsInHud, "Menu.HudOff", "Menu.HudOn")), Sub() ToggleInHud(sensor))
        AddMarkEntry(menu, Strings.T("Menu.Alert"), Sub() SetUpAlertFor(sensor))
    End Sub

    Private Function AddMarkEntry(menu As ContextMenu, header As Object, action As Action) As MenuItem
        Dim entry As New MenuItem() With {.Style = DirectCast(FindResource("TrayMenuItem"), Style), .Header = header}
        If action IsNot Nothing Then AddHandler entry.Click, Sub() action()
        menu.Items.Add(entry)
        Return entry
    End Function

    ''' <param name="code">Nothing shows an empty circle.</param>
    Private Shared Function CreateColorLabel(code As String, text As String, isChosen As Boolean) As StackPanel
        Dim dot As New Shapes.Ellipse() With {.Width = 14, .Height = 14, .StrokeThickness = 1.5, .Margin = New Thickness(0, 0, 10, 0)}
        dot.SetResourceReference(Shapes.Shape.StrokeProperty, "StrongLineBrush")
        If code IsNot Nothing Then dot.Fill = Appearance.CreateBrush(code)
        Dim label As New StackPanel() With {.Orientation = Orientation.Horizontal}
        label.Children.Add(dot)
        label.Children.Add(New TextBlock() With {.Text = text & If(isChosen, "  ✓", ""), .VerticalAlignment = VerticalAlignment.Center})
        Return label
    End Function

    Private Sub OpenMarkWheel(colors As Dictionary(Of String, String), key As String, current As String)
        ' First the color, then the target: opening the wheel alone must not change anything.
        _wheelColors = Nothing
        _markBox.Text = If(current, _settings.AccentColor)
        _wheelColors = colors
        _wheelKey = key
        ' The menu has to be gone completely, otherwise it takes the mouse away from the wheel.
        Dispatcher.BeginInvoke(DispatcherPriority.Input, Sub() ColorPicker.Open(_markBox, RootGrid))
    End Sub

    Private Sub RemoveAllMarks()
        _settings.TableColors.Rows.Clear()
        _settings.TableColors.Columns.Clear()
        ShowMarks()
    End Sub
End Class
