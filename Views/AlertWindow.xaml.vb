Imports System.Windows.Interop
Imports PCPeek.Models
Imports PCPeek.Services

Namespace Views
    ''' <summary>Warnings in the corner of the main monitor, one card each. They disappear by themselves and never take the focus.</summary>
    Class AlertWindow
        Private Const ScreenMargin As Integer = 12
        Private Const MostCards As Integer = 3

        Public Sub New()
            InitializeComponent()
        End Sub

        Public Sub ShowMessages(messages As IEnumerable(Of AlertMessage))
            For Each message In messages
                Dim card As New AlertCard(message)
                AddHandler card.Closed, Sub() RemoveCard(card)
                Cards.Children.Add(card)
                card.Start()
            Next
            While Cards.Children.Count > MostCards
                RemoveCard(DirectCast(Cards.Children(0), AlertCard))
            End While
            Show()
            UpdatePosition()
        End Sub

        Private Sub RemoveCard(card As AlertCard)
            card.Cancel()
            Cards.Children.Remove(card)
            If Cards.Children.Count = 0 Then Hide()
        End Sub

        Protected Overrides Sub OnSourceInitialized(e As EventArgs)
            MyBase.OnSourceInitialized(e)
            NativeMethods.MakeOverlay(New WindowInteropHelper(Me).Handle, True)
        End Sub

        Protected Overrides Sub OnRenderSizeChanged(sizeInfo As SizeChangedInfo)
            MyBase.OnRenderSizeChanged(sizeInfo)
            UpdatePosition()
        End Sub

        Private Sub UpdatePosition()
            Dim handle = New WindowInteropHelper(Me).Handle
            Dim monitors = NativeMethods.GetMonitors()
            If handle = IntPtr.Zero OrElse monitors.Count = 0 Then Return
            Dim dpi = VisualTreeHelper.GetDpi(Me)
            Dim place = HudLayout.Place("BottomRight", monitors(0).Left, monitors(0).Top, monitors(0).Right, monitors(0).Bottom - 40,
                                        CInt(ActualWidth * dpi.DpiScaleX), CInt(ActualHeight * dpi.DpiScaleY), ScreenMargin)
            NativeMethods.MoveOverlay(handle, place.X, place.Y)
        End Sub
    End Class
End Namespace
