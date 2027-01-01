Namespace Models
    ''' <summary>What a warning on the screen says.</summary>
    Public NotInheritable Class AlertMessage
        Public Property Title As String = ""
        ''' <summary>True for good news, such as a finished game report. Then the card is not red.</summary>
        Public Property IsInformation As Boolean
        ''' <summary>Second line, for example "above the limit of 85 °C".</summary>
        Public Property Detail As String = ""
        ''' <summary>The value at the moment of the warning.</summary>
        Public Property Value As String = ""
    End Class
End Namespace
