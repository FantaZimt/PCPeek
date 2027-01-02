Imports System.Collections.ObjectModel
Imports PCPeek.Models
Imports PCPeek.Services
Imports PCPeek.Views

' Warnings when a value leaves its limits, and their settings page.
Partial Class MainWindow
    Private Const LongestHistory As Integer = 15

    Private ReadOnly _alertMonitor As New AlertMonitor()
    Private ReadOnly _alertHistory As New List(Of String)()
    Private _alertRules As ObservableCollection(Of AlertRule)
    Private _alertWindow As AlertWindow
    Private _alertTestUntil As Date

    Private Sub SetUpAlerts()
        _alertRules = New ObservableCollection(Of AlertRule)(_settings.Alerts)
        AddHandler _alertRules.CollectionChanged, Sub() AlertRulesChanged()
        AlertRuleList.ItemsSource = _alertRules
        AlertPopupToggle.IsChecked = _settings.AlertPopup
        AlertSoundToggle.IsChecked = _settings.AlertSound
        CheckChoice(AlertHoldChoices, CStr(_settings.AlertHoldSeconds))
        AddSourceButtons(AlertAddButtons, MetricSnapshot.StandardSources.Where(Function(source) source <> MetricSnapshot.SyncSource), AddressOf AlertAdd_Click)
        ShowAlertTexts()
    End Sub

    Private Sub CheckAlerts()
        Dim started = _alertMonitor.Evaluate(_alertRules, _snapshot, TimeSpan.FromSeconds(_settings.AlertHoldSeconds), Date.Now)
        If started.Count > 0 Then
            Dim messages = started.Select(AddressOf DescribeAlert).ToList()
            For Each message In messages
                _alertHistory.Insert(0, $"{Date.Now:HH:mm:ss}   {message}")
            Next
            If _alertHistory.Count > LongestHistory Then _alertHistory.RemoveRange(LongestHistory, _alertHistory.Count - LongestHistory)
            Warn(started.Select(AddressOf CreateAlertMessage).ToList())
        End If
        ShowAlertTexts()
    End Sub

    Private Function DescribeAlert(rule As AlertRule) As String
        Dim kind = _snapshot.GetKind(rule.Source)
        Return Strings.T("Alert.MessageAbove", _snapshot.GetTitle(rule.Source), SensorPicker.Text(_snapshot.Find(rule.Source)),
                         SensorFormat.Format(kind, CSng(rule.Threshold)))
    End Function

    Private Function CreateAlertMessage(rule As AlertRule) As AlertMessage
        Dim limit = SensorFormat.Format(_snapshot.GetKind(rule.Source), CSng(rule.Threshold))
        Return New AlertMessage() With {
            .Title = _snapshot.GetTitle(rule.Source), .Value = SensorPicker.Text(_snapshot.Find(rule.Source)),
            .Detail = Strings.T(If(rule.IsBelow, "Alert.UnderLimit", "Alert.OverLimit"), limit)}
    End Function

    Private Sub Warn(messages As IEnumerable(Of AlertMessage))
        If _settings.AlertSound Then NativeMethods.PlayWarningSound()
        If Not _settings.AlertPopup Then Return
        If _alertWindow Is Nothing Then _alertWindow = New AlertWindow()
        _alertWindow.ShowMessages(messages)
    End Sub

    Private Sub ShowAlertTexts()
        For Each rule In _alertRules
            rule.Title = _snapshot.GetTitle(rule.Source)
            rule.Detail = _snapshot.GetDetail(rule.Source)
            rule.Current = SensorPicker.Text(_snapshot.Find(rule.Source))
            rule.Unit = SensorFormat.Unit(_snapshot.GetKind(rule.Source))
        Next
        Dim active = _alertRules.Where(Function(rule) rule.IsActive).Count()
        SidebarAlert.Visibility = VisibleIf(active > 0)
        SidebarAlert.Text = Strings.T("Status.Alert", active)
        AlertHistoryText.Text = If(_alertHistory.Count = 0, Strings.T("Alert.NoHistory"), String.Join(vbLf, _alertHistory))
    End Sub

    Private Sub AlertRulesChanged()
        _settings.Alerts = _alertRules.ToList()
        MarkSensors()
        ShowAlertTexts()
        SaveSoon()
    End Sub

    Private Sub AddAlert(source As String)
        If _alertRules.Any(Function(rule) rule.Source = source) Then Return
        _alertRules.Add(AlertMonitor.Suggest(source, _snapshot.GetKind(source), _snapshot.Find(source)))
    End Sub

    Private Sub AlertAdd_Click(sender As Object, e As RoutedEventArgs)
        AddAlert(CStr(DirectCast(sender, Button).Tag))
    End Sub

    ' From a sensor list: add the warning and go to the page where its limit can be set.
    Private Sub RowAlert_Click(sender As Object, e As RoutedEventArgs)
        Dim row = TryCast(DirectCast(sender, FrameworkElement).DataContext, SensorRow)
        If row IsNot Nothing Then SetUpAlertFor(row.Sensor)
    End Sub

    Private Sub SetUpAlertFor(sensor As SensorModel)
        AddAlert(sensor.Reading.Id)
        AlertsNav.IsChecked = True
    End Sub

    Private Sub AlertRemove_Click(sender As Object, e As RoutedEventArgs)
        Dim rule = TryCast(DirectCast(sender, FrameworkElement).DataContext, AlertRule)
        If rule Is Nothing Then Return
        _alertMonitor.Clear(rule)
        _alertRules.Remove(rule)
    End Sub

    Private Sub AlertDirection_Click(sender As Object, e As RoutedEventArgs)
        Dim rule = TryCast(DirectCast(sender, FrameworkElement).DataContext, AlertRule)
        If rule Is Nothing Then Return
        rule.IsBelow = Not rule.IsBelow
        _alertMonitor.Clear(rule)
        SaveSoon()
    End Sub

    ' Switch or limit. A changed rule starts from scratch, so it can warn again.
    Private Sub AlertRule_Changed(sender As Object, e As RoutedEventArgs)
        If Not _isReady Then Return
        Dim rule = TryCast(DirectCast(sender, FrameworkElement).DataContext, AlertRule)
        If rule Is Nothing Then Return
        _alertMonitor.Clear(rule)
        SaveSoon()
    End Sub

    Private Sub AlertLimit_TextChanged(sender As Object, e As TextChangedEventArgs)
        ' Also raised when the page fills the box for the first time. Only typing counts as a change.
        If DirectCast(sender, TextBox).IsKeyboardFocused Then AlertRule_Changed(sender, e)
    End Sub

    Private Sub AlertOptions_Click(sender As Object, e As RoutedEventArgs)
        _settings.AlertPopup = AlertPopupToggle.IsChecked.GetValueOrDefault()
        _settings.AlertSound = AlertSoundToggle.IsChecked.GetValueOrDefault()
        SaveSoon()
    End Sub

    Private Sub AlertHold_Checked(sender As Object, e As RoutedEventArgs)
        If Not _isReady Then Return
        _settings.AlertHoldSeconds = CInt(DirectCast(sender, RadioButton).Tag)
        SaveSoon()
    End Sub

    Private Sub AlertTest_Click(sender As Object, e As RoutedEventArgs)
        Warn({New AlertMessage() With {.Title = Strings.T("Alert.TestTitle"), .Detail = Strings.T("Alert.TestMessage"),
                                       .Value = SensorPicker.Text(_snapshot.Find("auto:cpu.temperature"))}})
        ' The first line of the HUD shows its warning color as well.
        _alertTestUntil = Date.UtcNow.AddSeconds(8)
        ShowHudValues(False)
    End Sub
End Class
