Namespace Models
    ''' <summary>Decides which sensors are fixed limits and which are worth showing on the dashboard.</summary>
    Public Module SensorRules
        Private ReadOnly LimitWords As String() = {"Distance", "Warning", "Critical", "Limit", "Resolution"}
        Private ReadOnly KeyLoads As String() = {"CPU Total", "GPU Core", "Memory", "Used Space"}
        Private ReadOnly KeyPowers As String() = {"CPU Package", "Package", "GPU Package", "GPU Power", "GPU Total"}

        ''' <summary>True for values such as "Critical Temperature" that never change.</summary>
        Public Function IsLimit(name As String) As Boolean
            Return LimitWords.Any(Function(word) name.Contains(word, StringComparison.OrdinalIgnoreCase))
        End Function

        Public Function IsKeySensor(reading As SensorReading) As Boolean
            ' Unused fan headers and empty sensors only ever report 0.
            If Not (reading.Maximum.HasValue AndAlso reading.Maximum.Value > 0) Then Return False
            Dim isSingleCore = reading.Name.Contains("Core #", StringComparison.OrdinalIgnoreCase)

            Select Case reading.Kind
                Case ReadingKind.Temperature : Return Not isSingleCore AndAlso Not IsLimit(reading.Name)
                Case ReadingKind.Fan : Return True
                Case ReadingKind.Load : Return KeyLoads.Contains(reading.Name)
                Case ReadingKind.Power : Return KeyPowers.Contains(reading.Name)
                Case ReadingKind.Clock : Return reading.Name = "GPU Core" OrElse reading.Name = "Cores (Average)"
                Case Else : Return False
            End Select
        End Function

        ''' <summary>Order inside a device: what people look for first comes first.</summary>
        Public Function KindOrder(kind As ReadingKind) As Integer
            Dim order = Array.IndexOf({ReadingKind.Temperature, ReadingKind.Load, ReadingKind.Clock, ReadingKind.Fan,
                                       ReadingKind.Power, ReadingKind.Voltage, ReadingKind.Current}, kind)
            Return If(order >= 0, order, 100 + CInt(kind))
        End Function
    End Module
End Namespace
