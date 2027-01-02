Imports System.Windows.Documents
Imports PCPeek.Services

' The changelog in the settings: tabs for the newest main versions, and all older ones in a list that can be unfolded.
' So the page stays the same size no matter how many versions there are.
Partial Class MainWindow
    Private Const ChangelogTabCount As Integer = 5
    Private Const OlderVersions As String = "Older"

    Private _changelog As New List(Of ChangelogEntry)()
    ''' <summary>The chosen tab, for example "1.19". Empty until one was opened.</summary>
    Private _changelogTab As String = ""
    ''' <summary>The unfolded version in the list of the older ones, or empty.</summary>
    Private _changelogRow As String = ""

    Private Sub OpenChangelog()
        _changelog = Changelog.Read()
        Dim tabs = GetMainVersions().Take(ChangelogTabCount).ToList()
        If GetMainVersions().Count > ChangelogTabCount Then tabs.Add(OlderVersions)
        If Not tabs.Contains(_changelogTab) Then _changelogTab = tabs.First()
        ChangelogTabs.Children.Clear()
        For Each mainVersion In tabs
            Dim choice As New RadioButton() With {
                .Style = DirectCast(FindResource("ChoiceButton"), Style), .GroupName = "ChangelogTab", .Content = If(mainVersion = OlderVersions, Strings.T("Changelog.Older"), mainVersion),
                .Tag = mainVersion, .IsChecked = mainVersion = _changelogTab, .MinWidth = 62, .Margin = New Thickness(0, 0, 8, 8)}
            If mainVersion <> OlderVersions Then Automation.AutomationProperties.SetName(choice, Strings.T("Info.Version", mainVersion))
            AddHandler choice.Checked, Sub()
                                           _changelogTab = mainVersion
                                           ShowChangelog()
                                       End Sub
            ChangelogTabs.Children.Add(choice)
        Next
        ShowChangelog()
    End Sub

    Private Shared Function GetMainVersion(entry As ChangelogEntry) As String
        Return entry.Version.ToString(2)
    End Function

    Private Function GetMainVersions() As List(Of String)
        Return _changelog.Select(AddressOf GetMainVersion).Distinct().ToList()
    End Function

    Private Function GetChangelogEntries(mainVersion As String) As List(Of ChangelogEntry)
        Return _changelog.Where(Function(candidate) GetMainVersion(candidate) = mainVersion).ToList()
    End Function

    Private Sub ShowChangelog()
        ChangelogVersions.Children.Clear()
        If _changelogTab = OlderVersions Then
            ChangelogVersions.Children.Add(CreateOlderVersions())
            Return
        End If
        For Each entry In GetChangelogEntries(_changelogTab)
            ChangelogVersions.Children.Add(New Border() With {.Style = DirectCast(FindResource("SettingCard"), Style), .Child = CreateChangelogBlock(entry)})
        Next
    End Sub

    ''' <summary>One line for each older main version. Only one of them is unfolded at a time.</summary>
    Private Function CreateOlderVersions() As Border
        Dim list As New StackPanel()
        For Each mainVersion In GetMainVersions().Skip(ChangelogTabCount)
            Dim entries = GetChangelogEntries(mainVersion)
            Dim isOpen = mainVersion = _changelogRow
            Dim row = CreateOlderRow(mainVersion, entries, isOpen)
            If list.Children.Count > 0 Then
                Dim line As New Border() With {.Height = 1, .Margin = New Thickness(12, 0, 12, 0)}
                line.SetResourceReference(Border.BackgroundProperty, "LineBrush")
                list.Children.Add(line)
            End If
            list.Children.Add(row)
            If Not isOpen Then Continue For
            For Each entry In entries
                Dim block = CreateChangelogBlock(entry)
                block.Margin = New Thickness(38, 8, 12, 16)
                list.Children.Add(block)
            Next
        Next
        Return New Border() With {.Style = DirectCast(FindResource("SettingCard"), Style), .Child = list, .Padding = New Thickness(8)}
    End Function

    Private Function CreateOlderRow(mainVersion As String, entries As List(Of ChangelogEntry), isOpen As Boolean) As Button
        Dim arrow As New TextBlock() With {.Text = ChrW(If(isOpen, &HE70D, &HE76C)), .Style = DirectCast(FindResource("TabIcon"), Style), .FontSize = 10, .Width = 26}
        arrow.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush")
        Dim number As New TextBlock() With {.Text = mainVersion, .FontSize = 14, .FontWeight = FontWeights.SemiBold, .Width = 52, .VerticalAlignment = VerticalAlignment.Center}
        Dim released As New TextBlock() With {.Text = entries.Last().ReleasedOn.ToString("d"), .FontSize = 12, .Margin = New Thickness(14, 0, 0, 0), .VerticalAlignment = VerticalAlignment.Center}
        released.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush")
        DockPanel.SetDock(released, Dock.Right)
        ' The bold titles say best what a version was about. The first one of a main version brought the big changes.
        Dim titles = String.Join("  ·  ", Enumerable.Reverse(entries).SelectMany(Function(entry) entry.GetTitles()))
        Dim summary As New TextBlock() With {.Text = titles, .FontSize = 13, .TextTrimming = TextTrimming.CharacterEllipsis, .VerticalAlignment = VerticalAlignment.Center}
        summary.SetResourceReference(TextBlock.ForegroundProperty, "SoftTextBrush")
        Dim content As New DockPanel() With {.Margin = New Thickness(12, 10, 12, 10)}
        For Each part In {arrow, number, released, summary}
            content.Children.Add(part)
        Next
        Dim row As New Button() With {.Style = DirectCast(FindResource("PlainButton"), Style), .Content = content, .Tag = mainVersion}
        Automation.AutomationProperties.SetName(row, $"{Strings.T("Info.Version", mainVersion)}, {titles}")
        AddHandler row.MouseEnter, Sub() row.SetResourceReference(BackgroundProperty, "RaisedBrush")
        AddHandler row.MouseLeave, Sub() row.ClearValue(BackgroundProperty)
        AddHandler row.Click, Sub()
                                  _changelogRow = If(isOpen, "", mainVersion)
                                  ShowChangelog()
                                  ' The clicked line is a new one now, so the keyboard would lose its place.
                                  Dim list = DirectCast(DirectCast(ChangelogVersions.Children(0), Border).Child, StackPanel)
                                  list.Children.OfType(Of Button)().First(Function(other) CStr(other.Tag) = mainVersion).Focus()
                              End Sub
        Return row
    End Function

    Private Function CreateChangelogBlock(entry As ChangelogEntry) As StackPanel
        Dim released As New TextBlock() With {.Text = entry.ReleasedOn.ToString("d"), .Style = DirectCast(FindResource("SettingVersion"), Style)}
        DockPanel.SetDock(released, Dock.Right)
        Dim title As New StackPanel() With {.Orientation = Orientation.Horizontal}
        title.Children.Add(New TextBlock() With {.Text = Strings.T("Info.Version", entry.Version), .Style = DirectCast(FindResource("SettingHeading"), Style)})
        If entry.Version.ToString() = AboutInfo.AppVersion Then title.Children.Add(CreateInstalledMark())
        Dim header As New DockPanel()
        header.Children.Add(released)
        header.Children.Add(title)

        Dim content As New StackPanel()
        content.Children.Add(header)
        For Each line In entry.Lines
            content.Children.Add(CreateChangelogLine(line.Kind, line.Text))
        Next
        Return content
    End Function

    Private Shared Function CreateInstalledMark() As Border
        Dim label As New TextBlock() With {.Text = Strings.T("Changelog.Installed"), .FontSize = 11}
        label.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush")
        Dim mark As New Border() With {.Child = label, .CornerRadius = New CornerRadius(8), .Padding = New Thickness(8, 1, 8, 2), .Margin = New Thickness(10, 0, 0, 0), .VerticalAlignment = VerticalAlignment.Center}
        mark.SetResourceReference(Border.BackgroundProperty, "AccentSoftBrush")
        Return mark
    End Function

    Private Shared Function CreateChangelogLine(kind As ChangelogLine, text As String) As UIElement
        Dim label As New TextBlock() With {.FontSize = 13, .TextWrapping = TextWrapping.Wrap, .LineHeight = 19}
        If kind = ChangelogLine.Heading Then
            label.Text = text
            label.FontSize = 12
            label.FontWeight = FontWeights.SemiBold
            label.Margin = New Thickness(0, 13, 0, 0)
            label.SetResourceReference(TextBlock.ForegroundProperty, "AccentBrush")
            Return label
        End If
        label.SetResourceReference(TextBlock.ForegroundProperty, "SoftTextBrush")
        AddBoldText(label.Inlines, text)
        If kind = ChangelogLine.Text Then
            label.Margin = New Thickness(0, 9, 0, 0)
            Return label
        End If
        Dim dot As New Shapes.Ellipse() With {.Width = 5, .Height = 5, .Margin = New Thickness(2, 7, 11, 0), .VerticalAlignment = VerticalAlignment.Top}
        dot.SetResourceReference(Shapes.Shape.FillProperty, "MutedBrush")
        Dim row As New DockPanel() With {.Margin = New Thickness(0, 7, 0, 0)}
        row.Children.Add(dot)
        row.Children.Add(label)
        Return row
    End Function

    ''' <summary>"**Title:** text": every second part is bold.</summary>
    Private Shared Sub AddBoldText(target As InlineCollection, text As String)
        Dim parts = text.Split("**")
        For index = 0 To parts.Length - 1
            If parts(index) = "" Then Continue For
            Dim run As New Run(parts(index))
            If index Mod 2 = 1 Then
                run.FontWeight = FontWeights.SemiBold
                run.SetResourceReference(TextElement.ForegroundProperty, "TextBrush")
            End If
            target.Add(run)
        Next
    End Sub
End Class
