Imports PCPeek.Models
Imports PCPeek.Services

Namespace Views
    ''' <summary>A detail page: sections with tiles and lines. Also used for the small preview on the overview.</summary>
    Public Class DetailView
        Inherits StackPanel

        Private ReadOnly _tiles As New Dictionary(Of String, DetailTile)()
        Private ReadOnly _rows As New Dictionary(Of String, TextBlock)()
        ' What is on screen. Only if this changes, the page is built anew.
        Private _shape As String = ""

        ''' <summary>The preview has half the width and leaves out the less important lines.</summary>
        Public Property IsCompact As Boolean

        ''' <summary>One graph per thread instead of one per core. The small preview has no room for that.</summary>
        Public Property ShowsThreads As Boolean

        ''' <summary>The user moved the switch; ShowsThreads already has the new value.</summary>
        Public Event ThreadsSwitched()

        ''' <returns>True if other elements are shown than before.</returns>
        Public Function Show(content As DetailContent, page As String, getSeries As Func(Of String, List(Of SeriesPoint))) As Boolean
            ' The tile next to the preview already shows the equipment of the processor, and its many cores need the room.
            Dim sections = content.Sections.Where(Function(section) Not IsCompact OrElse
                (section.Key <> "rows" AndAlso Not (section.Key = "facts" AndAlso section.Rows.Count <= 2))).ToList()
            Dim separatesThreads = ShowsThreads AndAlso Not IsCompact
            Dim shape = page & separatesThreads.ToString() & String.Join("|", sections.Select(
                Function(section) $"{section.Key}:{section.Title}:{Appearance.ForDevice(section.Title)}:{String.Join(",", section.Tiles.Select(Function(tile) tile.Key))}:{String.Join(",", section.Rows.Select(Function(row) row.Key & row.Title))}"))
            Dim isNew = shape <> _shape
            If isNew Then
                Children.Clear()
                _tiles.Clear()
                _rows.Clear()
                ' One switch for all cores, next to the first title it concerns.
                Dim switched = If(IsCompact, Nothing, sections.FirstOrDefault(Function(section) section.Tiles.Any(Function(tile) tile.Threads.Count > 1)))
                For Each section In sections
                    AddSection(section, page, section Is switched)
                Next
                _shape = shape
            End If

            For Each section In sections
                For Each tile In section.Tiles
                    If separatesThreads AndAlso tile.Threads.Count > 1 Then _tiles(tile.Key).ShowThreads(tile.Threads, getSeries)
                    _tiles(tile.Key).Show(tile, getSeries(tile.Key))
                Next
                For Each row In section.Rows
                    Dim value As TextBlock = Nothing
                    If _rows.TryGetValue(section.Key & row.Key, value) Then value.Text = row.Text
                Next
            Next
            Return isNew
        End Function

        Private Function CreateThreadSwitch() As StackPanel
            Dim label As New TextBlock() With {.Text = Strings.T("Detail.ShowThreads"), .FontSize = 12, .VerticalAlignment = VerticalAlignment.Center, .Margin = New Thickness(0, 0, 10, 0)}
            label.SetResourceReference(TextBlock.ForegroundProperty, "SoftTextBrush")
            Dim toggle As New Primitives.ToggleButton() With {.IsChecked = ShowsThreads, .VerticalAlignment = VerticalAlignment.Center}
            toggle.SetResourceReference(StyleProperty, "Switch")
            Automation.AutomationProperties.SetName(toggle, label.Text)
            AddHandler toggle.Click, Sub()
                                         ShowsThreads = toggle.IsChecked.GetValueOrDefault()
                                         RaiseEvent ThreadsSwitched()
                                     End Sub
            Dim panel As New StackPanel() With {.Orientation = Orientation.Horizontal, .ToolTip = Strings.T("Detail.ShowThreadsHint"), .Margin = New Thickness(0, 0, 2, 4)}
            panel.Children.Add(label)
            panel.Children.Add(toggle)
            Return panel
        End Function

        Private Sub AddSection(section As DetailSection, page As String, hasThreadSwitch As Boolean)
            If section.Title <> "" Then
                Dim title As New TextBlock() With {
                    .Text = section.Title, .FontSize = If(IsCompact, 12, 14), .FontWeight = FontWeights.SemiBold,
                    .Margin = If(IsCompact, New Thickness(2, 3, 0, 6), New Thickness(2, 6, 0, 9)), .TextTrimming = TextTrimming.CharacterEllipsis}
                ' With several drives, each title is the name of a device.
                Dim own = Appearance.ForDevice(section.Title)
                If own IsNot Nothing Then title.Foreground = own
                If hasThreadSwitch Then
                    Dim switchPanel = CreateThreadSwitch()
                    DockPanel.SetDock(switchPanel, Dock.Right)
                    title.VerticalAlignment = VerticalAlignment.Center
                    Dim line As New DockPanel()
                    line.Children.Add(switchPanel)
                    line.Children.Add(title)
                    Children.Add(line)
                Else
                    Children.Add(title)
                End If
            End If
            If section.Tiles.Count > 0 Then
                Dim gap = If(IsCompact, 7, 10)
                Dim size = section.Size
                If IsCompact Then size = If(size = DetailTileSize.Large, DetailTileSize.Medium, DetailTileSize.Small)
                Dim grid As New Primitives.UniformGrid() With {.Columns = If(IsCompact, GetCompactColumns(section), section.Columns), .Margin = New Thickness(0, 0, -gap, 6)}
                For Each tile In section.Tiles
                    Dim view As New DetailTile(size, page) With {.Margin = New Thickness(0, 0, gap, gap)}
                    _tiles(tile.Key) = view
                    grid.Children.Add(view)
                Next
                Children.Add(grid)
            End If
            If section.Rows.Count > 0 AndAlso Not (IsCompact AndAlso section.Tiles.Count > 0) Then Children.Add(CreateRows(section))
        End Sub

        Private Shared Function GetCompactColumns(section As DetailSection) As Integer
            If section.Key.StartsWith("cores", StringComparison.Ordinal) Then Return 4
            Return If(section.Size = DetailTileSize.Large OrElse section.Tiles.Count <= 2 OrElse section.Tiles.Count = 4, 2, 3)
        End Function

        Private Function CreateRows(section As DetailSection) As Border
            Dim list As New Primitives.UniformGrid() With {.Columns = If(IsCompact, 2, 3), .Margin = New Thickness(0, 0, -26, 0)}
            Dim fontSize = If(IsCompact, 11, 12)
            Dim space = If(IsCompact, 3, 5)
            For Each row In section.Rows
                Dim value As New TextBlock() With {.FontSize = fontSize, .FontWeight = FontWeights.SemiBold, .Margin = New Thickness(10, 0, 0, 0)}
                Dim title As New TextBlock() With {.Text = row.Title, .ToolTip = row.Title, .FontSize = fontSize, .TextTrimming = TextTrimming.CharacterEllipsis}
                title.SetResourceReference(TextBlock.ForegroundProperty, "SoftTextBrush")
                DockPanel.SetDock(value, Dock.Right)
                Dim line As New DockPanel() With {.Margin = New Thickness(0, space, 26, space)}
                line.Children.Add(value)
                line.Children.Add(title)
                _rows(section.Key & row.Key) = value
                list.Children.Add(line)
            Next
            Dim frame As New Border() With {
                .Child = list, .BorderThickness = New Thickness(1), .Padding = If(IsCompact, New Thickness(12, 6, 12, 6), New Thickness(16, 9, 16, 9)),
                .Margin = New Thickness(0, 0, 0, If(IsCompact, 9, 16))}
            frame.SetResourceReference(Border.CornerRadiusProperty, "SmallTileCorner")
            frame.SetResourceReference(Border.BorderBrushProperty, "PanelLineBrush")
            frame.SetResourceReference(Border.BackgroundProperty, "PanelBrush")
            Return frame
        End Function
    End Class
End Namespace
