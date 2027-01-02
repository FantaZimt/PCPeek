Imports System.Runtime.InteropServices

Namespace Services
    ''' <summary>
    ''' LibreHardwareMonitor often waits for one millisecond, for example once per processor core. Windows normally turns
    ''' each of them into about 15. As long as this object lives they are really short. Only for the start: it costs some energy.
    ''' </summary>
    Public NotInheritable Class ShortPauses
        Implements IDisposable

        Private Const Milliseconds As UInteger = 1
        Private _isEnded As Boolean

        <DllImport("winmm.dll", EntryPoint:="timeBeginPeriod")>
        Private Shared Function BeginPeriod(milliseconds As UInteger) As UInteger
        End Function

        <DllImport("winmm.dll", EntryPoint:="timeEndPeriod")>
        Private Shared Function EndPeriod(milliseconds As UInteger) As UInteger
        End Function

        Public Sub New()
            BeginPeriod(Milliseconds)
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            If _isEnded Then Return
            _isEnded = True
            EndPeriod(Milliseconds)
        End Sub
    End Class
End Namespace
