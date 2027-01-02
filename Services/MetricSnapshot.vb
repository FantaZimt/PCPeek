Imports PCPeek.Models

Namespace Services
    ''' <summary>
    ''' All readings of one moment, for HUD and warnings. A source is either the id of a sensor or a standard
    ''' value such as "auto:cpu.temperature", which finds the right sensor on any computer.
    ''' </summary>
    Public Class MetricSnapshot
        Public Const Prefix As String = "auto:"

        Public Const GamePrefix As String = "auto:game."
        ''' <summary>G-SYNC or FreeSync. A state and not a number, so it is offered for the HUD but not for warnings.</summary>
        Public Const SyncSource As String = "auto:gpu.sync"

        Public Shared ReadOnly StandardSources As String() = {
            "auto:game.fps", "auto:game.low", "auto:game.frametime", "auto:game.latency", "auto:game.input",
            "auto:cpu.temperature", "auto:cpu.load", "auto:cpu.clock", "auto:cpu.power",
            "auto:gpu.temperature", "auto:gpu.load", "auto:gpu.clock", "auto:gpu.power", "auto:gpu.memory", SyncSource,
            "auto:ram.load", "auto:drive.temperature", "auto:drive.life"}

        Private ReadOnly _byId As New Dictionary(Of String, SensorReading)()
        Private ReadOnly _standard As New Dictionary(Of String, SensorReading)()

        ''' <param name="frames">Values of the game in the foreground, or Nothing.</param>
        ''' <param name="sync">G-SYNC or FreeSync, or Nothing.</param>
        Public Sub New(readings As IReadOnlyList(Of SensorReading), Optional frames As FrameSummary = Nothing, Optional sync As SyncStatus = Nothing)
            Me.Sync = sync
            For Each reading In readings
                _byId(reading.Id) = reading
            Next

            _standard("auto:game.fps") = CreateGameReading(frames?.Program, ReadingKind.Fps, frames?.Fps)
            _standard("auto:game.low") = CreateGameReading(frames?.Program, ReadingKind.Fps, frames?.LowFps)
            _standard("auto:game.frametime") = CreateGameReading(frames?.Program, ReadingKind.Latency, frames?.FrameTime)
            _standard("auto:game.latency") = CreateGameReading(frames?.Program, ReadingKind.Latency, frames?.DisplayLatency)
            _standard("auto:game.input") = CreateGameReading(frames?.Program, ReadingKind.Latency, frames?.InputLatency)

            Dim cpu = readings.Where(Function(sensor) sensor.Category = HardwareCategory.Processor).ToList()
            Dim gpu = SensorPicker.MainGpu(readings)
            Dim ram = readings.Where(Function(sensor) sensor.HardwareId = "/ram").ToList()
            Dim drives = readings.Where(Function(sensor) sensor.Category = HardwareCategory.Storage).ToList()

            _standard("auto:cpu.temperature") = SensorPicker.CpuTemperature(cpu)
            _standard("auto:cpu.load") = SensorPicker.Find(cpu, ReadingKind.Load, "CPU Total")
            _standard("auto:cpu.clock") = SensorPicker.FastestCore(cpu)
            _standard("auto:cpu.power") = If(SensorPicker.Find(cpu, ReadingKind.Power, "CPU Package"), SensorPicker.Find(cpu, ReadingKind.Power, "Package"))
            _standard("auto:gpu.temperature") = SensorPicker.GpuTemperature(gpu)
            _standard("auto:gpu.load") = SensorPicker.GpuLoad(gpu)
            _standard("auto:gpu.clock") = SensorPicker.Find(gpu, ReadingKind.Clock, "GPU Core")
            _standard("auto:gpu.power") = If(SensorPicker.Find(gpu, ReadingKind.Power, "GPU Package"), SensorPicker.Find(gpu, ReadingKind.Power, "GPU Total"))
            _standard("auto:gpu.memory") = SensorPicker.Find(gpu, ReadingKind.Load, "GPU Memory")
            If sync IsNot Nothing AndAlso sync.Front.HasValue Then
                _standard(SyncSource) = New SensorReading() With {.Hardware = If(gpu.FirstOrDefault()?.Hardware, ""), .Name = sync.Name, .Kind = ReadingKind.Sync, .Value = sync.Front.Value}
            End If
            _standard("auto:ram.load") = SensorPicker.Find(ram, ReadingKind.Load, "Memory")
            _standard("auto:drive.temperature") = SensorPicker.Hottest(drives)
            _standard("auto:drive.life") = drives.
                Where(Function(sensor) sensor.Kind = ReadingKind.Level AndAlso sensor.Name = "Life" AndAlso sensor.Value.HasValue).
                OrderBy(Function(sensor) sensor.Value.Value).FirstOrDefault()
        End Sub

        Public ReadOnly Property Sync As SyncStatus

        Private Shared Function CreateGameReading(program As String, kind As ReadingKind, value As Single?) As SensorReading
            If Not value.HasValue Then Return Nothing
            Return New SensorReading() With {.Hardware = program, .Kind = kind, .Value = value, .Maximum = value}
        End Function

        ''' <summary>Nothing if the source is not available right now.</summary>
        Public Function Find(source As String) As SensorReading
            Dim reading As SensorReading = Nothing
            If _standard.TryGetValue(source, reading) OrElse _byId.TryGetValue(source, reading) Then Return reading
            Return Nothing
        End Function

        Public Shared Function IsStandard(source As String) As Boolean
            Return source.StartsWith(Prefix, StringComparison.Ordinal)
        End Function

        ''' <summary>Kind of a source, also known for standard values that are missing at the moment.</summary>
        Public Function GetKind(source As String) As ReadingKind
            If IsStandard(source) Then
                Select Case source.Substring(source.LastIndexOf("."c) + 1)
                    Case "temperature" : Return ReadingKind.Temperature
                    Case "clock" : Return ReadingKind.Clock
                    Case "power" : Return ReadingKind.Power
                    Case "life" : Return ReadingKind.Level
                    Case "sync" : Return ReadingKind.Sync
                    Case "fps", "low" : Return ReadingKind.Fps
                    Case "frametime", "latency", "input" : Return ReadingKind.Latency
                    Case Else : Return ReadingKind.Load
                End Select
            End If
            Return If(Find(source)?.Kind, ReadingKind.Unknown)
        End Function

        ''' <summary>Readable name, for example "CPU-Temperatur" or the name of the sensor.</summary>
        Public Function GetTitle(source As String) As String
            If source = SyncSource AndAlso Sync IsNot Nothing Then Return Sync.Name
            If IsStandard(source) Then Return Strings.T("Metric." & source.Substring(Prefix.Length))
            Dim reading = Find(source)
            Return If(reading Is Nothing, Strings.T("Metric.Missing"), SensorNames.Display(reading.Name))
        End Function

        ''' <summary>Device and type, to tell sensors with the same name apart.</summary>
        Public Function GetDetail(source As String) As String
            Dim reading = Find(source)
            If reading Is Nothing Then Return If(IsStandard(source), Strings.T("Metric.Missing"), source)
            Return $"{SensorNames.Display(reading.Hardware)}  ·  {Strings.T("Kind." & reading.Kind.ToString())}"
        End Function
    End Class
End Namespace
