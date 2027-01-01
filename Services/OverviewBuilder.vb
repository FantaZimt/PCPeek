Imports PCPeek.Models

Namespace Services
    ''' <summary>A line with a bar, for example how full a drive is.</summary>
    Public NotInheritable Class OverviewBar
        Public Property Title As String = ""
        Public Property Text As String = ""
        ''' <summary>Full name if the line stands for a device, which then gets the color of its manufacturer.</summary>
        Public Property Device As String = ""
        ''' <summary>0 to 1.</summary>
        Public Property Share As Double
    End Class

    ''' <summary>Everything one big tile of the overview shows.</summary>
    Public NotInheritable Class OverviewContent
        Public Property Device As String = ""
        ''' <summary>The two big values with a graph.</summary>
        Public Property Mains As New List(Of DetailTileContent)()
        ''' <summary>Smaller values in one line below.</summary>
        Public Property Figures As New List(Of DetailTileContent)()
        ''' <summary>Load of every core, only for the processor.</summary>
        Public Property Cores As New List(Of DetailTileContent)()
        Public Property Bars As New List(Of OverviewBar)()
        Public Property Chips As New List(Of CardChip)()
    End Class

    ''' <summary>Picks the most important values of the detail pages for the overview.</summary>
    Public Module OverviewBuilder
        Private Const MostBars As Integer = 3

        ''' <param name="detail">The finished detail page of the same part.</param>
        ''' <param name="programs">Programs that use the most memory, the biggest first.</param>
        Public Function Build(page As String, detail As DetailContent, readings As IReadOnlyList(Of SensorReading),
                              facts As HardwareFacts, programs As IReadOnlyList(Of MemoryUser)) As OverviewContent
            Dim content As New OverviewContent() With {.Device = detail.Device}
            Select Case page
                Case DetailBuilder.Processor : FillProcessor(content, detail, readings, facts)
                Case DetailBuilder.Graphics : FillGraphics(content, detail, readings, facts)
                Case DetailBuilder.Memory : FillMemory(content, detail, readings, facts, programs)
                Case Else : FillStorage(content, readings, facts)
            End Select
            Return content
        End Function

        Private Sub FillProcessor(content As OverviewContent, detail As DetailContent, readings As IReadOnlyList(Of SensorReading), facts As HardwareFacts)
            Dim sensors = InCategory(readings, HardwareCategory.Processor)
            content.Mains.AddRange({FindTile(detail, "cpu.load"), FindTile(detail, "cpu.temperature")})
            content.Figures.Add(DetailBuilder.CreateTile("clock", Strings.T("Card.FastestCore"), ReadingKind.Clock, SensorPicker.FastestCore(sensors)))
            content.Figures.Add(DetailBuilder.CreateTile("hottest", Strings.T("Card.HottestCore"), ReadingKind.Temperature, SensorPicker.Find(sensors, ReadingKind.Temperature, "Core Max")))
            content.Figures.Add(FindTile(detail, "cpu.power"))
            content.Cores = detail.Sections.Where(Function(section) section.Key.StartsWith(DetailBuilder.CoresKey, StringComparison.Ordinal)).SelectMany(Function(section) section.Tiles).ToList()
            content.Chips = CardChips.ForProcessor(facts, DetailBuilder.DescribeCoreTypes(detail))
        End Sub

        Private Sub FillGraphics(content As OverviewContent, detail As DetailContent, readings As IReadOnlyList(Of SensorReading), facts As HardwareFacts)
            Dim sensors = SensorPicker.MainGpu(readings)
            content.Mains.AddRange({FindTile(detail, "gpu.load"), FindTile(detail, "gpu.temperature")})
            content.Figures.Add(FindTile(detail, "gpu.clock"))
            content.Figures.Add(DetailBuilder.CreateTile("memoryclock", Strings.T("Detail.MemoryClock"), ReadingKind.Clock, SensorPicker.Find(sensors, ReadingKind.Clock, "GPU Memory")))
            content.Figures.Add(FindTile(detail, "gpu.power"))

            Dim memory = detail.Sections.SelectMany(Function(section) section.Tiles).FirstOrDefault(Function(tile) tile.Key = "gpu.memory")
            If memory IsNot Nothing Then content.Bars.Add(CreateBar(Strings.T("Overview.GpuMemory"), memory.Text, memory.Number))
            ' Speed in percent and in revolutions have the same name.
            For Each control In sensors.Where(Function(sensor) sensor.Kind = ReadingKind.Control AndAlso sensor.Value.HasValue).Take(MostBars - content.Bars.Count)
                Dim fan = SensorPicker.Find(sensors, ReadingKind.Fan, control.Name)
                content.Bars.Add(CreateBar(SensorNames.Display(control.Name), If(fan Is Nothing, $"{control.Value.Value:N0} %", SensorPicker.Text(fan)), control.Value))
            Next
            content.Chips = CardChips.ForGraphics(facts, content.Device)
        End Sub

        Private Sub FillMemory(content As OverviewContent, detail As DetailContent, readings As IReadOnlyList(Of SensorReading),
                               facts As HardwareFacts, programs As IReadOnlyList(Of MemoryUser))
            If content.Device = "" Then content.Device = Strings.T("Card.PhysicalMemory")
            content.Mains.AddRange({FindTile(detail, "memory/ram"), FindTile(detail, "memory/vram")})

            Dim ram = GetRam(readings)
            content.Figures.Add(New DetailTileContent() With {.Title = Strings.T("Card.Used"), .Text = SensorPicker.Text(ram.Used)})
            content.Figures.Add(New DetailTileContent() With {.Title = Strings.T("Overview.Free"), .Text = SensorPicker.Text(ram.Free)})
            Dim temperature = SensorPicker.Hottest(InCategory(readings, HardwareCategory.Memory))
            If temperature IsNot Nothing Then content.Figures.Add(DetailBuilder.CreateTile("temperature", Strings.T("Card.Temperature"), ReadingKind.Temperature, temperature))

            Dim total = GetMemorySize(ram)
            If total > 0 Then
                For Each program In programs.Take(MostBars)
                    content.Bars.Add(New OverviewBar() With {.Title = program.Name, .Text = DriveReader.FormatBytes(program.Bytes), .Share = Math.Min(1, program.Bytes / 1024.0 ^ 3 / total)})
                Next
            End If
            content.Chips = CardChips.ForMemory(facts)
        End Sub

        Private Sub FillStorage(content As OverviewContent, readings As IReadOnlyList(Of SensorReading), facts As HardwareFacts)
            Dim sensors = InCategory(readings, HardwareCategory.Storage)
            Dim drives = sensors.GroupBy(Function(sensor) sensor.HardwareId).Select(Function(drive) drive.ToList()).ToList()
            content.Mains = GetDriveTotals(readings)
            content.Figures.Add(DetailBuilder.CreateTile("hottest", Strings.T(If(drives.Count > 1, "Overview.HottestDrive", "Card.Temperature")), ReadingKind.Temperature, SensorPicker.Hottest(sensors)))
            Dim busiest = sensors.Where(Function(sensor) sensor.Kind = ReadingKind.Load AndAlso sensor.Name = "Total Activity" AndAlso sensor.Value.HasValue).
                OrderByDescending(Function(sensor) sensor.Value.Value).FirstOrDefault()
            content.Figures.Add(DetailBuilder.CreateTile("activity", Strings.T("Detail.Activity"), ReadingKind.Load, busiest))

            ' The fullest drives first: that is where space runs out.
            Dim filled = drives.Select(Function(drive) (Name:=drive(0).Hardware, Used:=SensorPicker.Find(drive, ReadingKind.Load, "Used Space"), Temperature:=SensorPicker.Hottest(drive))).
                OrderByDescending(Function(drive) If(drive.Used?.Value, -1.0F))
            For Each drive In filled.Take(MostBars)
                Dim texts = {If(drive.Used Is Nothing, "", $"{drive.Used.Value.Value:N0} %"), If(drive.Temperature Is Nothing, "", $"{drive.Temperature.Value.Value:N0} °C")}
                Dim bar = CreateBar(drive.Name, String.Join("  ·  ", texts.Where(Function(text) text <> "")), drive.Used?.Value)
                bar.Device = drive.Name
                content.Bars.Add(bar)
            Next
            content.Chips = CardChips.ForStorage(facts)
        End Sub

        ''' <summary>Reading and writing of all drives together.</summary>
        Public Function GetDriveTotals(readings As IReadOnlyList(Of SensorReading)) As List(Of DetailTileContent)
            Return {("drives.read", "Card.Read", "Read Rate"), ("drives.write", "Card.Write", "Write Rate")}.Select(
                Function(entry)
                    Dim rates = readings.Where(Function(sensor) sensor.Category = HardwareCategory.Storage AndAlso sensor.Kind = ReadingKind.Throughput AndAlso
                                                                sensor.Name = entry.Item3 AndAlso sensor.Value.HasValue).ToList()
                    Dim total As Single? = Nothing
                    If rates.Count > 0 Then total = rates.Sum(Function(sensor) sensor.Value.Value)
                    Return New DetailTileContent() With {
                        .Key = entry.Item1, .Title = Strings.T(entry.Item2), .Kind = ReadingKind.Throughput, .Category = HardwareCategory.Storage,
                        .Number = total, .Text = SensorFormat.Format(ReadingKind.Throughput, total)}
                End Function).ToList()
        End Function

        ''' <summary>Physical memory in GB; 0 if unknown.</summary>
        Public Function GetMemorySize(readings As IReadOnlyList(Of SensorReading)) As Double
            Return GetMemorySize(GetRam(readings))
        End Function

        Private Function GetMemorySize(ram As (Used As SensorReading, Free As SensorReading)) As Double
            Return If(ram.Used Is Nothing OrElse ram.Free Is Nothing, 0, ram.Used.Value.Value + ram.Free.Value.Value)
        End Function

        Private Function GetRam(readings As IReadOnlyList(Of SensorReading)) As (Used As SensorReading, Free As SensorReading)
            ' "/ram" is physical memory; "/vram" would be physical memory plus page file.
            Dim ram = readings.Where(Function(sensor) sensor.HardwareId = "/ram").ToList()
            Return (SensorPicker.Find(ram, ReadingKind.Data, "Memory Used"), SensorPicker.Find(ram, ReadingKind.Data, "Memory Available"))
        End Function

        ''' <summary>One line about the mainboard: a few temperatures and the fans that are turning.</summary>
        Public Function DescribeBoard(readings As IReadOnlyList(Of SensorReading)) As String
            Dim sensors = InCategory(readings, HardwareCategory.Motherboard)
            Dim temperatures = sensors.Where(Function(sensor) sensor.Kind = ReadingKind.Temperature AndAlso sensor.Value.HasValue AndAlso sensor.Value.Value > 0 AndAlso Not SensorRules.IsLimit(sensor.Name)).Take(2)
            Dim fans = sensors.Where(Function(sensor) sensor.Kind = ReadingKind.Fan AndAlso sensor.Value.HasValue AndAlso sensor.Value.Value > 0)
            Return String.Join("   ", temperatures.Concat(fans).Take(3).Select(
                Function(sensor) $"{SensorNames.Display(sensor.Name)} {sensor.Value.Value:N0} {SensorFormat.Unit(sensor.Kind)}"))
        End Function

        Private Function FindTile(detail As DetailContent, key As String) As DetailTileContent
            Return detail.Sections.SelectMany(Function(section) section.Tiles).First(Function(tile) tile.Key = key)
        End Function

        Private Function CreateBar(title As String, text As String, percent As Single?) As OverviewBar
            Return New OverviewBar() With {.Title = title, .Text = text, .Share = Math.Clamp(If(percent, 0.0F) / 100, 0, 1)}
        End Function

        Private Function InCategory(readings As IReadOnlyList(Of SensorReading), category As HardwareCategory) As List(Of SensorReading)
            Return readings.Where(Function(sensor) sensor.Category = category).ToList()
        End Function
    End Module
End Namespace
