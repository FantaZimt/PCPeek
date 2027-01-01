Imports System.Runtime.InteropServices
Imports PCPeek.Models

Namespace Services
    ''' <summary>What slows processor and graphics card down at this moment. Nothing means: unknown.</summary>
    Public Structure LimitState
        Public Property GraphicsHeat As Boolean?
        ''' <summary>The card uses as much power as it may. Normal under full load.</summary>
        Public Property GraphicsPower As Boolean?
        Public Property ProcessorHeat As Boolean?
    End Structure

    ''' <summary>Asks the NVIDIA driver why the card does not run faster, and the processor how far away its highest temperature is.</summary>
    Public NotInheritable Class GameLimits
        Implements IDisposable

        Private Const PowerReason As ULong = &H4
        Private Const SoftHeatReason As ULong = &H20
        Private Const HardHeatReason As ULong = &H40
        ' Intel slows down when this distance is used up.
        Private Const SmallestDistance As Single = 1
        ' Before the driver is ready, every sensor reports 0.
        Private Const LowestHotTemperature As Single = 80

        Private _card As IntPtr
        Private _isOpen As Boolean

        <DllImport("nvml.dll", EntryPoint:="nvmlDeviceGetCurrentClocksThrottleReasons")>
        Private Shared Function GetReasons(card As IntPtr, ByRef reasons As ULong) As Integer
        End Function

        ''' <param name="cardName">Name of the graphics card the game runs on.</param>
        Public Sub New(cardName As String)
            If String.IsNullOrEmpty(cardName) OrElse Not cardName.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) Then Return
            Try
                _isOpen = GraphicsReader.StartNvidia() = 0
                If _isOpen Then _card = GraphicsReader.FindNvidiaCard(cardName)
            Catch ex As Exception When TypeOf ex Is DllNotFoundException OrElse TypeOf ex Is EntryPointNotFoundException
                _isOpen = False
            End Try
        End Sub

        Public Function Read(readings As IReadOnlyList(Of SensorReading)) As LimitState
            Dim state As New LimitState() With {.ProcessorHeat = JudgeProcessor(readings)}
            Dim reasons As ULong
            Try
                If _card <> IntPtr.Zero AndAlso GetReasons(_card, reasons) = 0 Then
                    state.GraphicsHeat = (reasons And (SoftHeatReason Or HardHeatReason)) <> 0
                    state.GraphicsPower = (reasons And PowerReason) <> 0
                End If
            Catch ex As EntryPointNotFoundException
                _card = IntPtr.Zero
            End Try
            Return state
        End Function

        ''' <summary>Nothing if the processor does not report its limit, as with AMD.</summary>
        Public Shared Function JudgeProcessor(readings As IReadOnlyList(Of SensorReading)) As Boolean?
            Dim processor = readings.Where(Function(reading) reading.Category = HardwareCategory.Processor).ToList()
            Dim distances = processor.Where(Function(reading) reading.Value.HasValue AndAlso reading.Name.Contains("Distance to TjMax", StringComparison.Ordinal)).Select(Function(reading) reading.Value.Value).ToList()
            Dim temperature = SensorPicker.CpuTemperature(processor)?.Value
            If distances.Count = 0 OrElse Not temperature.HasValue Then Return Nothing
            Return temperature.Value >= LowestHotTemperature AndAlso distances.Min() <= SmallestDistance
        End Function

        Public Sub Dispose() Implements IDisposable.Dispose
            If _isOpen Then GraphicsReader.StopNvidia()
            _isOpen = False
            _card = IntPtr.Zero
        End Sub
    End Class
End Namespace
