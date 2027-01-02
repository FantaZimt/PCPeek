Imports System.Windows.Input
Imports PCPeek.Models
Imports PCPeek.Services
Imports PCPeek.Views

' The detail page behind each tile of the overview. The sensor page of each device leads there as well.
Partial Class MainWindow
    Private Const MostMemoryUsers As Integer = 12
    ' Looking at every process takes a moment, and the overview only shows the biggest three.
    Private Shared ReadOnly MemoryUsersInterval As TimeSpan = TimeSpan.FromSeconds(10)

    ' The graphs are also filled while no detail page is open, so they are never empty.
    Private ReadOnly _series As New Dictionary(Of String, List(Of SeriesPoint))()
    ' The finished pages of the last measurement, also for the overview and its preview.
    Private ReadOnly _details As New Dictionary(Of String, DetailContent)()
    Private _detailPage As String = ""
    Private _isReadingMemoryUsers As Boolean
    Private _memoryUsers As New List(Of MemoryUser)()
    Private _memoryUsersReadAt As Date

    Private Sub Card_Click(sender As Object, e As RoutedEventArgs)
        OpenDetailPage(CStr(DirectCast(sender, Button).Tag))
    End Sub

    Private Sub OpenDetailPage(page As String)
        _detailPage = page
        ShowPage()
        DetailPanel.ScrollToTop()
        If _detailPage = DetailBuilder.Memory Then ReadMemoryUsers()
        If _detailPage = DetailBuilder.Graphics Then UpdateSync()
    End Sub

    ' From the sensors of a device to its detail page.
    Private Sub MoreDetails_Click(sender As Object, e As RoutedEventArgs)
        OpenDetailPage(_query.Page)
    End Sub

    ' From a detail page to the sensors of the same device.
    Private Sub DetailSensors_Click(sender As Object, e As RoutedEventArgs)
        Dim entry = FindNavigation(RootGrid).FirstOrDefault(Function(button) CStr(button.Tag) = _detailPage)
        If entry IsNot Nothing Then entry.IsChecked = True
    End Sub

    Private Sub DetailBack_Click(sender As Object, e As RoutedEventArgs)
        CloseDetail()
    End Sub

    ' The page below is still selected in the menu, so clicking it again would otherwise do nothing.
    Private Sub DevicePages_Click(sender As Object, e As RoutedEventArgs)
        CloseDetail()
    End Sub

    Private Sub CloseDetail()
        If _detailPage = "" Then Return
        _detailPage = ""
        ShowPage()
    End Sub

    Protected Overrides Sub OnPreviewKeyDown(e As KeyEventArgs)
        MyBase.OnPreviewKeyDown(e)
        If e.Key = Key.Escape AndAlso IsDraggingCard Then
            EndCardDrag(False)
            e.Handled = True
            Return
        End If
        If e.Key <> Key.Escape OrElse _detailPage = "" Then Return
        CloseDetail()
        e.Handled = True
    End Sub

    Protected Overrides Sub OnPreviewMouseDown(e As MouseButtonEventArgs)
        MyBase.OnPreviewMouseDown(e)
        ' The back button on the side of the mouse.
        If e.ChangedButton <> MouseButton.XButton1 OrElse _detailPage = "" Then Return
        CloseDetail()
        e.Handled = True
    End Sub

    ''' <summary>Called with every measurement.</summary>
    Private Sub UpdateDetails(readings As List(Of SensorReading))
        BuildDetails()
        Dim now = Date.UtcNow
        Dim tiles = _details.Values.SelectMany(Function(content) content.Sections).SelectMany(Function(section) section.Tiles).ToList()
        For Each tile In tiles.Concat(tiles.SelectMany(Function(core) core.Threads)).Concat(OverviewBuilder.GetDriveTotals(readings))
            Dim points = GetSeries(tile.Key)
            points.Add(New SeriesPoint(now, tile.Number))
            points.RemoveAll(Function(point) now - point.Time > Sparkline.Window)
        Next
        If _detailPage <> "" Then ShowDetail()
        If _detailPage = DetailBuilder.Memory OrElse (OverviewPanel.IsVisible AndAlso now - _memoryUsersReadAt >= MemoryUsersInterval) Then ReadMemoryUsers()
    End Sub

    Private Sub BuildDetails()
        For Each page In DetailBuilder.AllPages
            _details(page) = DetailBuilder.Build(page, _readings, _facts)
        Next
        AddMemoryUsers()
    End Sub

    Private Sub AddMemoryUsers()
        If _memoryUsers.Count = 0 Then Return
        _details(DetailBuilder.Memory).Sections.Add(New DetailSection() With {.Key = "users", .Title = Strings.T("Detail.MemoryUsers"), .Rows = MemoryUsers.CreateRows(_memoryUsers)})
    End Sub

    Private Function GetSeries(key As String) As List(Of SeriesPoint)
        Dim points As List(Of SeriesPoint) = Nothing
        If Not _series.TryGetValue(key, points) Then
            points = New List(Of SeriesPoint)()
            _series.Add(key, points)
        End If
        Return points
    End Function

    ''' <summary>Shows the open page at once, without waiting for the next measurement.</summary>
    Private Sub OpenDetail()
        BuildDetails()
        ShowDetail()
    End Sub

    Private Sub ShowDetail()
        If Not IsVisible Then Return
        Dim content = _details(_detailPage)
        PageSubtitle.Text = If(content.Device = "", Strings.T("Sub.Category"), content.Device)
        PageSubtitle.SetResourceReference(TextBlock.ForegroundProperty, _detailPage & "NameBrush")
        DetailSections.ShowsThreads = _settings.ShowsThreads
        DetailSections.Show(content, _detailPage, AddressOf GetSeries)
        ShowNotices()
    End Sub

    Private Sub DetailSections_ThreadsSwitched() Handles DetailSections.ThreadsSwitched
        _settings.ShowsThreads = DetailSections.ShowsThreads
        ShowDetail()
    End Sub

    ' In the background and never twice at once: with many processes this takes a moment.
    Private Async Sub ReadMemoryUsers()
        If _isReadingMemoryUsers OrElse Not IsVisible Then Return
        _isReadingMemoryUsers = True
        Try
            _memoryUsers = Await Task.Run(Function() MemoryUsers.Read(MostMemoryUsers))
        Catch ex As ComponentModel.Win32Exception
            _memoryUsers = New List(Of MemoryUser)()
        Finally
            _isReadingMemoryUsers = False
            _memoryUsersReadAt = Date.UtcNow
        End Try
        If _closing.IsCancellationRequested Then Return
        BuildDetails()
        If _detailPage = DetailBuilder.Memory Then ShowDetail()
        ShowOverview()
    End Sub
End Class
