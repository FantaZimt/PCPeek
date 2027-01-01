Namespace Services
    ''' <summary>
    ''' Counts all frames of one game from start to end. Only how often each duration occurred is kept,
    ''' so the memory needed stays the same no matter how long somebody plays.
    ''' </summary>
    Public NotInheritable Class FrameRecord
        Private Const SlotMilliseconds As Double = 0.05
        ' Half a second. Everything longer, such as a loading screen, goes into the last slot.
        Private Const SlotCount As Integer = 10000
        Private Const FewestFrames As Long = 100

        Private ReadOnly _gate As New Object()
        Private ReadOnly _surfaces As New Dictionary(Of String, Surface)()

        Public Sub New(processId As Integer)
            Me.ProcessId = processId
        End Sub

        Public ReadOnly Property ProcessId As Integer
        ''' <summary>True while the game is in the background, where many games slow down on purpose.</summary>
        Public Property IsPaused As Boolean

        Public Sub Add(chain As String, milliseconds As Double)
            If IsPaused Then Return
            SyncLock _gate
                Dim target As Surface = Nothing
                If Not _surfaces.TryGetValue(chain, target) Then
                    target = New Surface()
                    _surfaces.Add(chain, target)
                End If
                target.Frames += 1
                target.Milliseconds += milliseconds
                target.Slots(CInt(Math.Min(SlotCount - 1, Math.Floor(milliseconds / SlotMilliseconds)))) += 1
            End SyncLock
        End Sub

        ''' <summary>Nothing if there were too few frames.</summary>
        Public Function GetAverageFps() As Single?
            SyncLock _gate
                Dim game = FindGame()
                If game Is Nothing Then Return Nothing
                Return CSng(1000 * game.Frames / game.Milliseconds)
            End SyncLock
        End Function

        ''' <summary>FPS that 99 % of all frames reach, the same definition as in the HUD.</summary>
        Public Function GetLowFps() As Single?
            SyncLock _gate
                Dim game = FindGame()
                If game Is Nothing Then Return Nothing
                Dim wanted = Math.Ceiling(game.Frames * 0.99)
                Dim seen = 0L
                For index = 0 To SlotCount - 1
                    seen += game.Slots(index)
                    If seen >= wanted Then Return CSng(1000 / ((index + 0.5) * SlotMilliseconds))
                Next
                Return Nothing
            End SyncLock
        End Function

        ' A game can draw several surfaces. The busiest one is the picture itself.
        Private Function FindGame() As Surface
            Return _surfaces.Values.Where(Function(entry) entry.Frames >= FewestFrames).OrderByDescending(Function(entry) entry.Frames).FirstOrDefault()
        End Function

        Private NotInheritable Class Surface
            Public Property Frames As Long
            Public Property Milliseconds As Double
            Public ReadOnly Property Slots As Integer() = New Integer(SlotCount - 1) {}
        End Class
    End Class
End Namespace
