Imports System.Text.RegularExpressions
Imports PCPeek.Models

Namespace Services
    ''' <summary>Decides what the detail page behind each overview tile shows.</summary>
    Public Module DetailBuilder
        Public Const Processor As String = "Processor"
        Public Const Graphics As String = "Graphics"
        Public Const Memory As String = "Memory"
        Public Const Storage As String = "Storage"
        ''' <summary>These two have a narrow tile.</summary>
        Public Const Motherboard As String = "Motherboard"
        Public Const Network As String = "Network"
        Public ReadOnly AllPages As String() = {Processor, Graphics, Memory, Storage, Motherboard, Network}

        ''' <summary>Start of the key of every section with cores. Hybrid processors add the type of core.</summary>
        Public Const CoresKey As String = "cores"

        ' "CPU Core #3 Thread #2" and "CPU Core #9".
        Private ReadOnly CoreLoad As New Regex("^CPU Core #(\d+)(?: Thread #\d+)?$", RegexOptions.CultureInvariant)
        ' "P-Core #1", "Core #1" and "CPU Core #1".
        Private ReadOnly CoreName As New Regex("^(?:CPU )?(?:([\w-]+)-)?Core #(\d+)$", RegexOptions.CultureInvariant)

        Public Function Build(page As String, readings As IReadOnlyList(Of SensorReading), facts As HardwareFacts) As DetailContent
            Dim content As DetailContent
            Dim rows As New List(Of DetailRow)()
            Select Case page
                Case Processor
                    content = BuildProcessor(InCategory(readings, HardwareCategory.Processor))
                    rows = CardChips.RowsForProcessor(facts, DescribeCoreTypes(content))
                Case Graphics
                    content = BuildGraphics(SensorPicker.MainGpu(readings))
                    rows = CardChips.RowsForGraphics(facts, content.Device)
                    content.Device = If(facts.FindGraphics(content.Device)?.FullName, content.Device)
                Case Memory
                    content = BuildMemory(InCategory(readings, HardwareCategory.Memory), CardChips.DescribeMemory(facts.Memory))
                    rows = CardChips.RowsForMemory(facts)
                Case Motherboard
                    Dim sensors = InCategory(readings, HardwareCategory.Motherboard)
                    content = BuildBoard(sensors)
                    If content.Device = "" Then content.Device = facts.Board.Name
                    rows = CardChips.RowsForBoard(facts, sensors)
                Case Network
                    Dim main = SensorPicker.MainNetwork(readings)
                    content = BuildNetwork(InCategory(readings, HardwareCategory.Network), main)
                    rows = CardChips.RowsForNetwork(facts, main)
                    Dim adapter = If(main.Count = 0, Nothing, facts.FindNetwork(main(0).HardwareId))
                    If adapter IsNot Nothing Then content.Device &= "  ·  " & adapter.Device
                Case Else
                    content = BuildStorage(InCategory(readings, HardwareCategory.Storage))
            End Select
            ' Right below the big tiles. The mainboard has none, so there the measured values come first.
            If rows.Count > 0 Then
                Dim title = Strings.T(If(page = Network, "Fact.Connection", "Detail.Facts"))
                content.Sections.Insert(If(page = Motherboard, content.Sections.Count, Math.Min(1, content.Sections.Count)), New DetailSection() With {.Key = "facts", .Title = title, .Rows = rows})
            End If
            Return content
        End Function

        ' ----- Processor -----

        Private Function BuildProcessor(sensors As List(Of SensorReading)) As DetailContent
            Dim content As New DetailContent() With {.Device = If(sensors.FirstOrDefault()?.Hardware, "")}
            Dim temperature = SensorPicker.CpuTemperature(sensors)
            Dim load = SensorPicker.Find(sensors, ReadingKind.Load, "CPU Total")
            Dim power = If(SensorPicker.Find(sensors, ReadingKind.Power, "CPU Package"), SensorPicker.Find(sensors, ReadingKind.Power, "Package"))

            Dim main As New DetailSection() With {.Key = "main", .Size = DetailTileSize.Large}
            main.Tiles.Add(CreateTile("cpu.load", Strings.T("Card.Load"), ReadingKind.Load, load))
            main.Tiles.Add(CreateTile("cpu.temperature", Strings.T("Card.Temperature"), ReadingKind.Temperature, temperature))
            main.Tiles.Add(CreateTile("cpu.clock", Strings.T("Kind.Clock"), ReadingKind.Clock, SensorPicker.FastestCore(sensors)))
            main.Tiles.Add(CreateTile("cpu.power", Strings.T("Kind.Power"), ReadingKind.Power, WithoutZero(power)))
            content.Sections.Add(main)

            content.Sections.AddRange(BuildCores(sensors))
            AddRows(content, sensors.Where(Function(sensor) Not CoreLoad.IsMatch(sensor.Name) AndAlso Not CoreName.IsMatch(sensor.Name)), {temperature, load, power})
            Return content
        End Function

        ''' <summary>"8 P + 12 E". Empty if all cores are the same or the sensors do not name their type.</summary>
        Public Function DescribeCoreTypes(processor As DetailContent) As String
            Dim groups = processor.Sections.Where(Function(section) section.Key.StartsWith(CoresKey, StringComparison.Ordinal)).ToList()
            If groups.Count < 2 OrElse groups.Any(Function(section) section.Key = CoresKey) Then Return ""
            Return String.Join(" + ", groups.Select(Function(section) $"{section.Tiles.Count} {section.Key.Substring(CoresKey.Length)}"))
        End Function

        ''' <summary>One tile per core. Hybrid processors get one section per type of core.</summary>
        Private Function BuildCores(sensors As List(Of SensorReading)) As List(Of DetailSection)
            Dim cores = sensors.
                Where(Function(sensor) sensor.Kind = ReadingKind.Load AndAlso CoreLoad.IsMatch(sensor.Name)).
                GroupBy(Function(sensor) CInt(CoreLoad.Match(sensor.Name).Groups(1).Value)).
                OrderBy(Function(group) group.Key).ToList()
            Dim temperatures = PerCore(sensors, ReadingKind.Temperature)
            Dim clocks = PerCore(sensors, ReadingKind.Clock)

            Dim sections As New List(Of DetailSection)()
            For index = 0 To cores.Count - 1
                Dim number = cores(index).Key
                Dim temperature = FindCore(temperatures, index, number, cores.Count)
                Dim clock = FindCore(clocks, index, number, cores.Count)
                Dim named = If(temperature, clock)
                Dim type = If(named Is Nothing, "", CoreName.Match(named.Name).Groups(1).Value)
                ' P and E cores are counted separately in the names, as in "E-Core #1".
                If type <> "" Then number = CInt(CoreName.Match(named.Name).Groups(2).Value)

                Dim section = sections.FirstOrDefault(Function(entry) entry.Key = CoresKey & type)
                If section Is Nothing Then
                    section = New DetailSection() With {
                        .Key = CoresKey & type, .Size = DetailTileSize.Medium,
                        .Title = If(type = "", Strings.T("Detail.Cores"), Strings.T("Detail.TypedCores", type))}
                    sections.Add(section)
                End If

                Dim threads = cores(index).ToList()
                ' A core is as busy as its busiest thread; the average would show half the load for a core with one busy thread.
                Dim busiest = threads.Max(Function(thread) thread.Value)
                Dim notes As New List(Of String)()
                If temperature?.Value IsNot Nothing Then notes.Add($"{temperature.Value.Value:N0} °C")
                If clock?.Value IsNot Nothing Then notes.Add($"{clock.Value.Value:N0} MHz")
                Dim key = "cpu.core." & cores(index).Key.ToString()
                Dim noteWithThreads = If(notes.Count = 0, " ", String.Join("  ·  ", notes))
                Dim threadTiles As New List(Of DetailTileContent)()
                If threads.Count > 1 Then
                    notes.Add(Strings.T("Detail.Threads", String.Join(" / ", threads.Select(Function(thread) If(thread.Value, 0.0F).ToString("N0")))))
                    threadTiles = threads.Select(Function(thread, position) CreateTile($"{key}.{position + 1}", $"T{position + 1}", ReadingKind.Load, thread)).ToList()
                End If
                section.Tiles.Add(New DetailTileContent() With {
                    .Key = key, .Kind = ReadingKind.Load, .Number = busiest, .Threads = threadTiles, .NoteWithThreads = noteWithThreads,
                    .Title = If(type = "", Strings.T("Detail.Core", number), Strings.T("Detail.TypedCore", type, number)),
                    .Text = If(busiest.HasValue, $"{busiest.Value:N0} %", SensorFormat.Missing),
                    .Note = If(notes.Count = 0, " ", String.Join("  ·  ", notes))})
            Next

            For Each section In sections
                ' Many cores get smaller tiles, so all of them stay visible at once.
                If section.Tiles.Count > 8 Then
                    section.Columns = 6
                    section.Size = DetailTileSize.Small
                End If
            Next
            Return sections
        End Function

        Private Function PerCore(sensors As List(Of SensorReading), kind As ReadingKind) As List(Of SensorReading)
            Return sensors.Where(Function(sensor) sensor.Kind = kind AndAlso CoreName.IsMatch(sensor.Name)).ToList()
        End Function

        ' With one sensor per core the order is the same as for the load. Otherwise only an equal number is certain.
        Private Function FindCore(sensors As List(Of SensorReading), index As Integer, number As Integer, coreCount As Integer) As SensorReading
            If sensors.Count = coreCount Then Return sensors(index)
            Return sensors.FirstOrDefault(Function(sensor)
                                              Dim match = CoreName.Match(sensor.Name)
                                              Return match.Groups(1).Value = "" AndAlso CInt(match.Groups(2).Value) = number
                                          End Function)
        End Function

        ' ----- Graphics -----

        Private Function BuildGraphics(sensors As List(Of SensorReading)) As DetailContent
            Dim content As New DetailContent() With {.Device = If(sensors.FirstOrDefault()?.Hardware, "")}
            Dim temperature = SensorPicker.GpuTemperature(sensors)
            Dim load = SensorPicker.GpuLoad(sensors)
            Dim clock = SensorPicker.Find(sensors, ReadingKind.Clock, "GPU Core")
            Dim power = If(SensorPicker.Find(sensors, ReadingKind.Power, "GPU Package"), SensorPicker.Find(sensors, ReadingKind.Power, "GPU Total"))
            Dim used = SensorPicker.Find(sensors, ReadingKind.SmallData, "GPU Memory Used")
            Dim total = SensorPicker.Find(sensors, ReadingKind.SmallData, "GPU Memory Total")
            ' The same as used and total together, which have their own tile.
            Dim memory = If(used Is Nothing OrElse total Is Nothing, Nothing, SensorPicker.Find(sensors, ReadingKind.Load, "GPU Memory"))

            Dim main As New DetailSection() With {.Key = "main", .Size = DetailTileSize.Large}
            main.Tiles.Add(CreateTile("gpu.load", Strings.T("Card.Load"), ReadingKind.Load, load))
            main.Tiles.Add(CreateTile("gpu.temperature", Strings.T("Card.Temperature"), ReadingKind.Temperature, temperature))
            main.Tiles.Add(CreateTile("gpu.clock", Strings.T("Card.CoreClock"), ReadingKind.Clock, clock))
            main.Tiles.Add(CreateTile("gpu.power", Strings.T("Kind.Power"), ReadingKind.Power, power))
            content.Sections.Add(main)

            Dim more As New DetailSection() With {.Key = "more", .Title = Strings.T("Detail.GpuMemory"), .Size = DetailTileSize.Medium}
            If used IsNot Nothing AndAlso total IsNot Nothing AndAlso total.Value.Value > 0 Then
                more.Tiles.Add(New DetailTileContent() With {
                    .Key = "gpu.memory", .Title = Strings.T("Detail.Occupied"), .Kind = ReadingKind.Load,
                    .Number = used.Value.Value / total.Value.Value * 100,
                    .Text = $"{used.Value.Value / 1024:N1} / {total.Value.Value / 1024:N1} GB"})
            End If
            Dim extra = sensors.Where(Function(sensor) IsUsed(sensor) AndAlso Not SensorRules.IsLimit(sensor.Name) AndAlso sensor IsNot temperature AndAlso
                                          (sensor.Kind = ReadingKind.Temperature OrElse sensor.Kind = ReadingKind.Fan OrElse
                                           (sensor.Kind = ReadingKind.Clock AndAlso sensor.Name = "GPU Memory"))).
                OrderBy(Function(sensor) If(sensor.Kind = ReadingKind.Fan, 1, 0)).ToList()
            For Each sensor In extra
                more.Tiles.Add(CreateTile(sensor.Id, SensorTitle(sensor), sensor.Kind, sensor))
            Next
            If more.Tiles.Count > 0 Then content.Sections.Add(more)

            ' Video, copying and so on. Windows lists some of these units several times; the busiest one counts.
            Dim loads = sensors.Where(Function(sensor) sensor.Kind = ReadingKind.Load AndAlso IsUsed(sensor) AndAlso sensor IsNot load AndAlso
                                          Not sensor.Name.Contains("Power", StringComparison.Ordinal) AndAlso
                                          sensor IsNot memory).ToList()
            Dim units As New DetailSection() With {.Key = "units", .Title = Strings.T("Detail.GpuUnits"), .Columns = 6, .Size = DetailTileSize.Small}
            For Each group In loads.GroupBy(Function(sensor) sensor.Name)
                Dim busiest = group.OrderByDescending(Function(sensor) If(sensor.Value, 0.0F)).First()
                units.Tiles.Add(CreateTile("gpu.unit." & group.Key, SensorTitle(busiest).Replace("D3D ", ""), ReadingKind.Load, busiest))
            Next
            If units.Tiles.Count > 0 Then content.Sections.Add(units)

            AddRows(content, sensors.Except(extra).Except(loads), {temperature, load, clock, power, used, total, memory})
            Return content
        End Function

        ' ----- Memory -----

        Private Function BuildMemory(sensors As List(Of SensorReading), device As String) As DetailContent
            Dim content As New DetailContent() With {.Device = device}
            Dim main As New DetailSection() With {.Key = "main", .Columns = 2, .Size = DetailTileSize.Large}
            main.Tiles.Add(CreateMemoryTile(sensors, "/ram", "Detail.Ram"))
            ' Memory plus page file: when this is full, programs crash.
            main.Tiles.Add(CreateMemoryTile(sensors, "/vram", "Detail.VirtualMemory"))
            content.Sections.Add(main)

            Dim modules = sensors.Where(Function(sensor) sensor.Kind = ReadingKind.Temperature AndAlso IsUsed(sensor) AndAlso Not SensorRules.IsLimit(sensor.Name)).ToList()
            If modules.Count > 0 Then
                Dim section As New DetailSection() With {.Key = "modules", .Title = Strings.T("Detail.Modules"), .Size = DetailTileSize.Medium}
                For Each sensor In modules
                    section.Tiles.Add(CreateTile(sensor.Id, If(modules.Select(Function(entry) entry.Name).Distinct().Count() = modules.Count,
                                                               SensorTitle(sensor), SensorNames.Display(sensor.Hardware)), sensor.Kind, sensor))
                Next
                content.Sections.Add(section)
            End If
            Return content
        End Function

        Private Function CreateMemoryTile(sensors As List(Of SensorReading), hardwareId As String, titleKey As String) As DetailTileContent
            Dim own = sensors.Where(Function(sensor) sensor.HardwareId = hardwareId).ToList()
            Dim used = SensorPicker.Find(own, ReadingKind.Data, "Memory Used")
            Dim free = SensorPicker.Find(own, ReadingKind.Data, "Memory Available")
            Dim tile = CreateTile("memory" & hardwareId, Strings.T(titleKey), ReadingKind.Load, SensorPicker.Find(own, ReadingKind.Load, "Memory"))
            If used IsNot Nothing AndAlso free IsNot Nothing Then
                tile.Note = Strings.T("Detail.UsedOf", used.Value.Value.ToString("N1"), (used.Value.Value + free.Value.Value).ToString("N1"), free.Value.Value.ToString("N1"))
            End If
            Return tile
        End Function

        ' ----- Drives -----

        Private Function BuildStorage(sensors As List(Of SensorReading)) As DetailContent
            Dim content As New DetailContent()
            For Each drive In sensors.GroupBy(Function(sensor) sensor.HardwareId)
                Dim own = drive.ToList()
                Dim section As New DetailSection() With {.Key = drive.Key, .Title = own(0).Hardware, .Size = DetailTileSize.Medium}
                Dim temperature = SensorPicker.Hottest(own)
                Dim activity = SensorPicker.Find(own, ReadingKind.Load, "Total Activity")
                Dim reading = SensorPicker.Find(own, ReadingKind.Throughput, "Read Rate")
                Dim writing = SensorPicker.Find(own, ReadingKind.Throughput, "Write Rate")
                section.Tiles.Add(CreateTile(drive.Key & ".temperature", Strings.T("Card.Temperature"), ReadingKind.Temperature, temperature))
                section.Tiles.Add(CreateTile(drive.Key & ".activity", Strings.T("Detail.Activity"), ReadingKind.Load, activity))
                section.Tiles.Add(CreateTile(drive.Key & ".read", Strings.T("Card.Read"), ReadingKind.Throughput, reading))
                section.Tiles.Add(CreateTile(drive.Key & ".write", Strings.T("Card.Write"), ReadingKind.Throughput, writing))
                section.Rows = CreateRows(own, {temperature, activity, reading, writing})
                content.Sections.Add(section)
            Next
            If content.Sections.Count = 1 Then content.Device = content.Sections(0).Title
            If content.Sections.Count > 1 Then content.Device = Strings.T("Detail.Drives", content.Sections.Count)
            Return content
        End Function

        ' ----- Mainboard and network -----

        Private Function BuildBoard(sensors As List(Of SensorReading)) As DetailContent
            Dim content As New DetailContent() With {.Device = If(sensors.FirstOrDefault()?.Hardware, "")}
            For Each kind In {ReadingKind.Temperature, ReadingKind.Fan}
                Dim section As New DetailSection() With {.Key = kind.ToString(), .Title = Strings.T(If(kind = ReadingKind.Fan, "Detail.Fans", "Detail.Temperatures")), .Size = DetailTileSize.Medium}
                For Each sensor In sensors.Where(Function(entry) entry.Kind = kind AndAlso IsUsed(entry) AndAlso Not SensorRules.IsLimit(entry.Name))
                    Dim tile = CreateTile(sensor.Id, SensorTitle(sensor), kind, sensor)
                    ' How hard the mainboard drives the fan; it has the same name as the fan.
                    Dim control = If(kind = ReadingKind.Fan, SensorPicker.Find(sensors, ReadingKind.Control, sensor.Name), Nothing)
                    If control IsNot Nothing Then tile.Note = Strings.T("Detail.FanControl", control.Value.Value.ToString("N0"), SensorFormat.Format(kind, sensor.Maximum))
                    section.Tiles.Add(tile)
                Next
                If section.Tiles.Count > 0 Then content.Sections.Add(section)
            Next
            Dim rows = CreateRows(sensors.Where(Function(sensor) sensor.Kind = ReadingKind.Voltage), Array.Empty(Of SensorReading)())
            If rows.Count > 0 Then content.Sections.Add(New DetailSection() With {.Key = "voltages", .Title = Strings.T("Detail.Voltages"), .Rows = rows})
            Return content
        End Function

        ''' <param name="main">This adapter comes first.</param>
        Private Function BuildNetwork(sensors As List(Of SensorReading), main As List(Of SensorReading)) As DetailContent
            Dim content As New DetailContent() With {.Device = If(main.FirstOrDefault()?.Hardware, "")}
            Dim adapters = sensors.Where(Function(sensor) IsUsed(sensor) AndAlso Not SensorPicker.IsNetworkLayer(sensor)).GroupBy(Function(sensor) sensor.HardwareId).
                OrderBy(Function(adapter) If(adapter.Key = main(0).HardwareId, 0, 1))
            For Each adapter In adapters
                Dim own = adapter.ToList()
                Dim isMain = adapter.Key = main(0).HardwareId
                ' The name of the main adapter is already in the title of the page.
                Dim section As New DetailSection() With {
                    .Key = adapter.Key, .Title = If(isMain, "", own(0).Hardware), .Columns = If(isMain, 2, 4), .Size = If(isMain, DetailTileSize.Large, DetailTileSize.Medium)}
                For Each name In {"Download Speed", "Upload Speed"}
                    Dim sensor = SensorPicker.Find(own, ReadingKind.Throughput, name)
                    If sensor IsNot Nothing Then section.Tiles.Add(CreateTile(sensor.Id, SensorTitle(sensor), sensor.Kind, sensor))
                Next
                If section.Tiles.Count > 0 Then content.Sections.Add(section)
            Next
            Return content
        End Function

        ' ----- Shared -----

        Public Function CreateTile(key As String, title As String, kind As ReadingKind, sensor As SensorReading) As DetailTileContent
            Dim number = sensor?.Value
            ' Windows briefly reports more than 100 % for some graphics units.
            If kind = ReadingKind.Load AndAlso number.HasValue Then number = Math.Min(number.Value, 100.0F)
            Dim text = SensorFormat.Format(kind, number)
            If number.HasValue AndAlso (kind = ReadingKind.Load OrElse kind = ReadingKind.Temperature OrElse kind = ReadingKind.Power) Then
                text = $"{number.Value:N0} {SensorFormat.Unit(kind)}"
            End If
            Return New DetailTileContent() With {.Key = key, .Title = title, .Kind = kind, .Number = number, .Text = text,
                .Category = If(sensor Is Nothing, HardwareCategory.Other, sensor.Category)}
        End Function

        Private Sub AddRows(content As DetailContent, sensors As IEnumerable(Of SensorReading), shown As IEnumerable(Of SensorReading))
            Dim rows = CreateRows(sensors, shown)
            If rows.Count > 0 Then content.Sections.Add(New DetailSection() With {.Key = "rows", .Title = Strings.T("Detail.More"), .Rows = rows})
        End Sub

        Private Function CreateRows(sensors As IEnumerable(Of SensorReading), shown As IEnumerable(Of SensorReading)) As List(Of DetailRow)
            Return sensors.
                Where(Function(sensor) IsUsed(sensor) AndAlso Not SensorRules.IsLimit(sensor.Name) AndAlso Not shown.Contains(sensor)).
                OrderBy(Function(sensor) SensorRules.KindOrder(sensor.Kind)).
                Select(Function(sensor) New DetailRow() With {.Key = sensor.Id, .Title = SensorTitle(sensor), .Text = SensorPicker.Text(sensor)}).ToList()
        End Function

        Private Function SensorTitle(sensor As SensorReading) As String
            ' "GPU Memory" is a clock, a load and more, so the clock says what it is.
            If sensor.Kind = ReadingKind.Clock AndAlso sensor.Name = "GPU Memory" Then Return Strings.T("Detail.MemoryClock")
            Return SensorNames.Display(sensor.Name)
        End Function

        ' Empty sensors only ever report 0.
        Private Function IsUsed(sensor As SensorReading) As Boolean
            Return sensor.Maximum.HasValue AndAlso sensor.Maximum.Value > 0
        End Function

        ' Without the driver, the processor reports 0 W instead of nothing.
        Private Function WithoutZero(sensor As SensorReading) As SensorReading
            Return If(sensor IsNot Nothing AndAlso sensor.Value.HasValue AndAlso sensor.Value.Value > 0, sensor, Nothing)
        End Function

        Private Function InCategory(readings As IReadOnlyList(Of SensorReading), category As HardwareCategory) As List(Of SensorReading)
            Return readings.Where(Function(sensor) sensor.Category = category).ToList()
        End Function
    End Module
End Namespace
