Namespace Services
    ''' <summary>How much of the extras of the special themes is shown. Saved by name in the settings.</summary>
    Public Module ThemeEffects
        Public Const Off As String = "Off"
        ''' <summary>Everything is there, but nothing moves.</summary>
        Public Const Still As String = "Still"
        Public Const Motion As String = "Motion"

        Public ReadOnly All As String() = {Motion, Still, Off}
    End Module
End Namespace
