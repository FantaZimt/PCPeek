Imports System.Text.Json.Serialization

Namespace Models
    ''' <summary>Average and highest value of one reading while a game was running.</summary>
    Public NotInheritable Class GameValue
        ''' <summary>For example "gpu.temperature", the same names as in the HUD.</summary>
        Public Property Key As String = ""
        Public Property Average As Single
        Public Property Highest As Single
    End Class

    ''' <summary>Summary of one game or one benchmark from start to end. Nothing means: not measured.</summary>
    Public NotInheritable Class GameReport
        Public Property Game As String = ""
        Public Property StartedAt As Date
        ''' <summary>Only the time the game was in front.</summary>
        Public Property PlayedSeconds As Double
        Public Property AverageFps As Single?
        Public Property LowFps As Single?
        Public Property Values As New List(Of GameValue)()
        ''' <summary>Share of the time from 0 to 1.</summary>
        Public Property GraphicsHeatShare As Double?
        Public Property GraphicsPowerShare As Double?
        Public Property ProcessorHeatShare As Double?
        ''' <summary>How long G-SYNC was in use. Nothing if the monitor was not ready for it.</summary>
        Public Property GsyncShare As Double?
        ''' <summary>How long FreeSync was switched on. The driver of AMD does not tell whether it was in use.</summary>
        Public Property FreeSyncShare As Double?
        ''' <summary>Time between two points of the graphs.</summary>
        Public Property StepSeconds As Double
        Public Property Series As New Dictionary(Of String, List(Of Single?))()

        ''' <summary>Only for a benchmark or stress test; Nothing for a game.</summary>
        Public Property Benchmark As BenchmarkKind?
        Public Property IsStressTest As Boolean
        ''' <summary>The tested processor, graphics card or drive.</summary>
        Public Property Device As String = ""
        ''' <summary>What the benchmark has measured.</summary>
        Public Property Results As New List(Of BenchmarkValue)()

        ''' <summary>Where the report is stored.</summary>
        <JsonIgnore>
        Public Property FilePath As String = ""

        ''' <summary>Nothing if this was not measured.</summary>
        Public Function Find(key As String) As GameValue
            Return Values.FirstOrDefault(Function(entry) entry.Key = key)
        End Function

        ''' <summary>Average of processor and graphics card together in watts. Nothing unless both were measured.</summary>
        Public Function GetTotalPower() As Single?
            Dim processor = Find("cpu.power")
            Dim graphics = Find("gpu.power")
            If processor Is Nothing OrElse graphics Is Nothing Then Return Nothing
            ' Rounded like the single values next to it, so the sum is always right.
            Return CSng(Math.Round(processor.Average) + Math.Round(graphics.Average))
        End Function
    End Class
End Namespace
