Imports System.Runtime.InteropServices
Imports System.Windows.Interop

Namespace Views
    ''' <summary>The symbol next to the clock. WPF has none of its own, so this talks to Windows directly.</summary>
    Public NotInheritable Class TrayIcon
        Implements IDisposable

        Private Const CallbackMessage As Integer = &H8001
        Private Const LeftButtonUp As Integer = &H202
        Private Const RightButtonUp As Integer = &H205
        Private Const AddIcon As UInteger = 0
        Private Const ModifyIcon As UInteger = 1
        Private Const DeleteIcon As UInteger = 2
        Private Const HasMessage As UInteger = 1
        Private Const HasIcon As UInteger = 2
        Private Const HasTip As UInteger = 4
        Private Const AllowMessage As UInteger = 1
        Private Const LongestTip As Integer = 127

        <StructLayout(LayoutKind.Sequential, CharSet:=CharSet.Unicode)>
        Private Structure IconData
            Public Size As Integer
            Public Window As IntPtr
            Public Id As UInteger
            Public Flags As UInteger
            Public Message As UInteger
            Public Icon As IntPtr
            <MarshalAs(UnmanagedType.ByValTStr, SizeConst:=128)> Public Tip As String
            Public State As UInteger
            Public StateMask As UInteger
            <MarshalAs(UnmanagedType.ByValTStr, SizeConst:=256)> Public Info As String
            Public Version As UInteger
            <MarshalAs(UnmanagedType.ByValTStr, SizeConst:=64)> Public InfoTitle As String
            Public InfoFlags As UInteger
            Public Identifier As Guid
            Public BalloonIcon As IntPtr
        End Structure

        <DllImport("shell32.dll", CharSet:=CharSet.Unicode, EntryPoint:="Shell_NotifyIconW")>
        Private Shared Function NotifyIcon(action As UInteger, ByRef data As IconData) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function
        <DllImport("shell32.dll", CharSet:=CharSet.Unicode, EntryPoint:="ExtractIconExW")>
        Private Shared Function ExtractIcon(file As String, index As Integer, ByRef large As IntPtr, ByRef small As IntPtr, count As UInteger) As UInteger
        End Function
        <DllImport("user32.dll")>
        Private Shared Function DestroyIcon(icon As IntPtr) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function
        <DllImport("user32.dll", CharSet:=CharSet.Unicode, EntryPoint:="RegisterWindowMessageW")>
        Private Shared Function RegisterWindowMessage(name As String) As UInteger
        End Function
        <DllImport("user32.dll")>
        Private Shared Function ChangeWindowMessageFilterEx(window As IntPtr, message As UInteger, action As UInteger, result As IntPtr) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function
        <DllImport("user32.dll")>
        Private Shared Function SetForegroundWindow(window As IntPtr) As <MarshalAs(UnmanagedType.Bool)> Boolean
        End Function

        Private ReadOnly _window As IntPtr
        Private ReadOnly _taskbarCreated As UInteger
        Private ReadOnly _large As IntPtr
        Private ReadOnly _small As IntPtr
        Private _tip As String = "PCPeek"
        Private _isShown As Boolean

        Public Event Clicked As EventHandler
        Public Event MenuRequested As EventHandler

        Public Sub New(window As IntPtr)
            _window = window
            _taskbarCreated = RegisterWindowMessage("TaskbarCreated")
            ' This app runs as administrator, the taskbar does not. Without this, Windows blocks its messages.
            ChangeWindowMessageFilterEx(window, _taskbarCreated, AllowMessage, IntPtr.Zero)
            ChangeWindowMessageFilterEx(window, CUInt(CallbackMessage), AllowMessage, IntPtr.Zero)
            ExtractIcon(Environment.ProcessPath, 0, _large, _small, 1)
            HwndSource.FromHwnd(window).AddHook(AddressOf HandleMessage)
            Send(AddIcon)
        End Sub

        ''' <summary>Text shown when the mouse rests on the symbol.</summary>
        Public Sub SetTip(text As String)
            If text.Length > LongestTip Then text = text.Substring(0, LongestTip)
            ' Right after sign-in the taskbar may not be ready, so adding is tried again until it works.
            If _isShown AndAlso text = _tip Then Return
            _tip = text
            Send(If(_isShown, ModifyIcon, AddIcon))
        End Sub

        ''' <summary>Opens a menu at the mouse. It has to be in front, otherwise it would not close when clicking elsewhere.</summary>
        Public Shared Sub OpenMenu(menu As ContextMenu)
            menu.Placement = Primitives.PlacementMode.MousePoint
            menu.IsOpen = True
            Dim source = TryCast(PresentationSource.FromVisual(menu), HwndSource)
            If source IsNot Nothing Then SetForegroundWindow(source.Handle)
            menu.Focus()
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            If _isShown Then Send(DeleteIcon)
            If _large <> IntPtr.Zero Then DestroyIcon(_large)
            If _small <> IntPtr.Zero Then DestroyIcon(_small)
        End Sub

        Private Sub Send(action As UInteger)
            Dim data As New IconData() With {
                .Size = Marshal.SizeOf(Of IconData)(), .Window = _window, .Id = 1, .Flags = HasMessage Or HasIcon Or HasTip,
                .Message = CUInt(CallbackMessage), .Icon = If(_small <> IntPtr.Zero, _small, _large), .Tip = _tip, .Info = "", .InfoTitle = ""
            }
            _isShown = NotifyIcon(action, data) AndAlso action <> DeleteIcon
        End Sub

        Private Function HandleMessage(window As IntPtr, message As Integer, wParam As IntPtr, lParam As IntPtr, ByRef handled As Boolean) As IntPtr
            If message = CallbackMessage Then
                handled = True
                Select Case CInt(lParam.ToInt64() And &HFFFF)
                    Case LeftButtonUp : RaiseEvent Clicked(Me, EventArgs.Empty)
                    Case RightButtonUp : RaiseEvent MenuRequested(Me, EventArgs.Empty)
                End Select
            ElseIf _taskbarCreated <> 0 AndAlso message = CInt(_taskbarCreated) Then
                ' The taskbar was restarted and has forgotten all symbols.
                Send(AddIcon)
            End If
            Return IntPtr.Zero
        End Function
    End Class
End Namespace
