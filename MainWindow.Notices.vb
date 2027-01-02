Imports PCPeek.Models
Imports PCPeek.Services

' Boxes at the top of the detail pages: what is wrong, where, and why.
Partial Class MainWindow
    Private Sub ShowNotices()
        Dim notices = GetNotices(_detailPage)
        For index = 0 To notices.Count - 1
            Dim state = DescribeNotice(notices(index))
            If index >= NoticeList.Children.Count Then
                NoticeList.Children.Add(CreateNotice(notices(index), state))
            ElseIf CStr(DirectCast(NoticeList.Children(index), Border).Tag) <> state Then
                ' Only what has changed, otherwise a new value could swallow a click on the button of another box.
                NoticeList.Children.RemoveAt(index)
                NoticeList.Children.Insert(index, CreateNotice(notices(index), state))
            End If
        Next
        If NoticeList.Children.Count > notices.Count Then NoticeList.Children.RemoveRange(notices.Count, NoticeList.Children.Count - notices.Count)
    End Sub

    Private Shared Function DescribeNotice(notice As PageNotice) As String
        Return String.Join("|", notice.Reasons.Select(Function(reason) reason.Text & reason.Hint).Concat({notice.Level.ToString(), notice.Title, notice.Advice, notice.DriveId}))
    End Function

    ''' <summary>The most serious one comes first.</summary>
    Private Function GetNotices(page As String) As List(Of PageNotice)
        Dim notices As New List(Of PageNotice)()
        Select Case page
            Case DetailBuilder.Storage
                notices.AddRange(_facts.Drives.Where(Function(drive) drive.HasProblem).Select(AddressOf CreateDriveNotice))
            Case DetailBuilder.Graphics
                Dim card = _facts.FindGraphics(If(SensorPicker.MainGpu(_readings).FirstOrDefault()?.Hardware, ""))
                If card IsNot Nothing AndAlso card.ResizableBar.HasValue AndAlso Not card.ResizableBar.Value Then
                    notices.Add(New PageNotice() With {.Title = Strings.T("Chip.BarOff"), .Advice = Strings.T("Chip.BarOffHint")})
                End If
            Case DetailBuilder.Memory
                If _facts.Memory.Channels.GetValueOrDefault() = 1 Then
                    notices.Add(New PageNotice() With {.Title = MemoryChannels.Describe(1), .Advice = Strings.T("Chip.SingleHint")})
                End If
        End Select
        notices.AddRange(_alertRules.Where(Function(rule) rule.IsActive AndAlso _snapshot.Find(rule.Source)?.Category.ToString() = page).Select(AddressOf CreateAlertNotice))
        Return notices.OrderByDescending(Function(notice) notice.Level).ToList()
    End Function

    Private Shared Function CreateDriveNotice(drive As DriveReport) As PageNotice
        Return New PageNotice() With {
            .Level = If(drive.Health = DriveHealth.Bad, NoticeLevel.Bad, NoticeLevel.Caution), .Title = $"{drive.Name}: {Strings.T("Smart." & drive.Health.ToString())}",
            .Reasons = drive.Problems, .Advice = Strings.T($"Smart.{drive.Health}Hint"), .DriveId = drive.Id}
    End Function

    Private Function CreateAlertNotice(rule As AlertRule) As PageNotice
        Dim message = CreateAlertMessage(rule)
        Dim sensor = _snapshot.Find(rule.Source)
        Dim advice = ""
        If sensor.Kind = ReadingKind.Temperature AndAlso Not rule.IsBelow Then advice = Strings.T("Notice.Hot")
        If sensor.Kind = ReadingKind.Fan AndAlso rule.IsBelow Then advice = Strings.T("Notice.SlowFan")
        Dim notice As New PageNotice() With {.Level = NoticeLevel.Bad, .Title = $"{message.Title}: {message.Value}", .Advice = advice}
        notice.Reasons.Add((message.Detail, SensorNames.Display(sensor.Hardware)))
        Return notice
    End Function

    Private Function CreateNotice(notice As PageNotice, state As String) As Border
        Dim isTip = notice.Level = NoticeLevel.Tip
        Dim color = If(notice.Level = NoticeLevel.Bad, "ErrorBrush", "WarningBrush")
        Dim line As New DockPanel()
        If notice.DriveId <> "" Then
            Dim open As New Button() With {
                .Style = DirectCast(FindResource("ActionButton"), Style), .Content = Strings.T("Drive.Show"), .Tag = notice.DriveId, .Margin = New Thickness(16, 0, 0, 0), .VerticalAlignment = VerticalAlignment.Center}
            AddHandler open.Click, AddressOf NoticeDrive_Click
            DockPanel.SetDock(open, Dock.Right)
            line.Children.Add(open)
        End If
        line.Children.Add(CreateWarningSymbol(color, If(isTip, 18, 24), New Thickness(0, 0, 14, 0)))

        Dim texts As New StackPanel() With {.VerticalAlignment = VerticalAlignment.Center}
        texts.Children.Add(CreateNoticeText(notice.Title, If(isTip, 13, 14), If(isTip, "TextBrush", color), FontWeights.SemiBold, 0))
        AddReasons(texts, notice.Reasons)
        If notice.Advice <> "" Then texts.Children.Add(CreateNoticeText(notice.Advice, 12, "SoftTextBrush", FontWeights.Normal, If(isTip, 3, 7)))
        line.Children.Add(texts)

        Dim frame As New Border() With {
            .Child = line, .Tag = state, .BorderThickness = New Thickness(If(isTip, 1, 2)), .Padding = New Thickness(17, 13, 17, 14), .Margin = New Thickness(0, 0, 10, 14)}
        frame.SetResourceReference(Border.CornerRadiusProperty, "CardCorner")
        frame.SetResourceReference(Border.BackgroundProperty, "NoticeBrush")
        frame.SetResourceReference(Border.BorderBrushProperty, If(isTip, "LineBrush", color))
        Return frame
    End Function

    Private Shared Sub AddReasons(target As Panel, reasons As IEnumerable(Of (Text As String, Hint As String)))
        For Each reason In reasons
            target.Children.Add(CreateNoticeText(reason.Text, 12, "TextBrush", FontWeights.SemiBold, 6))
            If reason.Hint <> "" Then target.Children.Add(CreateNoticeText(reason.Hint, 11, "MutedBrush", FontWeights.Normal, 1))
        Next
    End Sub

    Private Shared Function CreateNoticeText(text As String, size As Double, color As String, weight As FontWeight, space As Double) As TextBlock
        Dim block As New TextBlock() With {.Text = text, .FontSize = size, .FontWeight = weight, .Margin = New Thickness(0, space, 0, 0), .TextWrapping = TextWrapping.Wrap}
        block.SetResourceReference(TextBlock.ForegroundProperty, color)
        Return block
    End Function

    Private Shared Function CreateWarningSymbol(color As String, size As Double, margin As Thickness) As TextBlock
        Dim symbol As New TextBlock() With {
            .Text = ChrW(&HE7BA), .FontFamily = New FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"), .FontSize = size, .Margin = margin, .VerticalAlignment = VerticalAlignment.Center}
        symbol.SetResourceReference(TextBlock.ForegroundProperty, color)
        Return symbol
    End Function

    Private Sub NoticeDrive_Click(sender As Object, e As RoutedEventArgs)
        OpenDriveValues(CStr(DirectCast(sender, Button).Tag))
    End Sub
End Class
