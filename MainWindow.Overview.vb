Imports System.Windows.Input
Imports System.Windows.Media.Animation
Imports System.Windows.Threading
Imports PCPeek.Models
Imports PCPeek.Services
Imports PCPeek.Views

' The overview: big tiles, and a preview of the page behind a tile while the mouse rests on it.
Partial Class MainWindow
    ' Long enough not to flicker when the mouse only crosses a tile.
    Private Shared ReadOnly PreviewDelay As TimeSpan = TimeSpan.FromMilliseconds(250)
    Private Shared ReadOnly PreviewFade As TimeSpan = TimeSpan.FromMilliseconds(140)
    ' Below this the text would be hard to read; then the end of the page is cut off instead.
    Private Const SmallestPreview As Double = 0.7

    Private ReadOnly _previewTimer As New DispatcherTimer() With {.Interval = PreviewDelay}
    ' "" while no preview is open or about to open.
    Private _previewPage As String = ""

    Private Sub SetUpOverview()
        AddHandler _previewTimer.Tick, Sub()
                                           _previewTimer.Stop()
                                           OpenPreview()
                                       End Sub
        AddHandler PreviewArea.SizeChanged, Sub() FitPreview()
    End Sub

    Private Sub ShowOverview()
        If _readings.Count = 0 Then Return
        UpdateVendors()
        If Not OverviewPanel.IsVisible Then Return
        For Each entry In {(DetailBuilder.Processor, ProcessorTile), (DetailBuilder.Graphics, GraphicsTile), (DetailBuilder.Memory, MemoryTile), (DetailBuilder.Storage, StorageTile)}
            entry.Item2.Show(OverviewBuilder.Build(entry.Item1, _details(entry.Item1), _readings, _facts, _memoryUsers), AddressOf GetSeries)
        Next
        Dim board = OverviewBuilder.DescribeBoard(_readings)
        BoardText.Text = If(board = "", If(_facts.Board.Name = "", Strings.T("Card.NotDetected"), _facts.Board.Name), board)
        Dim network = SensorPicker.MainNetwork(_readings)
        NetworkText.Text = If(network.Count = 0, Strings.T("Card.NotDetected"), SensorPicker.Describe(HardwareCategory.Network, network))
        NetworkName.Text = If(network.Count = 0, "", If(_facts.FindNetwork(network(0).HardwareId)?.Device, network(0).Hardware))
        If _previewPage <> "" AndAlso PagePreview.Visibility = Visibility.Visible Then ShowPagePreview()
    End Sub

    ' ----- Preview -----

    Private Sub Tile_MouseEnter(sender As Object, e As MouseEventArgs)
        HidePreview(False)
        Dim tile = DirectCast(sender, Button)
        _previewPage = CStr(tile.Tag)
        ' On the other side, so the tile under the mouse stays visible.
        Grid.SetColumn(PagePreview, If(Grid.GetColumn(tile) = 0, 2, 0))
        _previewTimer.Start()
    End Sub

    Private Sub Tile_MouseLeave(sender As Object, e As MouseEventArgs)
        HidePreview(True)
    End Sub

    Private Sub OpenPreview()
        If _previewPage = "" OrElse Not OverviewPanel.IsVisible OrElse Not _details.ContainsKey(_previewPage) Then Return
        If _details(_previewPage).Sections.Count = 0 Then Return
        PagePreview.BeginAnimation(OpacityProperty, Nothing)
        PagePreview.Visibility = Visibility.Visible
        PagePreview.SetResourceReference(Border.BorderBrushProperty, _previewPage & "Brush")
        PreviewDevice.SetResourceReference(TextBlock.ForegroundProperty, _previewPage & "NameBrush")
        ShowPagePreview()
        PagePreview.BeginAnimation(OpacityProperty, New DoubleAnimation(0, 1, PreviewFade))
    End Sub

    Private Sub ShowPagePreview()
        Dim content = _details(_previewPage)
        PreviewTitle.Text = Strings.T("Page." & _previewPage)
        PreviewDevice.Text = content.Device
        If PreviewView.Show(content, _previewPage, AddressOf GetSeries) Then FitPreview()
    End Sub

    ''' <summary>Makes the page a little smaller if it is too high. It always uses the full width.</summary>
    Private Sub FitPreview()
        If PreviewArea.ActualWidth <= 0 OrElse PreviewArea.ActualHeight <= 0 Then Return
        PreviewView.LayoutTransform = Transform.Identity
        PreviewView.Width = PreviewArea.ActualWidth
        PreviewView.Measure(New Size(PreviewArea.ActualWidth, Double.PositiveInfinity))
        Dim scale = Math.Clamp(PreviewArea.ActualHeight / Math.Max(1, PreviewView.DesiredSize.Height), SmallestPreview, 1)
        PreviewView.Width = PreviewArea.ActualWidth / scale
        PreviewView.LayoutTransform = New ScaleTransform(scale, scale)
    End Sub

    Private Sub HidePreview(withFade As Boolean)
        _previewTimer.Stop()
        _previewPage = ""
        If PagePreview.Visibility <> Visibility.Visible Then Return
        ' From here on it no longer counts as open; only the picture fades out.
        If Not withFade Then
            PagePreview.Visibility = Visibility.Collapsed
            Return
        End If
        Dim fade As New DoubleAnimation(0, PreviewFade)
        AddHandler fade.Completed, Sub() If _previewPage = "" Then PagePreview.Visibility = Visibility.Collapsed
        PagePreview.BeginAnimation(OpacityProperty, fade)
    End Sub
End Class
