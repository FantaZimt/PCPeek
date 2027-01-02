Imports System.Collections.Concurrent
Imports LibreHardwareMonitor.Hardware
Imports PCPeek.Models

Namespace Services
    Public Enum DriverState
        Ready
        Missing
        Outdated
    End Enum

    ''' <summary>
    ''' The only place that talks to LibreHardwareMonitor. Start and Read can take a while,
    ''' so call them from a background thread; all public methods are thread-safe.
    ''' </summary>
    Public Class HardwareService
        Implements IDisposable

        ' The kinds are found at the same time, so the library lists them in a different order every time.
        Private Shared ReadOnly Order As HardwareType() = {
            HardwareType.Motherboard, HardwareType.Cpu, HardwareType.Memory, HardwareType.GpuAmd, HardwareType.GpuNvidia, HardwareType.GpuIntel,
            HardwareType.PowerMonitor, HardwareType.Cooler, HardwareType.EmbeddedController, HardwareType.Storage, HardwareType.Network,
            HardwareType.Psu, HardwareType.Battery}

        Private ReadOnly _gate As New Object()
        Private ReadOnly _averages As New Dictionary(Of String, RunningAverage)()
        Private _computer As Computer
        Private _findingMemory As Task = Task.CompletedTask
        Private _readCount As Long
        Private _disposed As Boolean

        ''' <summary>PawnIO is the kernel driver LibreHardwareMonitor needs for CPU and mainboard sensors.</summary>
        Public Shared Function GetDriverState() As DriverState
            If Not LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled Then Return DriverState.Missing
            If LibreHardwareMonitor.PawnIo.PawnIo.Version < New Version(2, 0, 0, 0) Then Return DriverState.Outdated
            Return DriverState.Ready
        End Function

        ''' <summary>"" if the driver is not installed.</summary>
        Public Shared Function GetDriverVersion() As String
            If Not LibreHardwareMonitor.PawnIo.PawnIo.IsInstalled Then Return ""
            Return If(LibreHardwareMonitor.PawnIo.PawnIo.Version?.ToString(3), "")
        End Function

        ' Only call this inside the lock.
        Private Function GetBoard() As BoardInfo
            Dim board = _computer?.Hardware.FirstOrDefault(Function(hardware) hardware.HardwareType = HardwareType.Motherboard)
            Dim bios = _computer?.SMBios?.Bios
            Return New BoardInfo() With {
                .Name = If(board?.Name, "").Trim(), .BiosVersion = If(bios?.Version, "").Trim(), .BiosDate = bios?.Date}
        End Function

        Public Sub Start()
            SyncLock _gate
                If _disposed OrElse _computer IsNot Nothing Then Return
                Dim computer As New Computer()
                computer.Open()
                _computer = computer
                _findingMemory = Task.Run(Sub() FindMemory(computer))
                FindHardware(computer)
            End SyncLock
        End Sub

        ' Once the computer is open, switching a kind on makes the library look for it. They do not depend on each other,
        ' so they all run at the same time. That takes as long as the slowest one instead of all of them together.
        Private Shared Sub FindHardware(computer As Computer)
            Dim problems As New ConcurrentQueue(Of Exception)()
            Dim find = Function(switchOn As Action) Task.Run(
                Sub()
                    Try
                        switchOn()
                    Catch ex As Exception
                        ' One kind that fails must not hide the others.
                        Debug.WriteLine($"Hardware: {ex.Message}")
                        problems.Enqueue(ex)
                    End Try
                End Sub)

            Using New ShortPauses()
                Dim processor = find(Sub() computer.IsCpuEnabled = True)
                Dim graphics = find(Sub()
                                        ' The library finds graphics by Intel only if it already knows the processor.
                                        If GraphicsReader.HasIntel() Then processor.Wait()
                                        computer.IsGpuEnabled = True
                                    End Sub)
                Task.WaitAll(
                    processor, graphics,
                    find(Sub() computer.IsMotherboardEnabled = True),
                    find(Sub() computer.IsStorageEnabled = True),
                    find(Sub() computer.IsNetworkEnabled = True),
                    find(Sub()
                             computer.IsControllerEnabled = True
                             computer.IsPsuEnabled = True
                             computer.IsBatteryEnabled = True
                             computer.IsPowerMonitorEnabled = True
                         End Sub))
            End Using
            Dim problem As Exception = Nothing
            If problems.TryPeek(problem) AndAlso Not computer.Hardware.Any(Function(hardware) hardware.HardwareType <> HardwareType.Memory) Then
                Throw New InvalidOperationException(problem.Message, problem)
            End If
        End Sub

        ' Asking every memory slot for its module can take longer than everything else together.
        ' So it runs beside the first readings; until then MemoryReader helps out.
        Private Shared Sub FindMemory(computer As Computer)
            Try
                Using New ShortPauses()
                    computer.IsMemoryEnabled = True
                End Using
            Catch ex As Exception
                ' Then there are only the values from Windows, without the modules.
                Debug.WriteLine($"Memory: {ex.Message}")
            End Try
        End Sub

        ''' <summary>Refreshes all hardware and returns every sensor it exposes.</summary>
        Public Function Read() As List(Of SensorReading)
            SyncLock _gate
                If _computer Is Nothing Then Return New List(Of SensorReading)()
                _readCount += 1
                If _readCount = 1 Then
                    Using New ShortPauses()
                        Return ReadAll()
                    End Using
                End If
                ' The first reading covers only a moment, in which the app itself is busy starting. It would spoil the maximum.
                If _readCount = 2 Then ClearStatistics()
                Return ReadAll()
            End SyncLock
        End Function

        ' Only call this inside the lock.
        Private Function ReadAll() As List(Of SensorReading)
            Dim readings As New List(Of SensorReading)()
            Dim seen As New Dictionary(Of String, String)()
            Dim adapters = _computer.Hardware.Where(Function(entry) entry.HardwareType = HardwareType.Network).Select(Function(entry) entry.Name).ToList()
            For Each hardware In _computer.Hardware.OrderBy(Function(entry) Array.IndexOf(Order, entry.HardwareType))
                If hardware.HardwareType = HardwareType.Network AndAlso NetworkReader.IsLayer(hardware.Name, adapters) Then Continue For
                ReadHardware(hardware, hardware.Name, GetCategory(hardware.HardwareType), readings, seen)
            Next
            If Not readings.Any(Function(reading) reading.Category = HardwareCategory.Memory) Then readings.AddRange(MemoryReader.Read().Select(AddressOf AddStatistics))
            Return readings
        End Function

        ''' <summary>What is built in, as far as mainboard and Windows tell.</summary>
        Public Function GetFacts() As HardwareFacts
            Dim facts As New HardwareFacts()
            SyncLock _gate
                facts.Board = GetBoard()
                Dim processors = If(_computer?.SMBios?.Processors, Array.Empty(Of ProcessorInformation)())
                facts.CoreCount = processors.Sum(Function(processor) CInt(processor.CoreCount))
                facts.ThreadCount = processors.Sum(Function(processor) CInt(processor.ThreadCount))
                facts.Memory = GetMemory(If(_computer?.SMBios?.MemoryDevices, Array.Empty(Of MemoryDevice)()).Where(Function(device) device.Size > 0).ToList())
            End SyncLock
            facts.GraphicsCards = ReadGraphics()
            Return facts
        End Function

        ''' <summary>Empty if Windows does not tell.</summary>
        Public Shared Function ReadGraphics() As List(Of GraphicsFacts)
            Try
                Return GraphicsReader.Read()
            Catch ex As Exception
                ' Nice to know, but no reason to show no sensors at all.
                Debug.WriteLine($"Graphics cards: {ex.Message}")
                Return New List(Of GraphicsFacts)()
            End Try
        End Function

        Private Shared Function GetMemory(devices As List(Of MemoryDevice)) As MemoryFacts
            Dim memory As New MemoryFacts() With {
                .Modules = devices.Select(Function(device) New MemoryModule() With {
                    .Slot = If(device.DeviceLocator, "").Trim(), .Bank = If(device.BankLocator, "").Trim(), .Megabytes = device.Size,
                    .Maker = If(device.ManufacturerName, "").Trim(), .PartNumber = If(device.PartNumber, "").Trim()}).ToList()}
            Dim speeds = devices.
                Select(Function(device) CInt(If(device.ConfiguredSpeed > 0, device.ConfiguredSpeed, device.Speed))).
                Where(Function(speed) speed > 0 AndAlso speed < UShort.MaxValue).ToList()
            If speeds.Count > 0 Then memory.Speed = speeds.Min()
            Dim type = If(devices.Count = 0, "", devices(0).Type.ToString())
            If type.Contains("DDR", StringComparison.Ordinal) Then memory.Type = type
            ' Soldered memory counts its channels differently, so there is no common answer.
            If Not type.StartsWith("LP", StringComparison.Ordinal) Then memory.Channels = MemoryChannels.Count(memory.Modules)
            Return memory
        End Function

        ''' <summary>SMART values of all drives, as of the last call of Read.</summary>
        Public Function ReadDrives() As List(Of DriveReport)
            Dim reports As New List(Of DriveReport)()
            SyncLock _gate
                If _computer Is Nothing Then Return reports
                For Each device In _computer.Hardware.OfType(Of LibreHardwareMonitor.Hardware.Storage.StorageDevice)()
                    Try
                        reports.Add(DriveReader.Read(device.Identifier.ToString(), device.Storage))
                    Catch ex As Exception
                        ' One odd drive must not hide the others.
                        Debug.WriteLine($"SMART {device.Name}: {ex.Message}")
                    End Try
                Next
            End SyncLock
            Return reports
        End Function

        ''' <summary>Starts minimum, average and maximum again from now.</summary>
        Public Sub ResetStatistics()
            SyncLock _gate
                If _computer IsNot Nothing Then ClearStatistics()
            End SyncLock
        End Sub

        ' Only call this inside the lock.
        Private Sub ClearStatistics()
            _averages.Clear()
            For Each hardware In _computer.Hardware
                ResetHardware(hardware)
            Next
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            Dim computer As Computer
            SyncLock _gate
                _disposed = True
                computer = _computer
                _computer = Nothing
            End SyncLock
            If computer Is Nothing Then Return
            ' It must not be closed while it is still looking for the memory.
            _findingMemory.Wait()
            computer.Close()
        End Sub

        Private Sub ReadHardware(hardware As IHardware, name As String, category As HardwareCategory,
                                        readings As List(Of SensorReading), seen As Dictionary(Of String, String))
            ' One failing device must not take down the others. Its values are shown as missing, not as stale numbers.
            Dim updated = True
            Try
                hardware.Update()
            Catch ex As Exception
                Debug.WriteLine($"{hardware.Name}: {ex.Message}")
                updated = False
            End Try

            Dim hardwareId = hardware.Identifier.ToString()
            For Each sensor In hardware.Sensors
                Dim id = FindFreeId(sensor.Identifier.ToString(), sensor.Name, seen)
                If id = "" Then Continue For

                ' The library would otherwise keep 24 hours of history per sensor in memory.
                If sensor.ValuesTimeWindow <> TimeSpan.Zero Then sensor.ValuesTimeWindow = TimeSpan.Zero

                Dim value As Single? = If(updated, Clean(sensor.Value), Nothing)
                readings.Add(New SensorReading() With {
                    .Id = id,
                    .HardwareId = hardwareId,
                    .Hardware = name,
                    .Category = category,
                    .Name = sensor.Name,
                    .Kind = GetKind(sensor.SensorType),
                    .Value = value,
                    .Minimum = Clean(sensor.Min),
                    .Average = AddToAverage(id, value),
                    .Maximum = Clean(sensor.Max)
                })
            Next

            ' Example: the fan and voltage chip below the motherboard.
            For Each child In hardware.SubHardware
                ' The chip alone says little, so the name of the board comes first: "MSI Z790 … (Nuvoton NCT6687D)".
                ReadHardware(child, $"{hardware.Name} ({child.Name})", category, readings, seen)
            Next
        End Sub

        ''' <summary>
        ''' The library gives some different sensors the same id, for example the load of "GPU Bus" and "GPU Memory" with NVIDIA.
        ''' Then the second one gets its name added. Empty for a sensor that is really listed twice.
        ''' </summary>
        ''' <param name="seen">The ids so far with the names of their sensors.</param>
        Public Shared Function FindFreeId(id As String, name As String, seen As Dictionary(Of String, String)) As String
            Dim other As String = Nothing
            If seen.TryGetValue(id, other) Then
                If other = name Then Return ""
                id = $"{id}/{name.ToLowerInvariant().Replace(" "c, "-"c)}"
            End If
            Return If(seen.TryAdd(id, name), id, "")
        End Function

        ' For values that do not come from the library, which counts minimum and maximum itself.
        Private Function AddStatistics(reading As SensorReading) As SensorReading
            reading.Average = AddToAverage(reading.Id, reading.Value)
            Dim average = _averages(reading.Id)
            average.Minimum = If(average.Minimum.HasValue, Math.Min(average.Minimum.Value, reading.Value.Value), reading.Value)
            average.Maximum = If(average.Maximum.HasValue, Math.Max(average.Maximum.Value, reading.Value.Value), reading.Value)
            reading.Minimum = average.Minimum
            reading.Maximum = average.Maximum
            Return reading
        End Function

        ''' <summary>Average of all readings since the start or the last reset.</summary>
        Private Function AddToAverage(id As String, value As Single?) As Single?
            Dim average As RunningAverage = Nothing
            If Not _averages.TryGetValue(id, average) Then
                average = New RunningAverage()
                _averages.Add(id, average)
            End If
            If value.HasValue Then
                average.Sum += value.Value
                average.Count += 1
            End If
            If average.Count = 0 Then Return Nothing
            Return CSng(average.Sum / average.Count)
        End Function

        Private Shared Sub ResetHardware(hardware As IHardware)
            For Each sensor In hardware.Sensors
                sensor.ResetMin()
                sensor.ResetMax()
            Next
            For Each child In hardware.SubHardware
                ResetHardware(child)
            Next
        End Sub

        Private Shared Function Clean(value As Single?) As Single?
            If value.HasValue AndAlso Single.IsFinite(value.Value) Then Return value
            Return Nothing
        End Function

        Private Shared Function GetCategory(hardwareType As HardwareType) As HardwareCategory
            Select Case hardwareType
                Case HardwareType.Cpu : Return HardwareCategory.Processor
                Case HardwareType.GpuNvidia, HardwareType.GpuAmd, HardwareType.GpuIntel : Return HardwareCategory.Graphics
                Case HardwareType.Motherboard, HardwareType.SuperIO, HardwareType.EmbeddedController : Return HardwareCategory.Motherboard
                Case HardwareType.Memory : Return HardwareCategory.Memory
                Case HardwareType.Storage : Return HardwareCategory.Storage
                Case HardwareType.Network : Return HardwareCategory.Network
                Case Else : Return HardwareCategory.Other
            End Select
        End Function

        Private Shared Function GetKind(sensorType As SensorType) As ReadingKind
            Dim kind As ReadingKind
            If [Enum].TryParse(sensorType.ToString(), kind) Then Return kind
            Return ReadingKind.Unknown
        End Function

        Private NotInheritable Class RunningAverage
            Public Property Sum As Double
            Public Property Count As Long
            Public Property Minimum As Single?
            Public Property Maximum As Single?
        End Class
    End Class
End Namespace
