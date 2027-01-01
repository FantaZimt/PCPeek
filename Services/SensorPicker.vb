Imports System.Text.RegularExpressions
Imports PCPeek.Models

Namespace Services
    ''' <summary>Finds the sensor that best describes a device. Names differ per manufacturer.</summary>
    Public Module SensorPicker
        Private ReadOnly CpuTemperatureNames As String() = {
            "CPU Package", "Core (Tctl/Tdie)", "Core (Tdie)", "Core (Tctl)", "CPU Cores", "Core Max", "Core Average"}

        ' "Ethernet-QoS Packet Scheduler-0000": a layer inside Windows that reports the same numbers as its adapter.
        Private ReadOnly NetworkLayer As New Regex("-\d{4}$", RegexOptions.CultureInvariant)

        Public Function IsNetworkLayer(sensor As SensorReading) As Boolean
            Return NetworkLayer.IsMatch(sensor.Hardware)
        End Function

        Public Function CpuTemperature(sensors As IReadOnlyList(Of SensorReading)) As SensorReading
            Dim named = CpuTemperatureNames.
                Select(Function(name) Find(sensors, ReadingKind.Temperature, name)).
                FirstOrDefault(Function(sensor) sensor IsNot Nothing)
            Return If(named, Hottest(sensors))
        End Function

        ''' <summary>The adapter that has moved the most data. Windows also lists many unused and virtual ones.</summary>
        Public Function MainNetwork(readings As IReadOnlyList(Of SensorReading)) As List(Of SensorReading)
            Return If(readings.
                Where(Function(sensor) sensor.Category = HardwareCategory.Network AndAlso Not IsNetworkLayer(sensor)).
                GroupBy(Function(sensor) sensor.HardwareId).
                Select(Function(group) group.ToList()).
                OrderByDescending(Function(adapter) adapter.Where(Function(sensor) sensor.Kind = ReadingKind.Data).Sum(Function(sensor) If(sensor.Value, 0.0F))).
                ThenBy(Function(adapter) adapter(0).Hardware.Length).
                FirstOrDefault(), New List(Of SensorReading)())
        End Function

        ''' <summary>With several GPUs, the one with the most own memory. That is the dedicated card.</summary>
        Public Function MainGpu(readings As IReadOnlyList(Of SensorReading)) As List(Of SensorReading)
            Return If(readings.
                Where(Function(sensor) sensor.Category = HardwareCategory.Graphics).
                GroupBy(Function(sensor) sensor.HardwareId).
                Select(Function(group) group.ToList()).
                OrderByDescending(Function(gpu) If(Find(gpu, ReadingKind.SmallData, "GPU Memory Total")?.Value, 0.0F)).
                FirstOrDefault(), New List(Of SensorReading)())
        End Function

        Public Function GpuTemperature(sensors As IReadOnlyList(Of SensorReading)) As SensorReading
            Return If(Find(sensors, ReadingKind.Temperature, "GPU Core"), Hottest(sensors))
        End Function

        Public Function GpuLoad(sensors As IReadOnlyList(Of SensorReading)) As SensorReading
            Return If(Find(sensors, ReadingKind.Load, "GPU Core"), Find(sensors, ReadingKind.Load, "D3D 3D"))
        End Function

        Public Function FastestCore(sensors As IReadOnlyList(Of SensorReading)) As SensorReading
            Return sensors.
                Where(Function(sensor) sensor.Kind = ReadingKind.Clock AndAlso
                                       sensor.Value.HasValue AndAlso sensor.Value.Value > 0 AndAlso
                                       sensor.Name.Contains("Core", StringComparison.Ordinal) AndAlso
                                       Not sensor.Name.Contains("Average", StringComparison.Ordinal) AndAlso
                                       Not sensor.Name.Contains("Effective", StringComparison.Ordinal)).
                OrderByDescending(Function(sensor) sensor.Value.Value).
                FirstOrDefault()
        End Function

        ''' <summary>Highest real temperature; skips limits and 0, which drives report when they have no sensor.</summary>
        Public Function Hottest(sensors As IReadOnlyList(Of SensorReading)) As SensorReading
            Return sensors.
                Where(Function(sensor) sensor.Kind = ReadingKind.Temperature AndAlso
                                       sensor.Value.HasValue AndAlso sensor.Value.Value > 0 AndAlso
                                       Not SensorRules.IsLimit(sensor.Name)).
                OrderByDescending(Function(sensor) sensor.Value.Value).
                FirstOrDefault()
        End Function

        Public Function Find(sensors As IReadOnlyList(Of SensorReading), kind As ReadingKind, name As String) As SensorReading
            Return sensors.FirstOrDefault(Function(sensor) sensor.Kind = kind AndAlso sensor.Name = name AndAlso
                                              sensor.Value.HasValue AndAlso
                                              (kind <> ReadingKind.Temperature OrElse sensor.Value.Value > 0))
        End Function

        ''' <summary>Short live text for the heading of a device, for example "57,0 °C   13,1 %   5.528 MHz".</summary>
        Public Function Describe(category As HardwareCategory, sensors As IReadOnlyList(Of SensorReading)) As String
            Dim picks As New List(Of SensorReading)()
            Select Case category
                Case HardwareCategory.Processor
                    picks.AddRange({CpuTemperature(sensors), Find(sensors, ReadingKind.Load, "CPU Total"), FastestCore(sensors)})
                Case HardwareCategory.Graphics
                    picks.AddRange({GpuTemperature(sensors), GpuLoad(sensors), Find(sensors, ReadingKind.Clock, "GPU Core")})
                Case HardwareCategory.Memory
                    picks.AddRange({Hottest(sensors), Find(sensors, ReadingKind.Load, "Memory")})
                Case HardwareCategory.Network
                    Dim download = Find(sensors, ReadingKind.Throughput, "Download Speed")
                    Dim upload = Find(sensors, ReadingKind.Throughput, "Upload Speed")
                    If download Is Nothing OrElse upload Is Nothing Then Return ""
                    Return $"↓ {Text(download)}   ↑ {Text(upload)}"
                Case Else
                    picks.AddRange({Hottest(sensors), Find(sensors, ReadingKind.Load, "Used Space")})
            End Select
            Return String.Join("   ", picks.Where(Function(pick) pick IsNot Nothing).Select(AddressOf Text))
        End Function

        ''' <summary>Lowest to highest current value, for example "45,0 °C – 61,0 °C".</summary>
        Public Function DescribeRange(kind As ReadingKind, sensors As IReadOnlyList(Of SensorReading)) As String
            If SensorRules.KindOrder(kind) >= 100 Then Return ""
            Dim values = sensors.
                Where(Function(sensor) sensor.Value.HasValue AndAlso Not SensorRules.IsLimit(sensor.Name)).
                Select(Function(sensor) sensor.Value.Value).ToList()
            If values.Count = 0 Then Return ""
            Dim lowest = SensorFormat.Format(kind, values.Min())
            Dim highest = SensorFormat.Format(kind, values.Max())
            Return If(lowest = highest, lowest, $"{lowest} – {highest}")
        End Function

        Public Function Text(sensor As SensorReading) As String
            If sensor Is Nothing Then Return SensorFormat.Missing
            Return SensorFormat.Format(sensor.Kind, sensor.Value)
        End Function
    End Module
End Namespace
