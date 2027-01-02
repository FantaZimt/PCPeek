Imports System.Windows.Input

Namespace Views
    ''' <summary>A question or a message in the look of the app, instead of the plain box of Windows.</summary>
    Class AskWindow
        Private _answer As Integer = -1

        Private Sub New(title As String, text As String, choices As String())
            InitializeComponent()
            Heading.Text = title
            Message.Text = text
            For index = 0 To choices.Length - 1
                Me.Choices.Children.Add(CreateButton(choices(index), index, choices.Length))
            Next
        End Sub

        ''' <summary>
        ''' Waits for a click. The first choice is the suggested one, the last one only closes the window.
        ''' Returns the number of the choice, or -1 if nothing was chosen.
        ''' </summary>
        Public Shared Function Ask(owner As Window, title As String, text As String, ParamArray choices As String()) As Integer
            Dim window As New AskWindow(title, text, choices)
            If owner.IsVisible Then
                window.Owner = owner
            Else
                window.WindowStartupLocation = WindowStartupLocation.CenterScreen
            End If
            window.ShowDialog()
            Return window._answer
        End Function

        Private Function CreateButton(text As String, index As Integer, count As Integer) As Button
            Dim button As New Button() With {
                .Content = text, .Style = DirectCast(FindResource(If(index = 0, "AccentButton", "ActionButton")), Style),
                .Margin = New Thickness(If(index = 0, 0, 10), 0, 0, 0), .IsDefault = index = 0, .IsCancel = index = count - 1}
            AddHandler button.Click,
                Sub()
                    If index < count - 1 Then _answer = index
                    Close()
                End Sub
            Return button
        End Function

        Private Sub Card_MouseLeftButtonDown(sender As Object, e As MouseButtonEventArgs)
            DragMove()
        End Sub
    End Class
End Namespace
