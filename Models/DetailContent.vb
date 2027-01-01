Namespace Models
    Public Enum DetailTileSize
        Large
        Medium
        Small
    End Enum

    ''' <summary>One value with its graph on a detail page.</summary>
    Public NotInheritable Class DetailTileContent
        ''' <summary>Stays the same over time, so the graph can be continued.</summary>
        Public Property Key As String = ""
        Public Property Title As String = ""
        Public Property Kind As ReadingKind
        Public Property Category As HardwareCategory
        ''' <summary>What the graph shows; Nothing leaves a gap.</summary>
        Public Property Number As Single?
        Public Property Text As String = ""
        ''' <summary>Second line. If empty, average and maximum of the graph are shown.</summary>
        Public Property Note As String = ""
        ''' <summary>The threads of a core, if it has more than one.</summary>
        Public Property Threads As New List(Of DetailTileContent)()
        ''' <summary>Second line while the threads have graphs of their own.</summary>
        Public Property NoteWithThreads As String = ""

        ''' <summary>Percent and degrees share the scale 0 to 100, everything else grows with its highest value.</summary>
        Public ReadOnly Property UsesOwnScale As Boolean
            Get
                Return Kind <> ReadingKind.Load AndAlso Kind <> ReadingKind.Temperature
            End Get
        End Property
    End Class

    ''' <summary>A value without a graph.</summary>
    Public NotInheritable Class DetailRow
        Public Property Key As String = ""
        Public Property Title As String = ""
        Public Property Text As String = ""
    End Class

    Public NotInheritable Class DetailSection
        Public Property Key As String = ""
        Public Property Title As String = ""
        Public Property Columns As Integer = 4
        Public Property Size As DetailTileSize
        Public Property Tiles As New List(Of DetailTileContent)()
        Public Property Rows As New List(Of DetailRow)()
    End Class

    Public NotInheritable Class DetailContent
        Public Property Device As String = ""
        Public Property Sections As New List(Of DetailSection)()
    End Class
End Namespace
