Imports System.Text.Json.Serialization

Namespace Models
    Public Enum BenchmarkKind
        Cpu
        Gpu
        Drive
    End Enum

    ''' <summary>Older versions had three lengths. Now there is only Normal; the others are still in the history.</summary>
    Public Enum BenchmarkLevel
        Quick = 0
        Normal = 1
        Thorough = 2
    End Enum

    ''' <summary>One measured number. The key also names its label and unit.</summary>
    Public NotInheritable Class BenchmarkValue
        Public Property Key As String = ""
        Public Property Value As Double
        ''' <summary>How far the passes were apart, in percent up and down. Nothing with a single pass.</summary>
        Public Property Spread As Double?

        <JsonIgnore>
        Public Property Label As String = ""
        <JsonIgnore>
        Public Property Text As String = ""
        <JsonIgnore>
        Public Property SpreadText As String = ""
        ''' <summary>Change compared with the run before, for example "+3,1 %".</summary>
        <JsonIgnore>
        Public Property Change As String = ""
        ''' <summary>Being measured at this moment.</summary>
        <JsonIgnore>
        Public Property IsActive As Boolean
    End Class

    ''' <summary>One finished benchmark, as stored in the history.</summary>
    Public NotInheritable Class BenchmarkResult
        Public Property Kind As BenchmarkKind
        Public Property Level As BenchmarkLevel
        <JsonIgnore>
        Public ReadOnly Property IsStressTest As Boolean
            Get
                Return Values.Any(Function(value) value.Key = "stress.time")
            End Get
        End Property
        Public Property MeasuredAt As Date
        Public Property Device As String = ""
        Public Property Values As New List(Of BenchmarkValue)()
        Public Property HighestTemperature As Double?
        Public Property AverageClock As Double?
        Public Property AveragePower As Double?
        ''' <summary>Load by other programs just before the start, in percent.</summary>
        Public Property LoadBefore As Double?

        ''' <summary>The most important number of the run.</summary>
        <JsonIgnore>
        Public ReadOnly Property Headline As BenchmarkValue
            Get
                ' The second of each pair is from before the tests with a 3D picture.
                For Each key In {"stress.stable", "cpu.rendermulti", "cpu.multi", "gpu.fps", "gpu.compute"}
                    Dim value = Values.FirstOrDefault(Function(candidate) candidate.Key = key)
                    If value IsNot Nothing Then Return value
                Next
                Return Values.FirstOrDefault()
            End Get
        End Property
        ''' <summary>Length of its bar compared with the best run, 0 to 1.</summary>
        <JsonIgnore>
        Public Property BarShare As Double
        <JsonIgnore>
        Public Property DateText As String = ""
        <JsonIgnore>
        Public Property Summary As String = ""
        <JsonIgnore>
        Public Property Conditions As String = ""
    End Class

    ''' <summary>How far a running benchmark is.</summary>
    Public NotInheritable Class BenchmarkProgress
        Public Sub New(stepKey As String, share As Double, Optional pass As Integer = 1, Optional passes As Integer = 1)
            Me.StepKey = stepKey
            Me.Share = share
            Me.Pass = pass
            Me.Passes = passes
        End Sub

        Public ReadOnly Property StepKey As String
        ''' <summary>0 to 1.</summary>
        Public ReadOnly Property Share As Double
        Public ReadOnly Property Pass As Integer
        Public ReadOnly Property Passes As Integer
    End Class
End Namespace
