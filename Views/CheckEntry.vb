Namespace Views
    ''' <summary>An entry of a list that looks like a menu entry, but several can be chosen, and a second click takes the choice back.</summary>
    Public NotInheritable Class CheckEntry
        Inherits RadioButton

        Public Sub New()
            ' Entries with the same group would switch each other off.
            GroupName = Guid.NewGuid().ToString()
        End Sub

        Protected Overrides Sub OnToggle()
            IsChecked = Not IsChecked.GetValueOrDefault()
        End Sub
    End Class
End Namespace
