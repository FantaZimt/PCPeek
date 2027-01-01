Imports System.ComponentModel
Imports System.IO
Imports System.Runtime.InteropServices
Imports PCPeek.Models
Imports PCPeek.Services

' The info area of the settings: version, this PC, and the software used by the app.
Partial Class MainWindow
    Private _updateState As UpdateState
    Private _latestVersion As Version

    ''' <summary>Filled each time the page opens, so language and newly installed programs are up to date.</summary>
    Private Sub OpenInfo()
        InfoCopyButton.Content = Strings.T("Info.Copy")
        InfoVersion.Text = Strings.T("Info.Version", AboutInfo.AppVersion)
        Dim built = AboutInfo.GetBuildTime()
        InfoBuilt.Text = If(built.HasValue, Strings.T("Info.Built", built.Value.ToString("g")), "")

        ShowUpdateState()

        InfoFacts.Children.Clear()
        For Each fact In GetComputerFacts()
            InfoFacts.Children.Add(CreateFactLine(fact.Title, fact.Text))
        Next

        InfoSoftware.Children.Clear()
        For Each item In AboutInfo.Software
            InfoSoftware.Children.Add(CreateSoftwareLine(item))
        Next
    End Sub

    Private Function GetComputerFacts() As List(Of (Title As String, Text As String))
        Dim facts As New List(Of (Title As String, Text As String))()
        Dim processor = _readings.FirstOrDefault(Function(reading) reading.Category = HardwareCategory.Processor)?.Hardware
        Dim graphics = SensorPicker.MainGpu(_readings).FirstOrDefault()?.Hardware
        Dim size = OverviewBuilder.GetMemorySize(_readings)
        Dim memory = If(size > 0, $"{size:N1} GB", "")
        Dim parts As New List(Of String) From {memory, _facts.Memory.Type, If(_facts.Memory.Speed.HasValue, $"{_facts.Memory.Speed.Value:N0} MT/s", "")}
        If _facts.Memory.Channels.HasValue Then parts.Add(MemoryChannels.Describe(_facts.Memory.Channels.Value))
        memory = String.Join(", ", parts.Where(Function(part) part <> ""))
        Dim card = _facts.FindGraphics(graphics)
        For Each fact In {
            (Strings.T("Page.Motherboard"), _facts.Board.Name), ("BIOS", CardChips.DescribeBios(_facts.Board)),
            (Strings.T("Page.Processor"), processor), (Strings.T("Page.Graphics"), If(card Is Nothing, graphics, card.FullName)),
            (Strings.T("Fact.Driver"), If(card Is Nothing, "", CardChips.DescribeDriver(card))),
            (Strings.T("Page.Memory"), memory), ("Windows", AboutInfo.GetWindowsName())}
            facts.Add((fact.Item1, If(String.IsNullOrWhiteSpace(fact.Item2), SensorFormat.Missing, fact.Item2)))
        Next
        Return facts
    End Function

    Private Function CreateFactLine(title As String, text As String) As Grid
        Dim line As New Grid() With {.Margin = New Thickness(0, 4, 0, 4)}
        line.ColumnDefinitions.Add(New ColumnDefinition() With {.Width = New GridLength(120)})
        line.ColumnDefinitions.Add(New ColumnDefinition())
        Dim label As New TextBlock() With {.Text = title, .FontSize = 12}
        label.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush")
        Dim value As New TextBlock() With {.Text = text, .FontSize = 12, .TextWrapping = TextWrapping.Wrap}
        Grid.SetColumn(value, 1)
        line.Children.Add(label)
        line.Children.Add(value)
        Return line
    End Function

    Private Function CreateSoftwareLine(item As UsedSoftware) As Border
        Dim button As New Button() With {
            .Style = DirectCast(FindResource("ActionButton"), Style), .Content = Strings.T("Info.Website"), .ToolTip = item.Link,
            .Height = 28, .Margin = New Thickness(14, 0, 0, 0), .VerticalAlignment = VerticalAlignment.Center}
        Automation.AutomationProperties.SetName(button, $"{item.Name}: {Strings.T("Info.Website")}")
        AddHandler button.Click, Sub() OpenLink(item.Link)
        DockPanel.SetDock(button, Dock.Right)

        Dim name As New TextBlock() With {.Text = item.Name, .FontSize = 13, .FontWeight = FontWeights.SemiBold}
        Dim details As New TextBlock() With {
            .Text = $"{GetSoftwareVersion(item)}  ·  {Strings.T("Info.License", item.License)}", .FontSize = 11, .Margin = New Thickness(10, 0, 0, 1), .VerticalAlignment = VerticalAlignment.Bottom}
        details.SetResourceReference(TextBlock.ForegroundProperty, "SoftTextBrush")
        Dim heading As New StackPanel() With {.Orientation = Orientation.Horizontal}
        heading.Children.Add(name)
        heading.Children.Add(details)

        Dim purpose As New TextBlock() With {.Text = Strings.T("Uses." & item.Key), .FontSize = 11, .Margin = New Thickness(0, 3, 0, 0), .TextWrapping = TextWrapping.Wrap}
        purpose.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush")
        Dim texts As New StackPanel()
        texts.Children.Add(heading)
        texts.Children.Add(purpose)

        Dim content As New DockPanel()
        content.Children.Add(button)
        content.Children.Add(texts)
        Dim frame As New Border() With {.Child = content, .Padding = New Thickness(0, 9, 0, 9), .BorderThickness = New Thickness(0, 1, 0, 0)}
        frame.SetResourceReference(Border.BorderBrushProperty, "LineBrush")
        Return frame
    End Function

    Private Function GetSoftwareVersion(item As UsedSoftware) As String
        Dim version As String
        Select Case item.Key
            Case "PawnIO" : version = HardwareService.GetDriverVersion()
            Case "PresentMon" : version = _frameMeter.GetProgramVersion()
            Case "DotNet" : Return Environment.Version.ToString()
            Case Else : version = AboutInfo.GetLibraryVersion(item.File)
        End Select
        Return If(version = "", Strings.T("Info.NotInstalled"), version)
    End Function

    Private Sub ShowUpdateState()
        UpdateText.Text = Strings.T("Update." & _updateState.ToString(), If(_latestVersion?.ToString(), ""), AboutInfo.AppVersion)
        UpdateButton.IsEnabled = _updateState <> UpdateState.Checking
        UpdateDownload.Visibility = If(_updateState = UpdateState.Available, Visibility.Visible, Visibility.Collapsed)
    End Sub

    Private Async Sub Update_Click(sender As Object, e As RoutedEventArgs)
        _updateState = UpdateState.Checking
        ShowUpdateState()
        _latestVersion = Await UpdateChecker.GetLatestAsync()
        _updateState = UpdateChecker.Compare(_latestVersion)
        ShowUpdateState()
    End Sub

    Private Sub UpdateDownload_Click(sender As Object, e As RoutedEventArgs)
        OpenLink(UpdateChecker.DownloadLink)
    End Sub

    Private Sub Project_Click(sender As Object, e As RoutedEventArgs)
        OpenLink(UpdateChecker.ProjectLink)
    End Sub

    Private Sub InfoCopy_Click(sender As Object, e As RoutedEventArgs)
        Dim lines = {$"PCPeek {AboutInfo.AppVersion}"}.
            Concat(GetComputerFacts().Select(Function(fact) $"{fact.Title}: {fact.Text}")).
            Concat(AboutInfo.Software.Select(Function(item) $"{item.Name}: {GetSoftwareVersion(item)}"))
        Try
            Clipboard.SetText(String.Join(vbCrLf, lines))
            InfoCopyButton.Content = Strings.T("Info.Copied")
        Catch ex As ExternalException
            ' Another program is using the clipboard at this moment.
            InfoCopyButton.Content = Strings.T("Info.CopyFailed")
        End Try
    End Sub

    Private Sub InfoFolder_Click(sender As Object, e As RoutedEventArgs)
        Try
            Directory.CreateDirectory(AppSettings.Folder)
            OpenLink(AppSettings.Folder)
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            MessageBox.Show(Me, ex.Message, "PCPeek")
        End Try
    End Sub

    ''' <summary>Opens a website in the browser or a folder in the Explorer.</summary>
    Private Sub OpenLink(address As String)
        Try
            Process.Start(New ProcessStartInfo(address) With {.UseShellExecute = True})
        Catch ex As Win32Exception
            MessageBox.Show(Me, Strings.T("Driver.Browser") & vbCrLf & address, "PCPeek")
        End Try
    End Sub
End Class
