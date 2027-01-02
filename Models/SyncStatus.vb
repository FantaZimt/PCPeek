Namespace Models
    ''' <summary>Whether the monitor follows the frame rate of the game. The order goes from least to most.</summary>
    Public Enum SyncState
        Unsupported
        Off
        ''' <summary>Switched on. With NVIDIA this also means: not in use at this moment.</summary>
        Ready
        Active
    End Enum

    ''' <summary>G-SYNC or FreeSync at one moment.</summary>
    Public NotInheritable Class SyncStatus
        ''' <summary>FreeSync by AMD. Its driver does not tell whether it is in use, so it never gets further than Ready.</summary>
        Public Property IsFreeSync As Boolean
        ''' <summary>The monitor with the window in front; with AMD the best of all monitors. Nothing if another graphics card drives it.</summary>
        Public Property Front As SyncState?
        ''' <summary>The program in front at that moment.</summary>
        Public Property ProcessId As Integer
        ''' <summary>In the order of Windows, the primary monitor first. With AMD only one entry for all.</summary>
        Public Property Monitors As IReadOnlyList(Of SyncState?) = Array.Empty(Of SyncState?)()

        Public ReadOnly Property Name As String
            Get
                Return If(IsFreeSync, "FreeSync", "G-SYNC")
            End Get
        End Property
    End Class
End Namespace
