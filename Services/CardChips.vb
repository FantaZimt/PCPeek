Imports System.Text.RegularExpressions
Imports PCPeek.Models

Namespace Services
    Public Enum ChipTone
        Neutral
        Good
        Attention
    End Enum

    ''' <summary>Short fact at the bottom of an overview tile, for example "Dual Channel".</summary>
    Public NotInheritable Class CardChip
        Public Property Text As String = ""
        ''' <summary>Explanation that appears when the mouse rests on it.</summary>
        Public Property Hint As String = ""
        Public Property Tone As ChipTone
    End Class

    ''' <summary>The facts about this PC as short chips for the cards and as lines for the detail pages.</summary>
    Public Module CardChips
        ' The chip that measures, at the end of "MSI Z790 GAMING PRO WIFI (MS-7D93) (Nuvoton NCT6687D)".
        Private ReadOnly SensorChip As New Regex("\(([^()]+)\)$", RegexOptions.CultureInvariant)

        ' ----- Overview tiles. The most important chip comes first, because narrow windows cut off the rest. -----

        ''' <param name="coreTypes">"8 P + 12 E", or empty if all cores are the same.</param>
        Public Function ForProcessor(facts As HardwareFacts, coreTypes As String) As List(Of CardChip)
            Dim chips As New List(Of CardChip)()
            If facts.CoreCount > 0 AndAlso coreTypes <> "" Then
                Add(chips, Strings.T("Chip.TypedCores", facts.CoreCount, coreTypes), Strings.T("Chip.CoresHint") & vbLf & Strings.T("Chip.CoreTypesHint"))
            ElseIf facts.CoreCount > 0 Then
                Add(chips, Strings.T("Chip.Cores", facts.CoreCount), Strings.T("Chip.CoresHint"))
            End If
            If facts.ThreadCount > 0 Then Add(chips, Strings.T("Chip.Threads", facts.ThreadCount), Strings.T("Chip.CoresHint"))
            Return chips
        End Function

        Public Function ForGraphics(facts As HardwareFacts, name As String) As List(Of CardChip)
            Dim chips As New List(Of CardChip)()
            Dim card = facts.FindGraphics(name)
            If card Is Nothing Then Return chips
            If card.ResizableBar.HasValue Then
                Dim isOn = card.ResizableBar.Value
                Add(chips, Strings.T(If(isOn, "Chip.BarOn", "Chip.BarOff")), Strings.T(If(isOn, "Chip.BarOnHint", "Chip.BarOffHint")), If(isOn, ChipTone.Good, ChipTone.Attention))
            End If
            Dim link = DescribeLink(card)
            If link <> "" Then
                Dim hint = Strings.T("Chip.LinkHint")
                Dim most = DescribeMostLink(card)
                If Not card.IsPcieCertain Then hint &= vbLf & Strings.T("Chip.LinkIdle")
                If card.PcieLanes < card.MostPcieLanes Then hint &= vbLf & Strings.T("Chip.LinkNarrow", card.PcieLanes, card.MostPcieLanes)
                If card.PcieGeneration < card.MostPcieGeneration Then hint &= vbLf & Strings.T("Chip.LinkLimited", card.MostPcieGeneration, card.PcieGeneration)
                Add(chips, If(most = "", link, Strings.T("Chip.Link", link, most)), hint)
            End If
            Return chips
        End Function

        Public Function ForMemory(facts As HardwareFacts) As List(Of CardChip)
            Dim chips As New List(Of CardChip)()
            Dim memory = facts.Memory
            If memory.Channels.HasValue Then
                Dim isSingle = memory.Channels.Value = 1
                Add(chips, MemoryChannels.Describe(memory.Channels.Value), Strings.T(If(isSingle, "Chip.SingleHint", "Chip.ChannelsHint")), If(isSingle, ChipTone.Attention, ChipTone.Good))
            End If
            Dim modules = MemoryChannels.DescribeModules(memory.Modules)
            If modules <> "" Then Add(chips, modules, Strings.T("Chip.ModulesHint"))
            Return chips
        End Function

        Public Function ForStorage(facts As HardwareFacts) As List(Of CardChip)
            Dim chips As New List(Of CardChip)()
            Dim known = facts.Drives.Where(Function(drive) drive.Health <> DriveHealth.Unknown).ToList()
            If known.Count = 0 Then Return chips
            Dim worst = known.Max(Function(drive) drive.Health)
            Dim hint = String.Join(vbLf, known.Select(Function(drive) String.Join(vbLf, drive.Problems.Select(Function(problem) "    " & problem.Text).Prepend($"{drive.Name}: {Strings.T("Smart." & drive.Health.ToString())}"))))
            If worst = DriveHealth.Good Then
                Add(chips, Strings.T("Chip.Healthy"), hint, ChipTone.Good)
            Else
                Dim affected = known.Where(Function(drive) drive.HasProblem).ToList()
                Add(chips, If(affected.Count = 1, Strings.T("Chip.CheckDrive", affected(0).Name), Strings.T("Chip.CheckDrives", affected.Count)), hint, ChipTone.Attention)
            End If
            Return chips
        End Function

        ' ----- Detail pages -----

        Public Function RowsForProcessor(facts As HardwareFacts, coreTypes As String) As List(Of DetailRow)
            Dim rows As New List(Of DetailRow)()
            If facts.CoreCount > 0 Then AddRow(rows, Strings.T("Detail.Cores"), If(coreTypes = "", facts.CoreCount.ToString(), $"{facts.CoreCount}  ({coreTypes})"))
            If facts.ThreadCount > 0 Then AddRow(rows, "Threads", facts.ThreadCount.ToString())
            Return rows
        End Function

        Public Function RowsForGraphics(facts As HardwareFacts, name As String) As List(Of DetailRow)
            Dim rows As New List(Of DetailRow)()
            Dim card = facts.FindGraphics(name)
            If card Is Nothing Then Return rows
            AddRow(rows, Strings.T("Fact.CardMaker"), card.Maker)
            If card.ResizableBar.HasValue Then
                AddRow(rows, "Resizable BAR", If(card.ResizableBar.Value, Strings.T("Fact.BarOn", $"{card.BarBytes / 1024.0 ^ 3:0.#} GB"), Strings.T("Fact.BarOff")))
            End If
            AddSync(rows, facts.Sync)
            AddRow(rows, Strings.T("Fact.Link"), DescribeLink(card))
            Dim most = DescribeMostLink(card)
            If most <> "" Then AddRow(rows, Strings.T("Fact.MostLink"), "PCIe " & most)
            AddRow(rows, Strings.T("Fact.Driver"), DescribeDriver(card))
            Return rows
        End Function

        ' One line for each monitor of this card.
        Private Sub AddSync(rows As List(Of DetailRow), sync As SyncStatus)
            If sync Is Nothing Then Return
            For index = 0 To sync.Monitors.Count - 1
                Dim state = sync.Monitors(index)
                If Not state.HasValue Then Continue For
                Dim title = If(sync.Monitors.Count = 1, sync.Name, $"{sync.Name}, {Strings.T("Hud.Monitor", index + 1)}")
                AddRow(rows, title, Strings.T("Sync." & state.Value.ToString()))
            Next
        End Sub

        Public Function RowsForMemory(facts As HardwareFacts) As List(Of DetailRow)
            Dim rows As New List(Of DetailRow)()
            Dim memory = facts.Memory
            AddRow(rows, Strings.T("Fact.MemoryType"), memory.Type)
            If memory.Channels.HasValue Then AddRow(rows, Strings.T("Fact.Channels"), MemoryChannels.Describe(memory.Channels.Value))
            AddRow(rows, Strings.T("Fact.Modules"), MemoryChannels.DescribeModules(memory.Modules))
            For Each part In memory.Modules
                AddRow(rows, $"{part.Maker} {part.PartNumber}".Trim(), part.Slot)
            Next
            Return rows
        End Function

        Public Function RowsForBoard(facts As HardwareFacts, sensors As IReadOnlyList(Of SensorReading)) As List(Of DetailRow)
            Dim rows As New List(Of DetailRow)()
            AddRow(rows, Strings.T("Page.Motherboard"), facts.Board.Name)
            AddRow(rows, "BIOS", DescribeBios(facts.Board))
            Dim hardware = If(sensors.FirstOrDefault()?.Hardware, "")
            ' Without the chip the name ends with the board itself.
            Dim chip = If(hardware.Length > facts.Board.Name.Length, SensorChip.Match(hardware).Groups(1).Value, "")
            AddRow(rows, Strings.T("Fact.SensorChip"), If(chip = "", Strings.T("Card.NotDetected"), chip))
            Return rows
        End Function

        ''' <param name="sensors">Only those of the adapter in use.</param>
        Public Function RowsForNetwork(facts As HardwareFacts, sensors As IReadOnlyList(Of SensorReading)) As List(Of DetailRow)
            Dim rows As New List(Of DetailRow)()
            If sensors.Count = 0 Then Return rows
            Dim adapter = facts.FindNetwork(sensors(0).HardwareId)
            If adapter IsNot Nothing Then
                AddRow(rows, Strings.T("Fact.LinkSpeed"), String.Join("  ·  ", {If(adapter.IsWireless, Strings.T("Fact.Wireless"), ""), NetworkReader.FormatSpeed(adapter.BitsPerSecond)}.Where(Function(part) part <> "")))
                AddRow(rows, Strings.T("Fact.Address"), adapter.Address)
                AddRow(rows, Strings.T("Fact.Gateway"), adapter.Gateway)
                AddRow(rows, "DNS", adapter.Dns)
                AddRow(rows, "MAC", adapter.Mac)
            End If
            For Each sensor In sensors.Where(Function(entry) entry.Kind = ReadingKind.Data OrElse entry.Kind = ReadingKind.Load)
                AddRow(rows, SensorNames.Display(sensor.Name), SensorPicker.Text(sensor))
            Next
            Return rows
        End Function

        ''' <summary>"Corsair  ·  DDR5  ·  6,400 MT/s", as far as known.</summary>
        Public Function DescribeMemory(memory As MemoryFacts) As String
            Return String.Join("  ·  ", {memory.Maker, memory.Type, If(memory.Speed.HasValue, $"{memory.Speed.Value:N0} MT/s", "")}.Where(Function(part) part <> ""))
        End Function

        Public Function DescribeBios(board As BoardInfo) As String
            Return If(board.BiosDate.HasValue, $"{board.BiosVersion} ({board.BiosDate.Value:d})".Trim(), board.BiosVersion)
        End Function

        ''' <summary>What the card could do: "5.0 x16", or empty.</summary>
        Public Function DescribeMostLink(card As GraphicsFacts) As String
            Return If(card.MostPcieGeneration > 0 AndAlso card.MostPcieLanes > 0, $"{card.MostPcieGeneration}.0 x{card.MostPcieLanes}", "")
        End Function

        ''' <summary>"PCIe 4.0 x16", or empty.</summary>
        Public Function DescribeLink(card As GraphicsFacts) As String
            Return If(card.PcieGeneration > 0 AndAlso card.PcieLanes > 0, $"PCIe {card.PcieGeneration}.0 x{card.PcieLanes}", "")
        End Function

        Public Function DescribeDriver(card As GraphicsFacts) As String
            Return If(card.DriverDate.HasValue, $"{card.DriverVersion} ({card.DriverDate.Value:d})", card.DriverVersion)
        End Function

        Private Sub Add(chips As List(Of CardChip), text As String, hint As String, Optional tone As ChipTone = ChipTone.Neutral)
            chips.Add(New CardChip() With {.Text = text, .Hint = hint, .Tone = tone})
        End Sub

        Private Sub AddRow(rows As List(Of DetailRow), title As String, text As String)
            If text <> "" Then rows.Add(New DetailRow() With {.Key = "fact" & rows.Count.ToString(), .Title = title, .Text = text})
        End Sub
    End Module
End Namespace
