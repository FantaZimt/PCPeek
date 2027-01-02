Namespace Models
    ''' <summary>What is built into this PC. Unlike sensor values this does not change while the app is running.</summary>
    Public NotInheritable Class HardwareFacts
        Public Property Memory As New MemoryFacts()
        Public Property Board As New BoardInfo()
        Public Property GraphicsCards As IReadOnlyList(Of GraphicsFacts) = Array.Empty(Of GraphicsFacts)()
        ''' <summary>G-SYNC or FreeSync. Nothing if the graphics card does not know it. Refreshed while it is shown.</summary>
        Public Property Sync As SyncStatus
        ''' <summary>0 if the mainboard does not tell.</summary>
        Public Property CoreCount As Integer
        Public Property ThreadCount As Integer
        ''' <summary>Refreshed from time to time, like the networks and the connection of the graphics cards.</summary>
        Public Property Drives As IReadOnlyList(Of DriveReport) = Array.Empty(Of DriveReport)()
        ''' <summary>Only adapters that are connected.</summary>
        Public Property Networks As IReadOnlyList(Of NetworkFacts) = Array.Empty(Of NetworkFacts)()

        ''' <param name="hardwareId">Id of the sensors; it contains the id Windows uses.</param>
        ''' <returns>Nothing if the adapter is not connected.</returns>
        Public Function FindNetwork(hardwareId As String) As NetworkFacts
            Return Networks.FirstOrDefault(Function(adapter) hardwareId.Contains(adapter.Id, StringComparison.OrdinalIgnoreCase))
        End Function

        ''' <summary>
        ''' Takes over newly read cards. Idle cards slow their connection down to save power,
        ''' so the fastest generation seen so far is the one that counts.
        ''' </summary>
        Public Sub RefreshGraphics(cards As IReadOnlyList(Of GraphicsFacts))
            If cards.Count = 0 Then Return
            For Each card In cards
                Dim known = GraphicsCards.FirstOrDefault(Function(entry) entry.Name = card.Name)
                If known IsNot Nothing Then card.PcieGeneration = Math.Max(card.PcieGeneration, known.PcieGeneration)
            Next
            GraphicsCards = cards
        End Sub

        ''' <summary>Nothing if the card is not known.</summary>
        Public Function FindGraphics(name As String) As GraphicsFacts
            If String.IsNullOrEmpty(name) Then Return Nothing
            Dim exact = GraphicsCards.FirstOrDefault(Function(card) card.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            If exact IsNot Nothing Then Return exact
            ' The longest name first: "RTX 4070" is also part of "RTX 4070 Ti".
            Return GraphicsCards.OrderByDescending(Function(card) card.Name.Length).FirstOrDefault(
                Function(card) card.Name.Contains(name, StringComparison.OrdinalIgnoreCase) OrElse name.Contains(card.Name, StringComparison.OrdinalIgnoreCase))
        End Function
    End Class

    ''' <summary>Mainboard as the BIOS describes it. Empty texts if it does not tell.</summary>
    Public NotInheritable Class BoardInfo
        Public Property Name As String = ""
        Public Property BiosVersion As String = ""
        Public Property BiosDate As Date?
    End Class

    Public NotInheritable Class NetworkFacts
        Public Property Id As String = ""
        ''' <summary>Name of the chip, for example "Realtek Gaming 2.5GbE Family Controller".</summary>
        Public Property Device As String = ""
        Public Property IsWireless As Boolean
        Public Property BitsPerSecond As Long
        Public Property Address As String = ""
        Public Property Gateway As String = ""
        Public Property Dns As String = ""
        Public Property Mac As String = ""
    End Class

    Public NotInheritable Class MemoryModule
        ''' <summary>Name of the slot as printed on the mainboard, for example "DIMMA2".</summary>
        Public Property Slot As String = ""
        Public Property Bank As String = ""
        Public Property Megabytes As Long
        Public Property Maker As String = ""
        Public Property PartNumber As String = ""
    End Class

    Public NotInheritable Class MemoryFacts
        ''' <summary>Configured speed in MT/s, which shops usually call MHz. Nothing if the mainboard does not tell.</summary>
        Public Property Speed As Integer?
        ''' <summary>For example "DDR5", or empty.</summary>
        Public Property Type As String = ""
        ''' <summary>Nothing if the names of the slots do not reveal it.</summary>
        Public Property Channels As Integer?
        Public Property Modules As IReadOnlyList(Of MemoryModule) = Array.Empty(Of MemoryModule)()

        ''' <summary>Empty if unknown or if the modules are from different makers.</summary>
        Public ReadOnly Property Maker As String
            Get
                Dim makers = Modules.Select(Function(part) part.Maker).Distinct().ToList()
                Return If(makers.Count = 1, makers(0), "")
            End Get
        End Property
    End Class

    Public NotInheritable Class GraphicsFacts
        Public Property Name As String = ""
        ''' <summary>Who built the card around the chip, for example "ASUS". Empty if unknown.</summary>
        Public Property Maker As String = ""

        ''' <summary>"ASUS  ·  NVIDIA GeForce RTX 5080". Only the name if the maker is unknown or already part of it.</summary>
        Public ReadOnly Property FullName As String
            Get
                Return If(Maker = "" OrElse Name.Contains(Maker, StringComparison.OrdinalIgnoreCase), Name, $"{Maker}  ·  {Name}")
            End Get
        End Property

        ''' <summary>Nothing if unknown, or if it makes no difference as for graphics inside the processor.</summary>
        Public Property ResizableBar As Boolean?
        ''' <summary>How much graphics memory the processor can reach at once.</summary>
        Public Property BarBytes As ULong
        ''' <summary>Generation in use; 0 if unknown.</summary>
        Public Property PcieGeneration As Integer
        ''' <summary>True if the driver tells what the connection reaches under load, and not only the speed of this moment.</summary>
        Public Property IsPcieCertain As Boolean
        ''' <summary>Highest generation of the card itself. Slot, processor or BIOS can set a lower limit.</summary>
        Public Property MostPcieGeneration As Integer
        ''' <summary>Lanes in use; 0 if unknown.</summary>
        Public Property PcieLanes As Integer
        ''' <summary>Lanes the card could use.</summary>
        Public Property MostPcieLanes As Integer
        Public Property DriverVersion As String = ""
        Public Property DriverDate As Date?
    End Class
End Namespace
