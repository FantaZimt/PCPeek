Imports System.Runtime.InteropServices
Imports PCPeek.Models

Namespace Services
    ''' <summary>
    ''' How full the memory is, straight from Windows. Used until LibreHardwareMonitor has found the memory modules.
    ''' Names and ids are the same as there, so nobody notices when it takes over.
    ''' </summary>
    Public Module MemoryReader
        Private Const BytesPerGigabyte As Double = 1024.0 * 1024 * 1024

        <StructLayout(LayoutKind.Sequential)>
        Private Structure MemoryStatus
            Public Length As UInteger
            Public LoadPercent As UInteger
            Public Total As ULong
            Public Available As ULong
            Public TotalWithPageFile As ULong
            Public AvailableWithPageFile As ULong
            Public TotalVirtual As ULong
            Public AvailableVirtual As ULong
            Public AvailableExtended As ULong
        End Structure

        <DllImport("kernel32.dll", EntryPoint:="GlobalMemoryStatusEx")>
        Private Function ReadStatus(ByRef status As MemoryStatus) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        ''' <summary>Empty if Windows does not tell.</summary>
        Public Function Read() As List(Of SensorReading)
            Dim status As New MemoryStatus() With {.Length = CUInt(Marshal.SizeOf(Of MemoryStatus)())}
            If Not ReadStatus(status) OrElse status.Total = 0 OrElse status.TotalWithPageFile = 0 Then Return New List(Of SensorReading)()
            Return CreateReadings("/vram", "Virtual Memory", 2, 1, status.TotalWithPageFile, status.AvailableWithPageFile).
                Concat(CreateReadings("/ram", "Total Memory", 0, 0, status.Total, status.Available)).ToList()
        End Function

        Private Function CreateReadings(id As String, hardware As String, firstData As Integer, load As Integer, total As Double, available As Double) As SensorReading()
            Return {
                Create(id, hardware, $"data/{firstData}", "Memory Used", ReadingKind.Data, (total - available) / BytesPerGigabyte),
                Create(id, hardware, $"data/{firstData + 1}", "Memory Available", ReadingKind.Data, available / BytesPerGigabyte),
                Create(id, hardware, $"load/{load}", "Memory", ReadingKind.Load, 100 - 100 * available / total)}
        End Function

        Private Function Create(id As String, hardware As String, sensor As String, name As String, kind As ReadingKind, value As Double) As SensorReading
            Return New SensorReading() With {
                .Id = $"{id}/{sensor}", .HardwareId = id, .Hardware = hardware, .Category = HardwareCategory.Memory,
                .Name = name, .Kind = kind, .Value = CSng(value)}
        End Function
    End Module
End Namespace
