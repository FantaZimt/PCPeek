Imports System.Globalization
Imports System.Runtime.InteropServices
Imports System.Text.RegularExpressions
Imports Microsoft.Win32
Imports PCPeek.Models

Namespace Services
    ''' <summary>
    ''' Connection and driver of the graphics cards, from the device manager of Windows.
    ''' This works the same way for NVIDIA, AMD and Intel.
    ''' </summary>
    Public Module GraphicsReader
        Private Const Megabyte As ULong = 1024UL * 1024UL
        ' Without Resizable BAR the processor only sees a window of 256 MB.
        Private Const SmallWindow As ULong = 256UL * Megabyte
        ' Cards with less memory have hardly any use for it, and it is not always possible to tell them from built-in graphics.
        Private Const LeastMemory As ULong = 3UL * 1024UL * Megabyte

        Private Const DisplayClass As String = "{4d36e968-e325-11ce-bfc1-08002be10318}"
        Private Const FilterClass As UInteger = &H200
        Private Const FilterPresent As UInteger = &H100
        Private Const AllocatedConfiguration As UInteger = 2
        Private Const MemoryResource As UInteger = 1
        Private Const LargeMemoryResource As UInteger = 7
        Private Const Success As UInteger = 0

        ' Numbers of the PCI Express properties in Windows.
        Private Const CurrentSpeed As UInteger = 9
        Private Const CurrentWidth As UInteger = 10
        Private Const HighestSpeed As UInteger = 11
        Private Const HighestWidth As UInteger = 12

        ' "AMD Radeon(TM) Graphics" and "AMD Radeon 780M Graphics" are part of the processor.
        Private ReadOnly BuiltIn As New Regex("^AMD .*Graphics$", RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant)

        <StructLayout(LayoutKind.Sequential)>
        Private Structure PropertyKey
            Public Group As Guid
            Public Number As UInteger
        End Structure

        <DllImport("cfgmgr32.dll", CharSet:=CharSet.Unicode, EntryPoint:="CM_Get_Device_ID_List_SizeW")>
        Private Function GetDeviceListSize(ByRef length As UInteger, filter As String, flags As UInteger) As UInteger
        End Function

        <DllImport("cfgmgr32.dll", CharSet:=CharSet.Unicode, EntryPoint:="CM_Get_Device_ID_ListW")>
        Private Function GetDeviceList(filter As String, <Out> buffer As Char(), length As UInteger, flags As UInteger) As UInteger
        End Function

        <DllImport("cfgmgr32.dll", CharSet:=CharSet.Unicode, EntryPoint:="CM_Locate_DevNodeW")>
        Private Function FindDevice(ByRef device As UInteger, id As String, flags As UInteger) As UInteger
        End Function

        <DllImport("cfgmgr32.dll", EntryPoint:="CM_Get_Parent")>
        Private Function GetParent(ByRef parent As UInteger, device As UInteger, flags As UInteger) As UInteger
        End Function

        <DllImport("cfgmgr32.dll", EntryPoint:="CM_Get_DevNode_PropertyW")>
        Private Function GetNumberProperty(device As UInteger, ByRef key As PropertyKey, ByRef type As UInteger, ByRef value As UInteger, ByRef size As UInteger, flags As UInteger) As UInteger
        End Function

        <DllImport("cfgmgr32.dll", EntryPoint:="CM_Get_First_Log_Conf")>
        Private Function GetConfiguration(ByRef configuration As IntPtr, device As UInteger, flags As UInteger) As UInteger
        End Function

        <DllImport("cfgmgr32.dll", EntryPoint:="CM_Free_Log_Conf_Handle")>
        Private Function FreeConfiguration(configuration As IntPtr) As UInteger
        End Function

        <DllImport("cfgmgr32.dll", EntryPoint:="CM_Get_Next_Res_Des")>
        Private Function GetNextResource(ByRef resource As IntPtr, previous As IntPtr, kind As UInteger, ByRef foundKind As UInteger, flags As UInteger) As UInteger
        End Function

        <DllImport("cfgmgr32.dll", EntryPoint:="CM_Free_Res_Des_Handle")>
        Private Function FreeResource(resource As IntPtr) As UInteger
        End Function

        <DllImport("cfgmgr32.dll", EntryPoint:="CM_Get_Res_Des_Data_Size")>
        Private Function GetResourceSize(ByRef size As UInteger, resource As IntPtr, flags As UInteger) As UInteger
        End Function

        <DllImport("cfgmgr32.dll", EntryPoint:="CM_Get_Res_Des_Data")>
        Private Function GetResourceData(resource As IntPtr, <Out> buffer As Byte(), size As UInteger, flags As UInteger) As UInteger
        End Function

        <DllImport("nvml.dll", EntryPoint:="nvmlInit_v2")>
        Public Function StartNvidia() As Integer
        End Function

        <DllImport("nvml.dll", EntryPoint:="nvmlShutdown")>
        Public Function StopNvidia() As Integer
        End Function

        <DllImport("nvml.dll", EntryPoint:="nvmlDeviceGetCount_v2")>
        Private Function GetNvidiaCount(ByRef count As UInteger) As Integer
        End Function

        <DllImport("nvml.dll", EntryPoint:="nvmlDeviceGetHandleByIndex_v2")>
        Private Function GetNvidiaCard(index As UInteger, ByRef card As IntPtr) As Integer
        End Function

        <DllImport("nvml.dll", EntryPoint:="nvmlDeviceGetName")>
        Private Function GetNvidiaName(card As IntPtr, <Out> name As Byte(), length As UInteger) As Integer
        End Function

        <DllImport("nvml.dll", EntryPoint:="nvmlDeviceGetMaxPcieLinkGeneration")>
        Private Function GetNvidiaGeneration(card As IntPtr, ByRef generation As UInteger) As Integer
        End Function

        ''' <summary>All graphics cards in a slot. Virtual monitors and similar are left out.</summary>
        Public Function Read() As List(Of GraphicsFacts)
            Dim cards As New List(Of GraphicsFacts)()
            For Each id In GetDeviceIds().Where(Function(entry) entry.StartsWith("PCI\", StringComparison.OrdinalIgnoreCase))
                Dim device As UInteger
                If FindDevice(device, id, 0) <> Success Then Continue For
                Dim card As New GraphicsFacts() With {.BarBytes = GetLargestMemoryRange(device), .Maker = CardMakers.Find(id)}
                ReadConnection(card, device)
                Dim memory = ReadDriver(card, id)
                card.ResizableBar = JudgeBar(card.Name, card.BarBytes, memory)
                If card.Name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) Then ReadNvidiaConnection(card)
                If card.Name <> "" Then cards.Add(card)
            Next
            Return cards
        End Function

        ''' <summary>Whether graphics by Intel are in this PC, on a card or inside the processor.</summary>
        Public Function HasIntel() As Boolean
            Return GetDeviceIds().Any(Function(id) id.StartsWith("PCI\VEN_8086", StringComparison.OrdinalIgnoreCase))
        End Function

        ''' <summary>Nothing if a statement would not be reliable or not useful.</summary>
        Public Function JudgeBar(name As String, barBytes As ULong, memoryBytes As ULong) As Boolean?
            If barBytes = 0 OrElse memoryBytes < LeastMemory OrElse BuiltIn.IsMatch(name) Then Return Nothing
            Return barBytes > SmallWindow
        End Function

        ''' <summary>"32.0.16.2147" is "621.47" for NVIDIA. Other makers keep the number of Windows.</summary>
        Public Function GetDriverName(cardName As String, windowsVersion As String) As String
            Dim digits = windowsVersion.Replace(".", "")
            If Not cardName.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) OrElse digits.Length < 5 Then Return windowsVersion
            Return digits.Substring(digits.Length - 5).Insert(3, ".")
        End Function

        Private Function GetDeviceIds() As String()
            Dim length As UInteger
            If GetDeviceListSize(length, DisplayClass, FilterClass Or FilterPresent) <> Success OrElse length = 0 Then Return Array.Empty(Of String)()
            Dim buffer(CInt(length) - 1) As Char
            If GetDeviceList(DisplayClass, buffer, length, FilterClass Or FilterPresent) <> Success Then Return Array.Empty(Of String)()
            Return New String(buffer).Split(ChrW(0), StringSplitOptions.RemoveEmptyEntries)
        End Function

        Private Sub ReadConnection(card As GraphicsFacts, graphicsDevice As UInteger)
            ' Some cards contain a small switch of their own. The slowest part on the way to the slot counts.
            ' The slot itself does not tell Windows what it can do, so the search ends there.
            Dim device = graphicsDevice
            Do
                Dim most = GetPciNumber(device, HighestSpeed)
                Dim mostLanes = GetPciNumber(device, HighestWidth)
                If most = 0 OrElse mostLanes = 0 Then Exit Do
                card.MostPcieGeneration = Lower(card.MostPcieGeneration, most)
                card.MostPcieLanes = Lower(card.MostPcieLanes, mostLanes)
                card.PcieGeneration = Lower(card.PcieGeneration, GetPciNumber(device, CurrentSpeed))
                card.PcieLanes = Lower(card.PcieLanes, GetPciNumber(device, CurrentWidth))
            Loop While GetParent(device, device, 0) = Success
        End Sub

        ' 0 means unknown.
        Private Function Lower(known As Integer, found As Integer) As Integer
            If known = 0 OrElse found = 0 Then Return Math.Max(known, found)
            Return Math.Min(known, found)
        End Function

        ' Windows only knows the speed of this moment, which drops when there is nothing to do.
        ' The driver of NVIDIA knows what this card reaches in this PC.
        Private Sub ReadNvidiaConnection(card As GraphicsFacts)
            Try
                If StartNvidia() <> 0 Then Return
                Try
                    Dim handle = FindNvidiaCard(card.Name)
                    Dim generation As UInteger
                    If handle <> IntPtr.Zero AndAlso GetNvidiaGeneration(handle, generation) = 0 AndAlso generation > 0 Then
                        card.PcieGeneration = CInt(generation)
                        card.IsPcieCertain = True
                    End If
                Finally
                    StopNvidia()
                End Try
            Catch ex As Exception When TypeOf ex Is DllNotFoundException OrElse TypeOf ex Is EntryPointNotFoundException
                ' Very old driver: the value of Windows stays.
            End Try
        End Sub

        ''' <summary>Only between StartNvidia and StopNvidia. Zero if the driver does not know the card.</summary>
        Public Function FindNvidiaCard(cardName As String) As IntPtr
            Dim count As UInteger
            If GetNvidiaCount(count) <> 0 Then Return IntPtr.Zero
            For index = 0 To CInt(count) - 1
                Dim handle As IntPtr
                Dim name(95) As Byte
                If GetNvidiaCard(CUInt(index), handle) <> 0 OrElse GetNvidiaName(handle, name, CUInt(name.Length)) <> 0 Then Continue For
                If System.Text.Encoding.ASCII.GetString(name).TrimEnd(ChrW(0)) = cardName Then Return handle
            Next
            Return IntPtr.Zero
        End Function

        Private Function GetPciNumber(device As UInteger, number As UInteger) As Integer
            Dim key As New PropertyKey() With {.Group = New Guid("3ab22e31-8264-4b4e-9af5-a8d2d8e33e62"), .Number = number}
            Dim type, value As UInteger
            Dim size As UInteger = 4
            Return If(GetNumberProperty(device, key, type, value, size, 0) = Success AndAlso value < 100, CInt(value), 0)
        End Function

        Private Function GetLargestMemoryRange(device As UInteger) As ULong
            Dim configuration As IntPtr
            If GetConfiguration(configuration, device, AllocatedConfiguration) <> Success Then Return 0
            Try
                Return Math.Max(GetLargestRange(configuration, MemoryResource), GetLargestRange(configuration, LargeMemoryResource))
            Finally
                FreeConfiguration(configuration)
            End Try
        End Function

        Private Function GetLargestRange(configuration As IntPtr, kind As UInteger) As ULong
            Dim largest = 0UL
            Dim current = configuration
            Dim nextResource As IntPtr
            Dim foundKind, size As UInteger
            While GetNextResource(nextResource, current, kind, foundKind, 0) = Success
                If current <> configuration Then FreeResource(current)
                current = nextResource
                If GetResourceSize(size, current, 0) = Success AndAlso size >= 24 Then
                    Dim data(CInt(size) - 1) As Byte
                    If GetResourceData(current, data, size, 0) = Success Then
                        ' Two numbers of 4 bytes, then the first and the last address.
                        Dim first = BitConverter.ToUInt64(data, 8)
                        Dim last = BitConverter.ToUInt64(data, 16)
                        If last > first Then largest = Math.Max(largest, last - first + 1UL)
                    End If
                End If
            End While
            If current <> configuration Then FreeResource(current)
            Return largest
        End Function

        ''' <summary>Fills in name and driver and returns the size of the graphics memory.</summary>
        Private Function ReadDriver(card As GraphicsFacts, id As String) As ULong
            Using entry = Registry.LocalMachine.OpenSubKey("SYSTEM\CurrentControlSet\Enum\" & id)
                Dim driver = TryCast(entry?.GetValue("Driver"), String)
                If driver Is Nothing Then Return 0
                Using details = Registry.LocalMachine.OpenSubKey("SYSTEM\CurrentControlSet\Control\Class\" & driver)
                    If details Is Nothing Then Return 0
                    card.Name = If(TryCast(details.GetValue("DriverDesc"), String), "").Trim()
                    card.DriverVersion = If(TryCast(details.GetValue("RadeonSoftwareVersion"), String),
                                            GetDriverName(card.Name, If(TryCast(details.GetValue("DriverVersion"), String), "")))
                    Dim day As Date
                    If Date.TryParseExact(TryCast(details.GetValue("DriverDate"), String), "M-d-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, day) Then card.DriverDate = day
                    Dim memory = details.GetValue("HardwareInformation.qwMemorySize")
                    Return If(TypeOf memory Is Long, CULng(Math.Max(0L, CLng(memory))), 0UL)
                End Using
            End Using
        End Function
    End Module
End Namespace
