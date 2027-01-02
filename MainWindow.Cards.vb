Imports System.Windows.Input
Imports System.Windows.Media.Animation
Imports System.Windows.Threading
Imports PCPeek.Models
Imports PCPeek.Services

' Changing the order of the cards on the left of the sensor page with the mouse.
' A device moves together with its groups, a group moves only within its device.
Partial Class MainWindow
    ''' <summary>Near the edge of the list it scrolls along while dragging.</summary>
    Private Const CardScrollZone As Double = 34
    Private Const CardScrollStep As Double = 7
    Private Shared ReadOnly CardShiftTime As New Duration(TimeSpan.FromMilliseconds(130))

    ''' <summary>What moves as one piece: a group, or a device and the groups below it.</summary>
    Private Class CardBlock
        Public Property Heading As HeadingRow
        Public Property Tiles As New List(Of FrameworkElement)()
        Public Property Top As Double
        Public Property Height As Double
        Public Property Shift As Double
    End Class

    Private WithEvents CardScrollTimer As New DispatcherTimer(DispatcherPriority.Input) With {.Interval = TimeSpan.FromMilliseconds(16)}
    ''' <summary>The card under the pressed mouse button. Dragging starts only after a small movement, so clicks stay clicks.</summary>
    Private _pressedCard As HeadingRow
    Private _pressedAt As Double
    ''' <summary>Empty while nothing is dragged.</summary>
    Private _cardBlocks As New List(Of CardBlock)()
    Private _cardFrom As Integer
    Private _cardTarget As Integer
    Private _cardMouse As Double
    Private _cardGrip As Double
    ''' <summary>Where the dragged card is now, and the range it may move in.</summary>
    Private _cardTop As Double
    Private _cardHighest As Double
    Private _cardLowest As Double

    Private ReadOnly Property IsDraggingCard As Boolean
        Get
            Return _cardBlocks.Count > 0
        End Get
    End Property

    Private Sub GroupList_MouseDown(sender As Object, e As MouseButtonEventArgs)
        _pressedCard = TryCast(TryCast(e.OriginalSource, FrameworkElement)?.DataContext, HeadingRow)
        _pressedAt = e.GetPosition(GroupList).Y
    End Sub

    Private Sub GroupList_MouseMove(sender As Object, e As MouseEventArgs)
        Dim y = e.GetPosition(GroupList).Y
        If IsDraggingCard Then
            DragCard(y)
            Return
        End If
        If _pressedCard Is Nothing Then Return
        If e.LeftButton <> MouseButtonState.Pressed Then
            _pressedCard = Nothing
        ElseIf Math.Abs(y - _pressedAt) >= SystemParameters.MinimumVerticalDragDistance Then
            Dim card = _pressedCard
            _pressedCard = Nothing
            ' The button under the mouse loses it here, so letting go is no click anymore.
            If Not StartCardDrag(card, _pressedAt) Then Return
            If GroupList.CaptureMouse() Then DragCard(y) Else EndCardDrag(False)
        End If
    End Sub

    Private Sub GroupList_MouseUp(sender As Object, e As MouseButtonEventArgs)
        _pressedCard = Nothing
        If Not IsDraggingCard Then Return
        e.Handled = True
        EndCardDrag(True)
    End Sub

    Private Sub GroupList_LostMouseCapture(sender As Object, e As MouseEventArgs)
        ' The buttons inside the list report their loss here as well.
        If e.OriginalSource Is GroupList Then EndCardDrag(False)
    End Sub

    ''' <param name="y">Position of the mouse in the visible part of the list.</param>
    ''' <returns>False if there is nothing this card could change places with.</returns>
    Private Function StartCardDrag(card As HeadingRow, y As Double) As Boolean
        Dim blocks = GetCardBlocks(card)
        Dim index = blocks.FindIndex(Function(block) block.Heading Is card)
        If index < 0 OrElse blocks.Count < 2 Then Return False
        _cardBlocks = blocks
        _cardFrom = index
        _cardTarget = index
        _cardHighest = blocks(0).Top
        _cardLowest = blocks.Last().Top + blocks.Last().Height - blocks(index).Height
        _cardGrip = y + GetCardScroller().VerticalOffset - blocks(index).Top
        For Each tile In blocks(index).Tiles
            Panel.SetZIndex(tile, 1)
            ' Lifts the card visibly above the others.
            tile.Effect = New Effects.DropShadowEffect() With {.ShadowDepth = 2, .BlurRadius = 14, .Opacity = 0.6}
        Next
        card.IsDragged = True
        GroupList.Cursor = Cursors.SizeNS
        GroupList.ForceCursor = True
        CardScrollTimer.Start()
        DragCard(y)
        Return True
    End Function

    Private Function GetCardBlocks(card As HeadingRow) As List(Of CardBlock)
        Dim blocks As New List(Of CardBlock)()
        ' The entry for everything always stays at the top.
        If TypeOf card Is AllRow OrElse (TypeOf card Is DeviceRow AndAlso _tree.DeviceName <> "") Then Return blocks
        GroupList.UpdateLayout()
        For Each heading In _groups.OfType(Of HeadingRow)()
            Dim tile = TryCast(GroupList.ItemContainerGenerator.ContainerFromItem(heading), FrameworkElement)
            If tile Is Nothing Then Return New List(Of CardBlock)()
            If heading.GetType() Is card.GetType() Then
                blocks.Add(New CardBlock() With {.Heading = heading, .Top = VisualTreeHelper.GetOffset(tile).Y})
            ElseIf TypeOf card Is KindRow OrElse blocks.Count = 0 Then
                Continue For
            End If
            blocks.Last().Tiles.Add(tile)
            blocks.Last().Height += tile.ActualHeight
        Next
        Return blocks
    End Function

    Private Function GetCardScroller() As ScrollViewer
        Dim child As DependencyObject = GroupList
        While TypeOf child IsNot ScrollViewer
            child = VisualTreeHelper.GetChild(child, 0)
        End While
        Return DirectCast(child, ScrollViewer)
    End Function

    Private Sub DragCard(y As Double)
        _cardMouse = y
        Dim dragged = _cardBlocks(_cardFrom)
        _cardTop = Math.Clamp(y + GetCardScroller().VerticalOffset - _cardGrip, _cardHighest, _cardLowest)
        ' A card makes room as soon as half of it is covered.
        _cardTarget = _cardFrom
        For index = 0 To _cardBlocks.Count - 1
            If index = _cardFrom Then Continue For
            Dim block = _cardBlocks(index)
            Dim middle = block.Top + block.Height / 2
            Dim shift = 0.0
            If index > _cardFrom AndAlso _cardTop + dragged.Height > middle Then
                shift = -dragged.Height
                _cardTarget += 1
            ElseIf index < _cardFrom AndAlso _cardTop < middle Then
                shift = dragged.Height
                _cardTarget -= 1
            End If
            If shift <> block.Shift Then MoveBlock(block, shift)
        Next
        For Each tile In dragged.Tiles
            tile.RenderTransform = New TranslateTransform(0, _cardTop - dragged.Top)
        Next
    End Sub

    Private Shared Sub MoveBlock(block As CardBlock, shift As Double)
        block.Shift = shift
        For Each tile In block.Tiles
            Dim move = TryCast(tile.RenderTransform, TranslateTransform)
            If move Is Nothing OrElse move.IsFrozen Then
                move = New TranslateTransform()
                tile.RenderTransform = move
            End If
            move.BeginAnimation(TranslateTransform.YProperty, New DoubleAnimation(shift, CardShiftTime) With {.EasingFunction = New CubicEase()})
        Next
    End Sub

    Private Sub CardScrollTimer_Tick(sender As Object, e As EventArgs) Handles CardScrollTimer.Tick
        Dim scroller = GetCardScroller()
        Dim before = scroller.VerticalOffset
        ' Stops as soon as the card cannot move any further.
        If _cardMouse < CardScrollZone AndAlso _cardTop > _cardHighest Then scroller.ScrollToVerticalOffset(before - CardScrollStep)
        If _cardMouse > GroupList.ActualHeight - CardScrollZone AndAlso _cardTop < _cardLowest Then scroller.ScrollToVerticalOffset(before + CardScrollStep)
        scroller.UpdateLayout()
        If scroller.VerticalOffset <> before Then DragCard(_cardMouse)
    End Sub

    ''' <param name="keepsOrder">False puts the card back to where it was.</param>
    Private Sub EndCardDrag(keepsOrder As Boolean)
        If Not IsDraggingCard Then Return
        Dim blocks = _cardBlocks
        ' Empty from here on, because releasing the mouse leads back to this place.
        _cardBlocks = New List(Of CardBlock)()
        blocks(_cardFrom).Heading.IsDragged = False
        CardScrollTimer.Stop()
        GroupList.ReleaseMouseCapture()
        GroupList.ClearValue(CursorProperty)
        GroupList.ClearValue(ForceCursorProperty)
        For Each tile In blocks.SelectMany(Function(block) block.Tiles)
            tile.ClearValue(Panel.ZIndexProperty)
            tile.ClearValue(EffectProperty)
            tile.ClearValue(RenderTransformProperty)
        Next
        If keepsOrder AndAlso _cardTarget <> _cardFrom Then
            Dim order = blocks.Select(Function(block) block.Heading).ToList()
            Dim moved = order(_cardFrom)
            order.RemoveAt(_cardFrom)
            order.Insert(_cardTarget, moved)
            _tree.Arrange(order, _sensorsById.Values)
            SaveSoon()
        End If
        ' Also catches up on what has changed in the meantime.
        RebuildTable(False)
    End Sub

    Private Sub ResetCardOrder()
        _settings.SensorOrder = New GroupOrder()
        SaveSoon()
        RebuildTable(False)
    End Sub
End Class
