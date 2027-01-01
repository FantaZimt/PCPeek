Imports PCPeek.Models
Imports PCPeek.Services
Imports PCPeek.Views

' SMART values and health of the drives.
Partial Class MainWindow
    Private _drives As New List(Of DriveReport)()
    Private _driveId As String = ""
    Private _shownAttributes As String = ""

    Private Sub StorageView_Checked(sender As Object, e As RoutedEventArgs)
        ShowPage()
    End Sub

    Private Async Sub OpenDrives()
        ShowSelectedDrive()
        Await ShowDrivesAsync()
    End Sub

    Private Async Function ShowDrivesAsync() As Task
        Try
            Dim drives = Await Task.Run(Function() _hardwareService.ReadDrives())
            If _closing.IsCancellationRequested Then Return
            Dim isSameSelection = drives.Select(Function(drive) drive.Id).SequenceEqual(DriveChoices.Children.OfType(Of RadioButton)().Select(Function(choice) CStr(choice.Tag)))
            _drives = drives
            If Not _drives.Any(Function(drive) drive.Id = _driveId) Then _driveId = If(_drives.FirstOrDefault()?.Id, "")
            If Not isSameSelection Then AddDriveChoices()
            ShowSelectedDrive()
        Catch ex As Exception When Not _closing.IsCancellationRequested
            SmartMessage.Text = Strings.T("Smart.Failed", ex.Message)
            SmartMessage.Visibility = Visibility.Visible
        End Try
    End Function

    Private Sub AddDriveChoices()
        DriveChoices.Children.Clear()
        For Each drive In _drives
            Dim choice As New RadioButton() With {
                .Style = DirectCast(FindResource("ChoiceButton"), Style), .GroupName = "Drive", .Tag = drive.Id,
                .Content = drive.Name, .Margin = New Thickness(0, 0, 8, 8), .IsChecked = drive.Id = _driveId
            }
            AddHandler choice.Checked, AddressOf Drive_Checked
            DriveChoices.Children.Add(choice)
        Next
    End Sub

    Private Sub Drive_Checked(sender As Object, e As RoutedEventArgs)
        _driveId = CStr(DirectCast(sender, RadioButton).Tag)
        ShowSelectedDrive()
    End Sub

    Private Sub ShowSelectedDrive()
        Dim drive = _drives.FirstOrDefault(Function(report) report.Id = _driveId)
        SmartCard.Visibility = VisibleIf(drive IsNot Nothing)
        SmartMessage.Visibility = VisibleIf(drive Is Nothing)
        If drive Is Nothing Then
            SmartMessage.Text = Strings.T(If(_sensorsById.Count = 0, "Table.Searching", "Smart.NoDrives"))
            Return
        End If

        Dim health = drive.Health.ToString()
        SmartHealth.Text = Strings.T("Smart." & health)
        SmartHealth.SetResourceReference(TextBlock.ForegroundProperty, GetHealthBrush(drive.Health))
        SmartVerdict.Text = Strings.T($"Smart.{health}Hint")
        SmartName.Text = drive.Name
        SmartDetails.Text = $"{drive.Type}  ·  {DriveReader.FormatBytes(drive.SizeBytes)}  ·  Firmware {drive.Firmware}"

        SmartLife.Text = If(drive.LifePercent.HasValue, $"{drive.LifePercent} %", SensorFormat.Missing)
        SmartTemperature.Text = If(drive.Temperature.HasValue, $"{drive.Temperature} °C", SensorFormat.Missing)
        SmartOnTime.Text = DriveReader.FormatHours(drive.PowerOnHours)
        SmartOnTime.ToolTip = SmartOnTime.Text
        SmartStarts.Text = drive.PowerOnCount.ToString("N0")
        SmartRead.Text = FormatGigabytes(drive.ReadGigabytes)
        SmartWritten.Text = FormatGigabytes(drive.WrittenGigabytes)

        SmartCurrentHeading.Visibility = VisibleIf(Not drive.IsNvme)
        SmartWorstHeading.Visibility = SmartCurrentHeading.Visibility
        SmartThresholdHeading.Visibility = SmartCurrentHeading.Visibility
        ' Most SMART values rarely change, so the list is only filled again when it looks different.
        Dim shown = String.Join("|", drive.Attributes.Select(Function(entry) entry.Name & entry.RawText & entry.Current & entry.State.ToString()))
        If shown <> _shownAttributes Then
            _shownAttributes = shown
            ' The same number means something else on NVMe and SATA drives.
            For Each attribute In drive.Attributes
                attribute.MarkKey = $"{If(drive.IsNvme, "nvme", "sata")}:{attribute.Code}"
            Next
            SmartList.ItemsSource = drive.Attributes
            ApplyRowMarks()
        End If
    End Sub

    Private Shared Function FormatGigabytes(gigabytes As ULong?) As String
        If Not gigabytes.HasValue Then Return SensorFormat.Missing
        Return DriveReader.FormatBytes(gigabytes.Value * 1.0E+9)
    End Function

    Private Shared Function GetHealthBrush(health As DriveHealth) As String
        Select Case health
            Case DriveHealth.Good : Return "SuccessBrush"
            Case DriveHealth.Caution : Return "WarningBrush"
            Case DriveHealth.Bad : Return "ErrorBrush"
            Case Else : Return "MutedBrush"
        End Select
    End Function
End Class
