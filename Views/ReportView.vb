Imports System.Windows.Controls.Primitives
Imports PCPeek.Models
Imports PCPeek.Services

Namespace Views
    ''' <summary>One report of a game or a benchmark: key numbers, what stood out, graphs and all values.</summary>
    Public Class ReportView
        Inherits StackPanel

        Private Const NarrowHeader As Double = 310

        ''' <param name="previous">The report of the same game before this one, or Nothing.</param>
        Public Sub Show(report As GameReport, previous As GameReport)
            Children.Clear()
            If report.Benchmark.HasValue Then
                AddResults(report, previous)
            Else
                AddNumbers(report, previous)
            End If
            AddVerdict(report)
            AddGraphs(report)
            AddValues(report)
        End Sub

        Private Sub AddNumbers(report As GameReport, previous As GameReport)
            Dim row As New UniformGrid() With {.Rows = 1, .Margin = New Thickness(0, 0, -12, 0)}
            Dim change = ""
            If previous?.AverageFps IsNot Nothing AndAlso report.AverageFps.HasValue Then change = Strings.T("Report.Before", previous.AverageFps.Value.ToString("N0"))
            row.Children.Add(CreateNumber(Strings.T("Report.Fps"), DescribeFps(report.AverageFps), change))
            row.Children.Add(CreateNumber(Strings.T("Metric.game.low"), DescribeFps(report.LowFps), Strings.T("Report.LowHint")))
            For Each key In {"gpu.temperature", "cpu.temperature"}
                Dim entry = report.Find(key)
                row.Children.Add(CreateNumber(Strings.T("Report.Max." & key), If(entry Is Nothing, SensorFormat.Missing, GameVerdict.FormatValue(key, entry.Highest)),
                                              If(entry Is Nothing, "", "Ø " & GameVerdict.FormatValue(key, entry.Average))))
            Next
            Children.Add(row)
        End Sub

        ' A benchmark has its own numbers, and next to them only the temperature of the tested part.
        Private Sub AddResults(report As GameReport, previous As GameReport)
            GameVerdict.DescribeResults(report, previous)
            Dim cards = report.Results.Select(
                Function(entry) CreateNumber(entry.Label, entry.Text, If(entry.Change = "", entry.SpreadText, Strings.T("Report.Change", entry.Change)))).ToList()
            Dim key = {"cpu.temperature", "gpu.temperature", "drive.temperature"}(CInt(report.Benchmark.Value))
            Dim heat = report.Find(key)
            If heat IsNot Nothing Then cards.Add(CreateNumber(Strings.T("Report.Max." & key), GameVerdict.FormatValue(key, heat.Highest), "Ø " & GameVerdict.FormatValue(key, heat.Average)))
            ' Long rows are divided, so that no card gets too narrow.
            Dim grid As New UniformGrid() With {.Columns = If(cards.Count <= 4, Math.Max(1, cards.Count), CInt(Math.Ceiling(cards.Count / 2))), .Margin = New Thickness(0, 0, -12, 0)}
            For Each card In cards
                grid.Children.Add(card)
            Next
            Children.Add(grid)
        End Sub

        Private Shared Function DescribeFps(value As Single?) As String
            Return If(value.HasValue, value.Value.ToString("N0"), SensorFormat.Missing)
        End Function

        Private Shared Function CreateNumber(title As String, value As String, hint As String) As Border
            Dim content As New StackPanel()
            content.Children.Add(CreateText(title, 12, "SoftTextBrush"))
            Dim number = CreateText(value, 25, "TextBrush")
            number.FontWeight = FontWeights.SemiBold
            content.Children.Add(number)
            content.Children.Add(CreateText(hint, 11, "MutedBrush"))
            Dim card = CreateCard(content)
            card.Margin = New Thickness(0, 0, 12, 12)
            Return card
        End Function

        Private Sub AddVerdict(report As GameReport)
            Dim lines = GameVerdict.Judge(report)
            If lines.Count = 0 Then Return
            Dim content As New StackPanel()
            content.Children.Add(CreateHeading(Strings.T(If(lines.Any(Function(line) line.Tone = ChipTone.Attention), "Report.Attention", "Report.Fine"))))
            For Each line In lines
                Dim dot As New Shapes.Ellipse() With {.Width = 8, .Height = 8, .Margin = New Thickness(1, 5, 11, 0), .VerticalAlignment = VerticalAlignment.Top}
                dot.SetResourceReference(Shapes.Shape.FillProperty, If(line.Tone = ChipTone.Attention, "WarningBrush", If(line.Tone = ChipTone.Good, "SuccessBrush", "StrongLineBrush")))
                Dim label = CreateText(line.Text, 13, "SoftTextBrush")
                label.TextWrapping = TextWrapping.Wrap
                Dim entry As New DockPanel() With {.Margin = New Thickness(0, 8, 0, 0)}
                entry.Children.Add(dot)
                entry.Children.Add(label)
                content.Children.Add(entry)
            Next
            Children.Add(CreateCard(content))
        End Sub

        Private Sub AddGraphs(report As GameReport)
            Dim grid As New UniformGrid() With {.Columns = 2, .Margin = New Thickness(0, 0, -12, 0)}
            AddGraph(grid, report, "FPS", {"game.fps"})
            AddGraph(grid, report, Strings.T("Kind.Temperature"), If(report.Benchmark.GetValueOrDefault() = BenchmarkKind.Drive, {"drive.temperature"}, {"cpu.temperature", "gpu.temperature"}))
            AddGraph(grid, report, Strings.T("Kind.Load"), {"cpu.load", "gpu.load"})
            AddGraph(grid, report, Strings.T("Kind.Power"), {"cpu.power", "gpu.power"})
            If grid.Children.Count > 0 Then Children.Add(grid)
        End Sub

        Private Shared Sub AddGraph(grid As UniformGrid, report As GameReport, title As String, keys As String())
            Dim lines = keys.Where(Function(key) report.Series.ContainsKey(key) AndAlso report.Series(key) IsNot Nothing AndAlso report.Series(key).Count > 1).
                Select(Function(key) New ReportLine() With {.Title = If(key.StartsWith("cpu", StringComparison.Ordinal), "CPU", "GPU"), .BrushKey = GetBrushKey(key), .Values = report.Series(key)}).ToList()
            If lines.Count = 0 Then Return
            Dim kind = GameVerdict.GetKind(keys(0))
            Dim heading As New StackPanel() With {.Orientation = Orientation.Horizontal, .Margin = New Thickness(0, 0, 0, 8)}
            heading.Children.Add(CreateHeading($"{title}{If(kind = ReadingKind.Fps, "", $" ({SensorFormat.Unit(kind)})")}"))
            If keys.Length > 1 Then
                For Each line In lines
                    Dim dot As New Shapes.Ellipse() With {.Width = 8, .Height = 8, .Margin = New Thickness(14, 2, 6, 0), .VerticalAlignment = VerticalAlignment.Center}
                    dot.SetResourceReference(Shapes.Shape.FillProperty, line.BrushKey)
                    heading.Children.Add(dot)
                    Dim label = CreateText(line.Title, 12, "SoftTextBrush")
                    label.VerticalAlignment = VerticalAlignment.Center
                    heading.Children.Add(label)
                Next
            End If
            Dim content As New StackPanel()
            Dim header As New DockPanel()
            Dim graph As New ReportGraph(lines, report.StepSeconds, kind)
            Dim total = report.GetTotalPower()
            If kind = ReadingKind.Power AndAlso lines.Count > 1 AndAlso total.HasValue Then
                graph.ShowsTotal = True
                Dim sum As New StackPanel() With {.Orientation = Orientation.Horizontal, .VerticalAlignment = VerticalAlignment.Top, .Margin = New Thickness(8, 2, 0, 0),
                    .Background = Brushes.Transparent, .ToolTip = Strings.T("Report.TotalHint")}
                Dim name = CreateText(Strings.T("Report.Total"), 13, "SoftTextBrush")
                name.Margin = New Thickness(0, 0, 5, 0)
                sum.Children.Add(name)
                Dim number = CreateText("Ø " & GameVerdict.FormatValue(keys(0), total.Value), 13, "TextBrush")
                number.FontWeight = FontWeights.SemiBold
                sum.Children.Add(number)
                ' In a small window the names of the lines need the room.
                AddHandler header.SizeChanged, Sub(sender, e) name.Visibility = If(e.NewSize.Width < NarrowHeader, Visibility.Collapsed, Visibility.Visible)
                DockPanel.SetDock(sum, Dock.Right)
                header.Children.Add(sum)
            End If
            header.Children.Add(heading)
            content.Children.Add(header)
            content.Children.Add(graph)
            Dim card = CreateCard(content)
            card.Margin = New Thickness(0, 0, 12, 12)
            grid.Children.Add(card)
        End Sub

        ' Intel and ASUS are both blue, for example. Then the processor is drawn in the color of the text.
        Private Shared Function GetBrushKey(key As String) As String
            If key = "game.fps" Then Return "AccentBrush"
            If key.StartsWith("gpu", StringComparison.Ordinal) Then Return "GraphicsBrush"
            If key.StartsWith("drive", StringComparison.Ordinal) Then Return "StorageBrush"
            Dim first = TryCast(Application.Current.TryFindResource("ProcessorBrush"), SolidColorBrush)
            Dim second = TryCast(Application.Current.TryFindResource("GraphicsBrush"), SolidColorBrush)
            If first Is Nothing OrElse second Is Nothing Then Return "ProcessorBrush"
            Dim difference = Math.Abs(CInt(first.Color.R) - second.Color.R) + Math.Abs(CInt(first.Color.G) - second.Color.G) + Math.Abs(CInt(first.Color.B) - second.Color.B)
            Return If(difference < 120, "TextBrush", "ProcessorBrush")
        End Function

        Private Sub AddValues(report As GameReport)
            If report.Values.Count = 0 Then Return
            Dim table As New Grid()
            table.ColumnDefinitions.Add(New ColumnDefinition())
            table.ColumnDefinitions.Add(New ColumnDefinition() With {.Width = New GridLength(130)})
            table.ColumnDefinitions.Add(New ColumnDefinition() With {.Width = New GridLength(130)})
            AddRow(table, Strings.T("Report.Values"), Strings.T("Report.Average"), Strings.T("Report.Highest"), True)
            For Each entry In report.Values
                AddRow(table, Strings.T("Metric." & entry.Key), GameVerdict.FormatValue(entry.Key, entry.Average), GameVerdict.FormatValue(entry.Key, entry.Highest), False)
            Next
            Children.Add(CreateCard(table))
        End Sub

        Private Shared Sub AddRow(table As Grid, title As String, average As String, highest As String, isHeading As Boolean)
            table.RowDefinitions.Add(New RowDefinition() With {.Height = New GridLength(If(isHeading, 30, 25))})
            Dim column = 0
            For Each cell In {title, average, highest}
                Dim label = CreateText(cell, If(isHeading AndAlso column = 0, 15, 12), If(isHeading, If(column = 0, "TextBrush", "MutedBrush"), If(column = 0, "SoftTextBrush", "TextBrush")))
                If column > 0 Then label.TextAlignment = TextAlignment.Right
                If isHeading = (column = 0) Then label.FontWeight = FontWeights.SemiBold
                label.VerticalAlignment = VerticalAlignment.Center
                Grid.SetColumn(label, column)
                Grid.SetRow(label, table.RowDefinitions.Count - 1)
                table.Children.Add(label)
                column += 1
            Next
        End Sub

        Private Shared Function CreateHeading(text As String) As TextBlock
            Dim label = CreateText(text, 15, "TextBrush")
            label.FontWeight = FontWeights.SemiBold
            Return label
        End Function

        Private Shared Function CreateText(text As String, size As Double, brushKey As String) As TextBlock
            Dim label As New TextBlock() With {.Text = text, .FontSize = size, .TextTrimming = TextTrimming.CharacterEllipsis}
            label.SetResourceReference(TextBlock.ForegroundProperty, brushKey)
            Return label
        End Function

        Private Shared Function CreateCard(content As UIElement) As Border
            Dim card As New Border() With {.Child = content, .BorderThickness = New Thickness(1), .Padding = New Thickness(18, 14, 18, 14), .Margin = New Thickness(0, 0, 0, 12)}
            card.SetResourceReference(Border.CornerRadiusProperty, "CardCorner")
            card.SetResourceReference(Border.BorderBrushProperty, "PanelLineBrush")
            card.SetResourceReference(Border.BackgroundProperty, "PanelBrush")
            Return card
        End Function
    End Class
End Namespace
