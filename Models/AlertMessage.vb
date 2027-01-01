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
        ''' <summary>Symbol of a card with good news, from the font Segoe MDL2 Assets. The standard is a gamepad.</summary>
        Public Property Symbol As String = ChrW(&HE7FC)
    End Class
End Namespace
