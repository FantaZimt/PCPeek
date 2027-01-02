Namespace Models
    Public Enum NoticeLevel
        ''' <summary>Nothing is broken, but something could be better.</summary>
        Tip
        Caution
        Bad
    End Enum

    ''' <summary>Box at the top of a detail page: what is wrong, where, and why it matters.</summary>
    Public NotInheritable Class PageNotice
        Public Property Level As NoticeLevel
        ''' <summary>Where and what, for example "WD Blue SN570: Caution".</summary>
        Public Property Title As String = ""
        ''' <summary>The values that stand out, each with an explanation that may be empty.</summary>
        Public Property Reasons As New List(Of (Text As String, Hint As String))()
        ''' <summary>What to do about it.</summary>
        Public Property Advice As String = ""
        ''' <summary>Leads to the SMART values of this drive. Empty for everything else.</summary>
        Public Property DriveId As String = ""
    End Class
End Namespace
