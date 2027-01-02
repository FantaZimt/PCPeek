Namespace Models
    Public Enum HardwareCategory
        Processor
        Graphics
        Motherboard
        Memory
        Storage
        Network
        Other
    End Enum

    Public Enum ReadingKind
        Voltage
        Current
        Power
        Clock
        Temperature
        Load
        Frequency
        Fan
        Flow
        Control
        Level
        Factor
        Data
        SmallData
        Throughput
        TimeSpan
        Timing
        Energy
        Noise
        Conductivity
        Humidity
        Fps
        Latency
        ''' <summary>G-SYNC or FreeSync; the value is a SyncState.</summary>
        Sync
        Unknown
    End Enum

    ''' <summary>One sensor at one moment. Nothing means the hardware did not report a value.</summary>
    Public NotInheritable Class SensorReading
        Public Property Id As String = ""
        Public Property HardwareId As String = ""
        Public Property Hardware As String = ""
        Public Property Category As HardwareCategory
        Public Property Name As String = ""
        Public Property Kind As ReadingKind
        Public Property Value As Single?
        Public Property Minimum As Single?
        Public Property Average As Single?
        Public Property Maximum As Single?
    End Class
End Namespace
