Namespace Services
    ''' <summary>The order the user has given the cards on the sensor pages. Empty lists mean the standard order.</summary>
    Public Class GroupOrder
        ''' <summary>Ids of the devices. Also holds devices that are not connected right now.</summary>
        Public Property Devices As New List(Of String)()
        ''' <summary>Types of sensors, separately for every device.</summary>
        Public Property Kinds As New Dictionary(Of String, List(Of String))()

        Public Function IsChanged() As Boolean
            Return Devices.Count > 0 OrElse Kinds.Count > 0
        End Function

        Public Sub Repair()
            Devices = Clean(Devices)
            Kinds = If(Kinds, New Dictionary(Of String, List(Of String))()).
                Select(Function(entry) (Id:=entry.Key, Order:=Clean(entry.Value))).
                Where(Function(entry) entry.Order.Count > 0).ToDictionary(Function(entry) entry.Id, Function(entry) entry.Order)
        End Sub

        Public Function GetKinds(deviceId As String) As List(Of String)
            Dim saved As List(Of String) = Nothing
            Return If(Kinds.TryGetValue(deviceId, saved), saved, New List(Of String)())
        End Function

        ''' <summary>Puts items into the saved order. Unknown ones follow at the end, in the order they came.</summary>
        Public Shared Function Sort(Of T)(items As IEnumerable(Of T), saved As List(Of String), getKey As Func(Of T, String)) As List(Of T)
            Return items.OrderBy(Function(item)
                                     Dim place = saved.IndexOf(getKey(item))
                                     Return If(place < 0, Integer.MaxValue, place)
                                 End Function).ToList()
        End Function

        ''' <summary>Takes over the order of the shown cards. Hidden ones keep their place between them.</summary>
        Public Shared Function Merge(saved As List(Of String), known As IEnumerable(Of String), shown As List(Of String)) As List(Of String)
            Dim all = saved.Union(known).Union(shown).ToList()
            Dim isShown As New HashSet(Of String)(shown)
            Dim rest As New Queue(Of String)(shown)
            Return all.Select(Function(key) If(isShown.Contains(key), rest.Dequeue(), key)).ToList()
        End Function

        Private Shared Function Clean(keys As List(Of String)) As List(Of String)
            Return If(keys, New List(Of String)()).Where(Function(key) Not String.IsNullOrEmpty(key)).Distinct().ToList()
        End Function
    End Class
End Namespace
