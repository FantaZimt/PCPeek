Imports PCPeek.Models
Imports PCPeek.Services

Namespace Views
    ''' <summary>Big tile of the overview with everything important about one part of the PC.</summary>
    Class OverviewTile
        ' Dependency properties, so title and color can follow the language and the accent color.
        Public Shared ReadOnly TitleProperty As DependencyProperty = DependencyProperty.Register(
            NameOf(Title), GetType(String), GetType(OverviewTile), New PropertyMetadata("", AddressOf OnLookChanged))
        Public Shared ReadOnly AccentProperty As DependencyProperty = DependencyProperty.Register(
            NameOf(Accent), GetType(Brush), GetType(OverviewTile), New PropertyMetadata(Brushes.Orange, AddressOf OnLookChanged))

        Private _part As String = ""
        Private _shownChips As String = ""

        Public Sub New()
            InitializeComponent()
        End Sub

        ''' <summary>For example "Processor". Decides title and colors.</summary>
        Public Property Part As String
            Get
                Return _part
            End Get
            Set(value As String)
                _part = value
                SetResourceReference(TitleProperty, "Card." & value)
                SetResourceReference(AccentProperty, value & "Brush")
                DeviceText.SetResourceReference(TextBlock.ForegroundProperty, value & "NameBrush")
                For Each label In {FirstTitle, SecondTitle, CoresTitle}
                    ColorLabel(label)
                Next
            End Set
        End Property

        Public Property Title As String
            Get
                Return CStr(GetValue(TitleProperty))
            End Get
            Set(value As String)
                SetValue(TitleProperty, value)
            End Set
        End Property

        Public Property Accent As Brush
            Get
                Return DirectCast(GetValue(AccentProperty), Brush)
            End Get
            Set(value As Brush)
                SetValue(AccentProperty, value)
            End Set
        End Property

        Public Sub Show(content As OverviewContent, getSeries As Func(Of String, List(Of SeriesPoint)))
            DeviceText.Text = If(content.Device = "", Strings.T("Card.NotDetected"), content.Device)
            ShowMain(content.Mains(0), FirstTitle, FirstValue, FirstGraph, getSeries)
            ShowMain(content.Mains(1), SecondTitle, SecondValue, SecondGraph, getSeries)

            FitCount(Figures, content.Figures.Count, AddressOf CreateFigure)
            For index = 0 To content.Figures.Count - 1
                Dim view = DirectCast(Figures.Children(index), StackPanel)
                Dim value = DirectCast(view.Children(1), TextBlock)
                DirectCast(view.Children(0), TextBlock).Text = content.Figures(index).Title
                value.Text = content.Figures(index).Text
                ApplyHeat(value, content.Figures(index))
            Next

            CoreArea.Visibility = If(content.Cores.Count > 0, Visibility.Visible, Visibility.Collapsed)
            FitCount(Cores, content.Cores.Count, AddressOf CreateCore)
            For index = 0 To content.Cores.Count - 1
                Dim core = content.Cores(index)
                Dim view = DirectCast(Cores.Children(index), Grid)
                SetShare(view.RowDefinitions(1), view.RowDefinitions(0), If(core.Number, 0.0F) / 100)
                view.ToolTip = $"{core.Title}: {core.Text}"
            Next

            FitCount(Bars, content.Bars.Count, AddressOf CreateBar)
            For index = 0 To content.Bars.Count - 1
                Dim view = DirectCast(Bars.Children(index), Grid)
                Dim label = DirectCast(view.Children(0), TextBlock)
                label.Text = content.Bars(index).Title
                Dim own = Appearance.ForDevice(content.Bars(index).Device)
                If own Is Nothing Then ColorLabel(label) Else label.Foreground = own
                DirectCast(view.Children(1), TextBlock).Text = content.Bars(index).Text
                Dim track = DirectCast(DirectCast(view.Children(2), Border).Child, Grid)
                SetShare(track.ColumnDefinitions(0), track.ColumnDefinitions(1), content.Bars(index).Share)
            Next
            ShowChips(content.Chips)
        End Sub

        Private Shared Sub ShowMain(tile As DetailTileContent, title As TextBlock, value As TextBlock, graph As Sparkline, getSeries As Func(Of String, List(Of SeriesPoint)))
            title.Text = tile.Title
            value.Text = tile.Text
            ApplyHeat(value, tile)
            graph.UsesOwnScale = tile.UsesOwnScale
            graph.Show(getSeries(tile.Key))
        End Sub

        Private Shared Sub ApplyHeat(text As TextBlock, tile As DetailTileContent)
            Dim heat = HeatColors.ForWindow(tile.Kind, tile.Category, tile.Number)
            If heat Is Nothing Then text.ClearValue(TextBlock.ForegroundProperty) Else text.Foreground = heat
        End Sub

        ' Existing elements stay, so a measurement does not build the tile anew.
        Private Shared Sub FitCount(panel As Panel, count As Integer, create As Func(Of UIElement))
            While panel.Children.Count > count
                panel.Children.RemoveAt(panel.Children.Count - 1)
            End While
            While panel.Children.Count < count
                panel.Children.Add(create())
            End While
        End Sub

        Private Shared Sub SetShare(filled As DefinitionBase, rest As DefinitionBase, share As Double)
            Dim part = Math.Clamp(share, 0, 1)
            Dim sizeProperty = If(TypeOf filled Is RowDefinition, RowDefinition.HeightProperty, ColumnDefinition.WidthProperty)
            filled.SetValue(sizeProperty, New GridLength(part, GridUnitType.Star))
            rest.SetValue(sizeProperty, New GridLength(1 - part, GridUnitType.Star))
        End Sub

        Private Sub ColorLabel(label As TextBlock)
            label.SetResourceReference(TextBlock.ForegroundProperty, _part & "LabelBrush")
        End Sub

        Private Function CreateFigure() As UIElement
            Dim label As New TextBlock() With {.FontSize = 12, .TextTrimming = TextTrimming.CharacterEllipsis, .Margin = New Thickness(0, 0, 8, 0)}
            ColorLabel(label)
            Dim view As New StackPanel()
            view.Children.Add(label)
            view.Children.Add(New TextBlock() With {.FontSize = 14, .FontWeight = FontWeights.SemiBold, .Margin = New Thickness(0, 1, 0, 0)})
            Return view
        End Function

        Private Function CreateBar() As UIElement
            Dim view As New Grid() With {.Height = 18}
            view.ColumnDefinitions.Add(New ColumnDefinition() With {.Width = New GridLength(1.1, GridUnitType.Star)})
            view.ColumnDefinitions.Add(New ColumnDefinition() With {.Width = New GridLength(1.3, GridUnitType.Star)})
            view.ColumnDefinitions.Add(New ColumnDefinition() With {.Width = New GridLength(96)})
            Dim label As New TextBlock() With {.FontSize = 12, .VerticalAlignment = VerticalAlignment.Center, .TextTrimming = TextTrimming.CharacterEllipsis, .Margin = New Thickness(0, 0, 10, 0)}
            Dim value As New TextBlock() With {.FontSize = 12, .FontWeight = FontWeights.SemiBold, .VerticalAlignment = VerticalAlignment.Center, .TextAlignment = TextAlignment.Right}
            Grid.SetColumn(value, 2)

            Dim track As New Grid()
            track.ColumnDefinitions.Add(New ColumnDefinition())
            track.ColumnDefinitions.Add(New ColumnDefinition())
            track.Children.Add(CreateFill())
            Dim frame As New Border() With {.Child = track, .Height = 6, .CornerRadius = New CornerRadius(3), .VerticalAlignment = VerticalAlignment.Center}
            frame.SetResourceReference(Border.BackgroundProperty, "RaisedBrush")
            Grid.SetColumn(frame, 1)
            view.Children.Add(label)
            view.Children.Add(value)
            view.Children.Add(frame)
            Return view
        End Function

        Private Function CreateCore() As UIElement
            Dim view As New Grid() With {.Margin = New Thickness(0, 0, 3, 0)}
            view.RowDefinitions.Add(New RowDefinition())
            view.RowDefinitions.Add(New RowDefinition())
            Dim track As New Border() With {.CornerRadius = New CornerRadius(3)}
            track.SetResourceReference(Border.BackgroundProperty, "RaisedBrush")
            Grid.SetRowSpan(track, 2)
            Dim fill = CreateFill()
            ' So much bright color would otherwise outshine the numbers.
            fill.Opacity = 0.75
            Grid.SetRow(fill, 1)
            view.Children.Add(track)
            view.Children.Add(fill)
            Return view
        End Function

        Private Function CreateFill() As Border
            Dim fill As New Border() With {.CornerRadius = New CornerRadius(3)}
            fill.SetBinding(Border.BackgroundProperty, New Data.Binding(NameOf(Accent)) With {.Source = Me})
            Return fill
        End Function

        Private Sub ShowChips(wanted As List(Of CardChip))
            Dim state = String.Join("|", wanted.Select(Function(chip) $"{chip.Text}#{chip.Hint}#{chip.Tone}"))
            If state = _shownChips Then Return
            _shownChips = state
            Chips.Children.Clear()
            For Each chip In wanted
                Chips.Children.Add(CreateChip(chip))
            Next
        End Sub

        Private Shared Function CreateChip(chip As CardChip) As Border
            Dim label As New TextBlock() With {.Text = chip.Text, .FontSize = 11, .VerticalAlignment = VerticalAlignment.Center}
            label.SetResourceReference(TextBlock.ForegroundProperty, "SoftTextBrush")
            Dim line As New StackPanel() With {.Orientation = Orientation.Horizontal}
            If chip.Tone <> ChipTone.Neutral Then
                Dim dot As New Shapes.Ellipse() With {.Width = 6, .Height = 6, .Margin = New Thickness(0, 0, 5, 0), .VerticalAlignment = VerticalAlignment.Center}
                dot.SetResourceReference(Shapes.Shape.FillProperty, If(chip.Tone = ChipTone.Good, "SuccessBrush", "WarningBrush"))
                line.Children.Add(dot)
            End If
            line.Children.Add(label)
            Dim frame As New Border() With {
                .Child = line, .Height = 20, .CornerRadius = New CornerRadius(6), .Padding = New Thickness(7, 0, 7, 0), .Margin = New Thickness(0, 0, 6, 0),
                .ToolTip = If(chip.Hint = "", Nothing, chip.Hint)}
            frame.SetResourceReference(Border.BackgroundProperty, "RaisedBrush")
            Return frame
        End Function

        Private Shared Sub OnLookChanged(sender As DependencyObject, e As DependencyPropertyChangedEventArgs)
            Dim tile = DirectCast(sender, OverviewTile)
            ' The arrow shows that there is more behind the tile.
            tile.TitleText.Text = tile.Title & "  ›"
            tile.TitleText.Foreground = tile.Accent
            tile.FirstGraph.Stroke = tile.Accent
            tile.SecondGraph.Stroke = tile.Accent
        End Sub
    End Class
End Namespace
