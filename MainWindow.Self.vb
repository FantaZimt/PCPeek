Imports System.Windows.Threading
Imports PCPeek.Services

' What the app itself uses, shown in the system status box of the sidebar.
Partial Class MainWindow
    Private ReadOnly _selfUsage As New SelfUsage()
    Private ReadOnly _selfTimer As New DispatcherTimer() With {.Interval = TimeSpan.FromSeconds(1)}

    ' Own timer, so the clock runs every second no matter how often the sensors are read.
    Private Sub SetUpSelfUsage()
        AddHandler _selfTimer.Tick,
            Sub()
                ShowSelfUsage()
                ShowGameState()
            End Sub
        AddHandler SelfPanel.IsVisibleChanged,
            Sub()
                ' Nobody is looking: the timer rests and costs nothing.
                _selfTimer.IsEnabled = SelfPanel.IsVisible
                If SelfPanel.IsVisible Then ShowSelfUsage()
            End Sub
    End Sub

    Private Sub ShowSelfUsage()
        _selfUsage.Measure()
        SelfProcessor.Text = If(_selfUsage.ProcessorPercent.HasValue, $"{_selfUsage.ProcessorPercent.Value:N1} %", "—")
        SelfMemory.Text = $"{_selfUsage.MemoryBytes / 1048576:N0} MB"
        SelfRuntime.Text = SelfUsage.FormatDuration(Date.Now - _selfUsage.StartedAt)
        SelfStarted.Text = _selfUsage.StartedAt.ToString("G")
    End Sub
End Class
