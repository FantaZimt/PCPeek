Imports PCPeek.Models
Imports PCPeek.Services

' G-SYNC and FreeSync for the graphics page, the HUD and the game reports.
Partial Class MainWindow
    Private Shared ReadOnly SyncInterval As TimeSpan = TimeSpan.FromSeconds(2)

    Private _isReadingSync As Boolean
    Private _syncReadAt As Date

    ''' <summary>Only asks the driver while somebody wants to see the answer, and once at the start so the graphics page is complete at once.</summary>
    Private Async Sub UpdateSync()
        Dim isPageOpen = _detailPage = DetailBuilder.Graphics AndAlso IsVisible
        Dim isInHud = _settings.Hud.IsEnabled AndAlso _settings.Hud.Items.Any(Function(item) item.Source = MetricSnapshot.SyncSource)
        Dim isFirst = _syncReadAt = Date.MinValue
        If _isReadingSync OrElse Not (isFirst OrElse isPageOpen OrElse isInHud OrElse _session IsNot Nothing) Then Return
        If Date.UtcNow - _syncReadAt < SyncInterval Then Return
        Dim card = _facts.FindGraphics(SensorPicker.MainGpu(_readings).FirstOrDefault()?.Hardware)?.Name
        If card Is Nothing Then Return
        _isReadingSync = True
        Dim onlyFront = Not isFirst AndAlso Not isPageOpen
        Dim status = Await Task.Run(Function() SyncReader.Read(card, onlyFront))
        If status IsNot Nothing AndAlso onlyFront AndAlso Not status.IsFreeSync AndAlso _facts.Sync IsNot Nothing Then status.Monitors = _facts.Sync.Monitors
        _facts.Sync = status
        _syncReadAt = Date.UtcNow
        _isReadingSync = False
        If _closing.IsCancellationRequested OrElse _detailPage <> DetailBuilder.Graphics Then Return
        BuildDetails()
        ShowDetail()
    End Sub
End Class
