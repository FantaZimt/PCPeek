Imports System.Text.RegularExpressions
Imports PCPeek.Models

Namespace Services
    ''' <summary>
    ''' Finds out how many memory channels are in use. Windows does not tell directly, but mainboards
    ''' put the channel into the name of the slot, each maker in its own way.
    ''' </summary>
    Public Module MemoryChannels
        ' "ChannelA-DIMM0", "P0 CHANNEL B", "Channel-1".
        Private ReadOnly Channel As New Regex("CHANNEL[\s_-]*([A-L]|\d+)(?![A-Z])", RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant)
        ' "DIMM_A2", "DIMMB1", "DIMM A". Not "DIMM 2", because that is only the number of the slot.
        Private ReadOnly Slot As New Regex("DIMM[\s_-]*([A-L])[\s_-]*\d*(?![A-Z])", RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant)
        ' Newer Intel processors have two controllers, and both can have a "ChannelA".
        Private ReadOnly Controller As New Regex("CONTROLLER[\s_-]*(\d+)", RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant)

        ''' <summary>Nothing if the names do not reveal it. A guess would be worse than no answer.</summary>
        Public Function Count(modules As IReadOnlyList(Of MemoryModule)) As Integer?
            If modules.Count = 0 Then Return Nothing
            If modules.Count = 1 Then Return 1
            Dim channels As New HashSet(Of String)()
            For Each part In modules
                Dim text = $"{part.Slot} {part.Bank}"
                Dim found = Channel.Match(text)
                If Not found.Success Then found = Slot.Match(text)
                If Not found.Success Then Return Nothing
                channels.Add(Controller.Match(text).Groups(1).Value & found.Groups(1).Value.ToUpperInvariant())
            Next
            Return channels.Count
        End Function

        ''' <summary>"Dual Channel"; the English words are also common in German.</summary>
        Public Function Describe(channelCount As Integer) As String
            Select Case channelCount
                Case 1 : Return "Single Channel"
                Case 2 : Return "Dual Channel"
                Case 3 : Return "Triple Channel"
                Case 4 : Return "Quad Channel"
                Case Else : Return $"{channelCount} Channel"
            End Select
        End Function

        ''' <summary>"2 × 16 GB", or "8 + 16 GB" for different modules.</summary>
        Public Function DescribeModules(modules As IReadOnlyList(Of MemoryModule)) As String
            If modules.Count = 0 Then Return ""
            Dim sizes = modules.Select(Function(part) part.Megabytes / 1024).ToList()
            If sizes.Distinct().Count() = 1 Then Return $"{sizes.Count} × {sizes(0):0.#} GB"
            Return String.Join(" + ", sizes.Select(Function(size) size.ToString("0.#"))) & " GB"
        End Function
    End Module
End Namespace
