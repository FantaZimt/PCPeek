Imports System.Runtime.InteropServices
Imports PCPeek.Models

Namespace Services
    ''' <summary>
    ''' Asks the graphics driver for G-SYNC (NVIDIA, through NVAPI) or FreeSync (AMD, through ADLX). Only reads, never changes a setting.
    ''' The answer can take some hundredths of a second, so this does not belong on the thread of the window.
    ''' </summary>
    Public Module SyncReader
        Private Const NvidiaInitialize As UInteger = &H150E828UI
        Private Const NvidiaFindDisplay As UInteger = &HAE457190UI
        Private Const NvidiaGetInfo As UInteger = &HDF8FDA57UI
        ' Version 1 of a structure of 24 bytes.
        Private Const NvidiaInfoVersion As UInteger = &H10018UI

        ' Bits of the answer.
        Private Const IsActiveBit As UInteger = 1
        Private Const IsPossibleBit As UInteger = 2
        Private Const IsInModeBit As UInteger = 16

        ' Places in the function tables of ADLX. They have been the same since its first version.
        Private Const SystemDisplayServices As Integer = 3
        Private Const ObjectRelease As Integer = 1
        Private Const ServicesDisplays As Integer = 4
        Private Const ServicesFreeSync As Integer = 9
        Private Const ListSize As Integer = 3
        Private Const ListItem As Integer = 11
        Private Const FreeSyncSupported As Integer = 3
        Private Const FreeSyncEnabled As Integer = 4

        Private _isNvidiaReady As Boolean
        Private _amdSystem As IntPtr
        ' Without the driver there is no need to try again and again.
        Private _isUnavailable As Boolean

        <UnmanagedFunctionPointer(CallingConvention.Cdecl)>
        Private Delegate Function NvidiaStart() As Integer
        <UnmanagedFunctionPointer(CallingConvention.Cdecl)>
        Private Delegate Function NvidiaFind(<MarshalAs(UnmanagedType.LPStr)> name As String, ByRef id As UInteger) As Integer
        <UnmanagedFunctionPointer(CallingConvention.Cdecl)>
        Private Delegate Function NvidiaInfo(id As UInteger, <[In], Out, MarshalAs(UnmanagedType.LPArray, SizeConst:=6)> data As UInteger()) As Integer

        <UnmanagedFunctionPointer(CallingConvention.StdCall)>
        Friend Delegate Function AmdRelease(source As IntPtr) As Integer
        <UnmanagedFunctionPointer(CallingConvention.StdCall)>
        Friend Delegate Function AmdSize(source As IntPtr) As UInteger
        <UnmanagedFunctionPointer(CallingConvention.StdCall)>
        Friend Delegate Function AmdGet(source As IntPtr, ByRef result As IntPtr) As Integer
        <UnmanagedFunctionPointer(CallingConvention.StdCall)>
        Friend Delegate Function AmdGetItem(source As IntPtr, index As UInteger, ByRef result As IntPtr) As Integer
        <UnmanagedFunctionPointer(CallingConvention.StdCall)>
        Friend Delegate Function AmdGetFor(source As IntPtr, display As IntPtr, ByRef result As IntPtr) As Integer
        <UnmanagedFunctionPointer(CallingConvention.StdCall)>
        Friend Delegate Function AmdAsk(source As IntPtr, ByRef answer As Byte) As Integer

        ' Both belong to the driver. This app runs as administrator, so they are only loaded from the folder of Windows.
        <DllImport("nvapi64.dll", EntryPoint:="nvapi_QueryInterface", CallingConvention:=CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)>
        Private Function GetNvidiaFunction(id As UInteger) As IntPtr
        End Function

        <DllImport("amdadlx64.dll", EntryPoint:="ADLXQueryFullVersion", CallingConvention:=CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)>
        Private Function GetAmdVersion(ByRef version As ULong) As Integer
        End Function

        <DllImport("amdadlx64.dll", EntryPoint:="ADLXInitialize", CallingConvention:=CallingConvention.Cdecl), DefaultDllImportSearchPaths(DllImportSearchPath.System32)>
        Private Function StartAmd(version As ULong, ByRef system As IntPtr) As Integer
        End Function

        ''' <param name="cardName">The main graphics card.</param>
        ''' <param name="onlyFront">Leaves out the other monitors, which is faster.</param>
        ''' <returns>Nothing if the card or its driver does not know such a thing.</returns>
        Public Function Read(cardName As String, onlyFront As Boolean) As SyncStatus
            If _isUnavailable OrElse String.IsNullOrEmpty(cardName) Then Return Nothing
            Try
                If cardName.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) Then Return ReadNvidia(onlyFront)
                If IsAmd(cardName) Then Return ReadAmd()
            Catch ex As Exception
                ' No driver, or one that is too old. Nice to know, but no reason to disturb anything else.
                Debug.WriteLine($"G-SYNC: {ex.Message}")
                _isUnavailable = True
            End Try
            Return Nothing
        End Function

        Friend Function IsAmd(cardName As String) As Boolean
            Return cardName.Contains("AMD", StringComparison.OrdinalIgnoreCase) OrElse cardName.Contains("Radeon", StringComparison.OrdinalIgnoreCase)
        End Function

        ' ----- NVIDIA -----

        Private Function ReadNvidia(onlyFront As Boolean) As SyncStatus
            If Not _isNvidiaReady Then
                If FindNvidia(Of NvidiaStart)(NvidiaInitialize)() <> 0 Then Return Nothing
                _isNvidiaReady = True
            End If
            Dim status As New SyncStatus() With {.ProcessId = NativeMethods.GetForegroundProcessId()}
            Dim front = NativeMethods.GetForegroundMonitorName()
            If onlyFront Then
                status.Front = ReadMonitor(front)
                Return status
            End If
            Dim names = NativeMethods.GetMonitorNames()
            status.Monitors = names.Select(AddressOf ReadMonitor).ToList()
            Dim index = names.IndexOf(front)
            If index >= 0 Then status.Front = status.Monitors(index)
            Return status
        End Function

        Private Function ReadMonitor(name As String) As SyncState?
            Dim id As UInteger
            If name = "" OrElse FindNvidia(Of NvidiaFind)(NvidiaFindDisplay)(name, id) <> 0 Then Return Nothing
            Dim data(5) As UInteger
            data(0) = NvidiaInfoVersion
            If FindNvidia(Of NvidiaInfo)(NvidiaGetInfo)(id, data) <> 0 Then Return Nothing
            Return JudgeNvidia(data(1))
        End Function

        Friend Function JudgeNvidia(answer As UInteger) As SyncState
            If (answer And IsActiveBit) <> 0 Then Return SyncState.Active
            If (answer And IsInModeBit) <> 0 Then Return SyncState.Ready
            Return If((answer And IsPossibleBit) <> 0, SyncState.Off, SyncState.Unsupported)
        End Function

        Private Function FindNvidia(Of T)(id As UInteger) As T
            Dim place = GetNvidiaFunction(id)
            ' Drivers before 525 do not know the question.
            If place = IntPtr.Zero Then Throw New EntryPointNotFoundException()
            Return Marshal.GetDelegateForFunctionPointer(Of T)(place)
        End Function

        ' ----- AMD -----

        Private Function ReadAmd() As SyncStatus
            If _amdSystem = IntPtr.Zero Then
                Dim version As ULong
                If Not IsSuccess(GetAmdVersion(version)) OrElse Not IsSuccess(StartAmd(version, _amdSystem)) OrElse _amdSystem = IntPtr.Zero Then
                    _amdSystem = IntPtr.Zero
                    _isUnavailable = True
                    Return Nothing
                End If
            End If
            Dim state = ReadFreeSync(_amdSystem)
            If Not state.HasValue Then Return Nothing
            Return New SyncStatus() With {.IsFreeSync = True, .Front = state, .Monitors = {state}, .ProcessId = NativeMethods.GetForegroundProcessId()}
        End Function

        ''' <summary>The best state of all monitors. Nothing if there is no answer.</summary>
        Friend Function ReadFreeSync(system As IntPtr) As SyncState?
            Dim best As SyncState? = Nothing
            Dim services, displays As IntPtr
            Try
                If Not IsSuccess(FindAmd(Of AmdGet)(system, SystemDisplayServices)(system, services)) OrElse services = IntPtr.Zero Then Return Nothing
                If Not IsSuccess(FindAmd(Of AmdGet)(services, ServicesDisplays)(services, displays)) OrElse displays = IntPtr.Zero Then Return Nothing
                Dim count = CInt(FindAmd(Of AmdSize)(displays, ListSize)(displays))
                For index = 0 To count - 1
                    Dim state = ReadFreeSync(services, displays, CUInt(index))
                    If state.HasValue AndAlso (Not best.HasValue OrElse state.Value > best.Value) Then best = state
                Next
            Finally
                Release(displays)
                Release(services)
            End Try
            Return best
        End Function

        Private Function ReadFreeSync(services As IntPtr, displays As IntPtr, index As UInteger) As SyncState?
            Dim display, freeSync As IntPtr
            Try
                If Not IsSuccess(FindAmd(Of AmdGetItem)(displays, ListItem)(displays, index, display)) OrElse display = IntPtr.Zero Then Return Nothing
                If Not IsSuccess(FindAmd(Of AmdGetFor)(services, ServicesFreeSync)(services, display, freeSync)) OrElse freeSync = IntPtr.Zero Then Return Nothing
                Dim isSupported, isEnabled As Byte
                If Not IsSuccess(FindAmd(Of AmdAsk)(freeSync, FreeSyncSupported)(freeSync, isSupported)) Then Return Nothing
                If isSupported = 0 Then Return SyncState.Unsupported
                If Not IsSuccess(FindAmd(Of AmdAsk)(freeSync, FreeSyncEnabled)(freeSync, isEnabled)) Then Return Nothing
                Return If(isEnabled = 0, SyncState.Off, SyncState.Ready)
            Finally
                Release(freeSync)
                Release(display)
            End Try
        End Function

        ' OK, already enabled and already initialized.
        Private Function IsSuccess(result As Integer) As Boolean
            Return result >= 0 AndAlso result <= 2
        End Function

        ' Every object begins with the address of its function table.
        Private Function FindAmd(Of T)(source As IntPtr, index As Integer) As T
            Return Marshal.GetDelegateForFunctionPointer(Of T)(Marshal.ReadIntPtr(Marshal.ReadIntPtr(source), index * IntPtr.Size))
        End Function

        Private Sub Release(source As IntPtr)
            If source <> IntPtr.Zero Then FindAmd(Of AmdRelease)(source, ObjectRelease)(source)
        End Sub
    End Module
End Namespace
