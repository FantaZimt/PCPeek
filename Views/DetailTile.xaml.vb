Imports PCPeek.Models
Imports PCPeek.Services

Namespace Views
    ''' <summary>One value with its graph on a detail page.</summary>
    Class DetailTile
        Private ReadOnly _threadGraphs As New List(Of Sparkline)()
        Private ReadOnly _threadValues As New List(Of TextBlock)()
        Private ReadOnly _page As String

        ''' <param name="page">Decides the colors, for example "Processor".</param>
        Public Sub New(size As DetailTileSize, page As String)
            InitializeComponent()
            _page = page
            Graph.SetResourceReference(Sparkline.StrokeProperty, page & "Brush")
            TitleText.SetResourceReference(TextBlock.ForegroundProperty, page & "LabelBrush")
            Select Case size
                Case DetailTileSize.Large
                    Graph.Height = 74
                    ValueText.FontSize = 21
                    TitleText.FontSize = 14
                    TitleText.FontWeight = FontWeights.SemiBold
                Case DetailTileSize.Medium
                    Graph.Height = 38
                    ValueText.FontSize = 16
                    TitleText.FontSize = 12.5
                Case Else
                    Graph.Height = 26
                    ValueText.FontSize = 13
                    TitleText.FontSize = 11
                    Frame.Padding = New Thickness(11, 8, 11, 8)
            End Select
        End Sub

        ''' <summary>Replaces the graph of the core by one graph per thread.</summary>
        Public Sub ShowThreads(threads As List(Of DetailTileContent), getSeries As Func(Of String, List(Of SeriesPoint)))
            If _threadGraphs.Count = 0 Then AddThreads(threads)
            For index = 0 To threads.Count - 1
                _threadValues(index).Text = threads(index).Text
                _threadGraphs(index).Show(getSeries(threads(index).Key))
            Next
        End Sub

        Private Sub AddThreads(threads As List(Of DetailTileContent))
            For Each thread In threads
                Dim name As New TextBlock() With {.Text = thread.Title, .FontSize = 10}
                name.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush")
                Dim value As New TextBlock() With {.FontSize = 10, .HorizontalAlignment = HorizontalAlignment.Right}
                value.SetResourceReference(TextBlock.ForegroundProperty, "SoftTextBrush")
                DockPanel.SetDock(value, Dock.Right)
                Dim line As New DockPanel()
                line.Children.Add(value)
                line.Children.Add(name)
                Dim graph As New Sparkline() With {.Height = Me.Graph.Height, .Margin = New Thickness(0, 3, 0, 0)}
                graph.SetResourceReference(Sparkline.StrokeProperty, _page & "Brush")
                Dim column As New StackPanel() With {.Margin = New Thickness(0, 0, 8, 0)}
                column.Children.Add(line)
                column.Children.Add(graph)
                ThreadGrid.Children.Add(column)
                _threadValues.Add(value)
                _threadGraphs.Add(graph)
            Next
            Graph.Visibility = Visibility.Collapsed
            ThreadGrid.Visibility = Visibility.Visible
        End Sub

        Public Sub Show(content As DetailTileContent, points As List(Of SeriesPoint))
            TitleText.Text = content.Title
            TitleText.ToolTip = content.Title
            Dim heat = HeatColors.ForWindow(content.Kind, content.Category, content.Number)
            If heat Is Nothing Then ValueText.ClearValue(TextBlock.ForegroundProperty) Else ValueText.Foreground = heat
            ValueText.Text = content.Text
            Graph.UsesOwnScale = content.UsesOwnScale
            Graph.Show(points)

            Dim values = points.Where(Function(point) point.Value.HasValue).Select(Function(point) point.Value.Value).ToList()
            If _threadGraphs.Count > 0 Then
                NoteText.Text = content.NoteWithThreads
            ElseIf content.Note <> "" Then
                NoteText.Text = content.Note
            ElseIf values.Count = 0 Then
                NoteText.Text = " "
            Else
                NoteText.Text = Strings.T("Detail.Range", SensorFormat.Format(content.Kind, values.Average()), SensorFormat.Format(content.Kind, values.Max()))
            End If
            NoteText.ToolTip = NoteText.Text
        End Sub
    End Class
End Namespace
