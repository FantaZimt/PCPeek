Imports System.Runtime.InteropServices
Imports Microsoft.Win32.SafeHandles

Namespace Services
    ''' <summary>The few Windows functions WPF has no equivalent for: overlay windows, monitors, hotkeys, warning sound.</summary>
    Public Module NativeMethods
        Public Const HotkeyMessage As Integer = &H312

        Private Const ExtendedStyle As Integer = -20
        Private Const StyleTransparent As Long = &H20
        Private Const StyleToolWindow As Long = &H80
        Private Const StyleNoActivate As Long = &H8000000
        Private Const NoSize As UInteger = &H1
        Private Const NoMove As UInteger = &H2
        Private Const NoActivate As UInteger = &H10
        Private Const NoRepeat As UInteger = &H4000
        Private Const CopyPixels As UInteger = &HCC0020UI
        Private Const WarningSound As UInteger = &H30
        Private ReadOnly TopMost As New IntPtr(-1)
        ' The smallest right there is: name and state of a program, nothing of its contents.
        Private Const ProcessQueryLimited As UInteger = &H1000
        Private Const StillActive As UInteger = 259
        Private Const AccessDenied As Integer = 5

        <DllImport("kernel32.dll", SetLastError:=True)>
        Private Function OpenProcess(access As UInteger, inherits_ As Boolean, processId As Integer) As IntPtr
        End Function

        <DllImport("kernel32.dll")>
        Private Function CloseHandle(handle As IntPtr) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("kernel32.dll")>
        Private Function GetExitCodeProcess(process As IntPtr, ByRef exitCode As UInteger) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("kernel32.dll", CharSet:=CharSet.Unicode, EntryPoint:="QueryFullProcessImageNameW")>
        Private Function QueryProcessPath(process As IntPtr, flags As UInteger, path As Text.StringBuilder, ByRef length As Integer) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <StructLayout(LayoutKind.Sequential)>
        Public Structure ScreenRect
            Public Left As Integer
            Public Top As Integer
            Public Right As Integer
            Public Bottom As Integer
        End Structure

        <StructLayout(LayoutKind.Sequential)>
        Private Structure ScreenPoint
            Public X As Integer
            Public Y As Integer
        End Structure

        <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
        Private Structure MonitorDetails
            Public Size As Integer
            Public Area As ScreenRect
            Public WorkArea As ScreenRect
            Public Flags As UInteger
            <MarshalAs(UnmanagedType.ByValTStr, SizeConst:=32)>
            Public Name As String
        End Structure

        Private Const NearestMonitor As UInteger = 2

        <DllImport("user32.dll")>
        Private Function MonitorFromPoint(point As ScreenPoint, flags As UInteger) As IntPtr
        End Function

        <DllImport("user32.dll")>
        Private Function MonitorFromWindow(window As IntPtr, flags As UInteger) As IntPtr
        End Function

        <DllImport("user32.dll", CharSet:=CharSet.Unicode, EntryPoint:="GetMonitorInfoW")>
        Private Function GetMonitorDetails(monitor As IntPtr, ByRef details As MonitorDetails) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <StructLayout(LayoutKind.Sequential)>
        Private Structure DeviceNumber
            Public DeviceType As Integer
            Public Number As Integer
            Public Partition As Integer
        End Structure

        Private Delegate Function MonitorCallback(monitor As IntPtr, deviceContext As IntPtr, ByRef area As ScreenRect, data As IntPtr) As Boolean

        <DllImport("kernel32.dll", CharSet:=CharSet.Unicode, EntryPoint:="CreateFileW", SetLastError:=True)>
        Private Function CreateFile(name As String, access As UInteger, share As UInteger, security As IntPtr, creation As UInteger, flags As UInteger, template As IntPtr) As SafeFileHandle
        End Function

        <DllImport("kernel32.dll", EntryPoint:="DeviceIoControl", SetLastError:=True)>
        Private Function ReadDeviceNumber(device As SafeFileHandle, code As UInteger, input As IntPtr, inputSize As UInteger,
                                          ByRef output As DeviceNumber, outputSize As UInteger, ByRef returned As UInteger, overlapped As IntPtr) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("kernel32.dll", EntryPoint:="DeviceIoControl", SetLastError:=True)>
        Private Function ReadDeviceBytes(device As SafeFileHandle, code As UInteger, input As IntPtr, inputSize As UInteger,
                                         output As Byte(), outputSize As UInteger, ByRef returned As UInteger, overlapped As IntPtr) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("user32.dll", EntryPoint:="GetWindowLongPtrW")>
        Private Function GetWindowLongPtr(window As IntPtr, index As Integer) As IntPtr
        End Function

        <DllImport("user32.dll", EntryPoint:="SetWindowLongPtrW")>
        Private Function SetWindowLongPtr(window As IntPtr, index As Integer, value As IntPtr) As IntPtr
        End Function

        <DllImport("user32.dll")>
        Private Function SetWindowPos(window As IntPtr, insertAfter As IntPtr, x As Integer, y As Integer, width As Integer, height As Integer, flags As UInteger) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("user32.dll")>
        Private Function GetDC(window As IntPtr) As IntPtr
        End Function

        <DllImport("user32.dll")>
        Private Function ReleaseDC(window As IntPtr, deviceContext As IntPtr) As Integer
        End Function

        <DllImport("gdi32.dll")>
        Private Function CreateCompatibleDC(deviceContext As IntPtr) As IntPtr
        End Function

        <DllImport("gdi32.dll")>
        Private Function DeleteDC(deviceContext As IntPtr) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("gdi32.dll")>
        Private Function CreateCompatibleBitmap(deviceContext As IntPtr, width As Integer, height As Integer) As IntPtr
        End Function

        <DllImport("gdi32.dll")>
        Private Function SelectObject(deviceContext As IntPtr, item As IntPtr) As IntPtr
        End Function

        <DllImport("gdi32.dll")>
        Private Function DeleteObject(item As IntPtr) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("gdi32.dll")>
        Private Function BitBlt(target As IntPtr, x As Integer, y As Integer, width As Integer, height As Integer, source As IntPtr, sourceX As Integer, sourceY As Integer, operation As UInteger) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("user32.dll")>
        Private Function GetWindowRect(window As IntPtr, ByRef area As ScreenRect) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("user32.dll")>
        Private Function EnumDisplayMonitors(deviceContext As IntPtr, clip As IntPtr, callback As MonitorCallback, data As IntPtr) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("user32.dll", EntryPoint:="RegisterHotKey")>
        Private Function RegisterHotKeyNative(window As IntPtr, id As Integer, modifiers As UInteger, key As UInteger) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("user32.dll", EntryPoint:="UnregisterHotKey")>
        Private Function UnregisterHotKeyNative(window As IntPtr, id As Integer) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        <DllImport("user32.dll")>
        Private Function GetForegroundWindow() As IntPtr
        End Function

        <DllImport("user32.dll")>
        Private Function GetWindowThreadProcessId(window As IntPtr, ByRef processId As UInteger) As UInteger
        End Function

        <DllImport("user32.dll", CharSet:=CharSet.Unicode, EntryPoint:="GetClassNameW")>
        Private Function GetClassName(window As IntPtr, name As Text.StringBuilder, capacity As Integer) As Integer
        End Function

        <DllImport("user32.dll")>
        Private Function MessageBeep(sound As UInteger) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        ''' <summary>Keeps a window out of Alt+Tab, never lets it take the focus and optionally lets every click pass through.</summary>
        Public Sub MakeOverlay(window As IntPtr, clickThrough As Boolean)
            Dim style = GetWindowLongPtr(window, ExtendedStyle).ToInt64() Or StyleToolWindow Or StyleNoActivate
            style = If(clickThrough, style Or StyleTransparent, style And Not StyleTransparent)
            SetWindowLongPtr(window, ExtendedStyle, New IntPtr(style))
        End Sub

        Public Sub MoveOverlay(window As IntPtr, x As Integer, y As Integer)
            SetWindowPos(window, TopMost, x, y, 0, 0, NoSize Or NoActivate)
        End Sub

        ''' <summary>Games put themselves in front when they start, so overlays have to renew their place now and then.</summary>
        Public Sub BringToFront(window As IntPtr)
            SetWindowPos(window, TopMost, 0, 0, 0, 0, NoSize Or NoMove Or NoActivate)
        End Sub

        Public Function GetArea(window As IntPtr) As ScreenRect
            Dim area As ScreenRect
            GetWindowRect(window, area)
            Return area
        End Function

        ''' <summary>All monitors, the primary one first.</summary>
        Public Function GetMonitors() As List(Of ScreenRect)
            Dim areas As New List(Of ScreenRect)()
            Dim collect As MonitorCallback =
                Function(monitor As IntPtr, deviceContext As IntPtr, ByRef area As ScreenRect, data As IntPtr)
                    areas.Add(area)
                    Return True
                End Function
            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, collect, IntPtr.Zero)
            GC.KeepAlive(collect)
            ' The primary monitor always starts at 0, 0.
            Return areas.OrderBy(Function(area) If(area.Left = 0 AndAlso area.Top = 0, 0, 1)).ThenBy(Function(area) area.Left).ToList()
        End Function

        ''' <summary>For example "\\.\DISPLAY1", in the same order as GetMonitors.</summary>
        Public Function GetMonitorNames() As List(Of String)
            Return GetMonitors().Select(
                Function(area) GetMonitorName(MonitorFromPoint(New ScreenPoint() With {.X = area.Left, .Y = area.Top}, NearestMonitor))).ToList()
        End Function

        ''' <summary>The monitor with the window in front; "" if there is none.</summary>
        Public Function GetForegroundMonitorName() As String
            Dim window = GetForegroundWindow()
            Return If(window = IntPtr.Zero, "", GetMonitorName(MonitorFromWindow(window, NearestMonitor)))
        End Function

        Private Function GetMonitorName(monitor As IntPtr) As String
            Dim details As New MonitorDetails() With {.Size = Marshal.SizeOf(Of MonitorDetails)()}
            Return If(GetMonitorDetails(monitor, details), details.Name, "")
        End Function

        ''' <summary>The area that holds all monitors. Left and top can be negative.</summary>
        Public Function GetDesktop() As ScreenRect
            Dim monitors = GetMonitors()
            Return New ScreenRect() With {
                .Left = monitors.Min(Function(area) area.Left), .Top = monitors.Min(Function(area) area.Top),
                .Right = monitors.Max(Function(area) area.Right), .Bottom = monitors.Max(Function(area) area.Bottom)}
        End Function

        ''' <summary>A picture of this part of the screen, as it looks right now.</summary>
        Public Function CopyScreen(area As ScreenRect) As Imaging.BitmapSource
            Dim width = area.Right - area.Left
            Dim height = area.Bottom - area.Top
            Dim screen = GetDC(IntPtr.Zero)
            Dim memory = CreateCompatibleDC(screen)
            Dim bitmap = CreateCompatibleBitmap(screen, width, height)
            Dim before = SelectObject(memory, bitmap)
            Try
                BitBlt(memory, 0, 0, width, height, screen, area.Left, area.Top, CopyPixels)
                SelectObject(memory, before)
                Dim picture = Interop.Imaging.CreateBitmapSourceFromHBitmap(bitmap, IntPtr.Zero, Int32Rect.Empty, Imaging.BitmapSizeOptions.FromEmptyOptions())
                picture.Freeze()
                Return picture
            Finally
                DeleteObject(bitmap)
                DeleteDC(memory)
                ReleaseDC(IntPtr.Zero, screen)
            End Try
        End Function

        ''' <summary>The program the user is working or playing in right now.</summary>
        Public Function GetForegroundProcessId() As Integer
            Dim processId As UInteger
            GetWindowThreadProcessId(GetForegroundWindow(), processId)
            Return CInt(processId)
        End Function

        ''' <summary>Path of a running program; "" if Windows does not tell it.</summary>
        Public Function GetProcessPath(processId As Integer) As String
            Dim process = OpenProcess(ProcessQueryLimited, False, processId)
            If process = IntPtr.Zero Then Return ""
            Try
                Dim path As New Text.StringBuilder(1024)
                Dim length = path.Capacity
                Return If(QueryProcessPath(process, 0, path, length), path.ToString(), "")
            Finally
                CloseHandle(process)
            End Try
        End Function

        Public Function IsProcessRunning(processId As Integer) As Boolean
            Dim process = OpenProcess(ProcessQueryLimited, False, processId)
            ' A program that may not be asked is running all the same.
            If process = IntPtr.Zero Then Return Marshal.GetLastWin32Error() = AccessDenied
            Try
                Dim exitCode As UInteger
                Return Not GetExitCodeProcess(process, exitCode) OrElse exitCode = StillActive
            Finally
                CloseHandle(process)
            End Try
        End Function

        ''' <summary>True if the window in front fills a whole monitor, as games do in fullscreen and borderless mode.</summary>
        Public Function IsForegroundFullscreen() As Boolean
            Dim window = GetForegroundWindow()
            If window = IntPtr.Zero Then Return False
            ' The desktop itself also fills the monitor.
            Dim name As New Text.StringBuilder(64)
            GetClassName(window, name, name.Capacity)
            If name.ToString() = "Progman" OrElse name.ToString() = "WorkerW" Then Return False
            Dim area = GetArea(window)
            Return GetMonitors().Any(Function(monitor) area.Left <= monitor.Left AndAlso area.Top <= monitor.Top AndAlso
                                                       area.Right >= monitor.Right AndAlso area.Bottom >= monitor.Bottom)
        End Function

        ''' <summary>Returns False if another program already uses this combination.</summary>
        Public Function RegisterHotkey(window As IntPtr, id As Integer, modifiers As UInteger, key As UInteger) As Boolean
            Return RegisterHotKeyNative(window, id, modifiers Or NoRepeat, key)
        End Function

        Public Sub UnregisterHotkey(window As IntPtr, id As Integer)
            UnregisterHotKeyNative(window, id)
        End Sub

        ''' <summary>Number of the physical disk behind a drive letter; Nothing if there is none, as with cloud drives.</summary>
        Public Function GetDiskNumber(letter As String) As Integer?
            Const StorageGetDeviceNumber As UInteger = &H2D1080
            Const Disk As Integer = 7
            Using volume = OpenVolume(letter)
                If volume.IsInvalid Then Return Nothing
                Dim result As DeviceNumber
                Dim returned As UInteger
                If ReadDeviceNumber(volume, StorageGetDeviceNumber, IntPtr.Zero, 0, result, CUInt(Marshal.SizeOf(Of DeviceNumber)()), returned, IntPtr.Zero) AndAlso
                   result.DeviceType = Disk AndAlso result.Number >= 0 Then Return result.Number
                Return Nothing
            End Using
        End Function

        ''' <summary>True for volumes that lie on real disks, including those spread over several.</summary>
        Public Function IsOnDisk(letter As String) As Boolean
            Const VolumeGetDiskExtents As UInteger = &H560000
            Const MoreData As Integer = 234
            ' Position of the length of the first piece of disk in the answer.
            Const LengthOffset As Integer = 24
            Using volume = OpenVolume(letter)
                If volume.IsInvalid Then Return False
                Dim output(255) As Byte
                Dim returned As UInteger
                If Not ReadDeviceBytes(volume, VolumeGetDiskExtents, IntPtr.Zero, 0, output, CUInt(output.Length), returned, IntPtr.Zero) AndAlso
                   Marshal.GetLastWin32Error() <> MoreData Then Return False
                ' Google Drive also names a piece of disk, but one with the length 0.
                Return BitConverter.ToInt32(output, 0) > 0 AndAlso BitConverter.ToInt64(output, LengthOffset) > 0
            End Using
        End Function

        ' Access 0 is enough to ask for properties and reads no data.
        Private Function OpenVolume(letter As String) As SafeFileHandle
            Const ShareReadWrite As UInteger = 3
            Const OpenExisting As UInteger = 3
            Return CreateFile("\\.\" & letter, 0, ShareReadWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero)
        End Function

        Public Sub PlayWarningSound()
            MessageBeep(WarningSound)
        End Sub
    End Module
End Namespace
