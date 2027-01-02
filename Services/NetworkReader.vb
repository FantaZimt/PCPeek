Imports System.Net.NetworkInformation
Imports System.Net.Sockets
Imports System.Text.RegularExpressions
Imports PCPeek.Models

Namespace Services
    ''' <summary>Addresses and speed of the network adapters, as Windows reports them. Nothing is sent over the network.</summary>
    Public Module NetworkReader
        Private Const LayerNumberLength As Integer = 5
        Private ReadOnly LayerNumber As New Regex("-\d{4}$", RegexOptions.CultureInvariant)

        Public Function Read() As List(Of NetworkFacts)
            Dim found As New List(Of NetworkFacts)()
            Try
                For Each adapter In NetworkInterface.GetAllNetworkInterfaces()
                    If adapter.OperationalStatus <> OperationalStatus.Up OrElse adapter.NetworkInterfaceType = NetworkInterfaceType.Loopback Then Continue For
                    found.Add(ReadAdapter(adapter))
                Next
            Catch ex As NetworkInformationException
                ' Nice to know, but no reason to stop measuring.
                Debug.WriteLine($"Network adapters: {ex.Message}")
            End Try
            Return found
        End Function

        ''' <summary>
        ''' "Ethernet-QoS Packet Scheduler-0000": a layer inside Windows that reports the same numbers as its adapter "Ethernet".
        ''' An adapter the user has called "VPN-2024" is none.
        ''' </summary>
        Public Function IsLayer(name As String, adapters As IEnumerable(Of String)) As Boolean
            Return LayerNumber.IsMatch(name) AndAlso
                adapters.Any(Function(adapter) name.Length > adapter.Length + LayerNumberLength + 1 AndAlso name.StartsWith(adapter & "-", StringComparison.Ordinal))
        End Function

        ''' <summary>"2.5 Gbit/s", or empty if Windows does not know.</summary>
        Public Function FormatSpeed(bitsPerSecond As Long) As String
            If bitsPerSecond <= 0 Then Return ""
            Return If(bitsPerSecond >= 1000000000L, $"{bitsPerSecond / 1000000000.0:0.#} Gbit/s", $"{bitsPerSecond / 1000000.0:0.#} Mbit/s")
        End Function

        Private Function ReadAdapter(adapter As NetworkInterface) As NetworkFacts
            Dim facts As New NetworkFacts() With {
                .Id = adapter.Id.Trim("{"c, "}"c), .Device = adapter.Description, .BitsPerSecond = adapter.Speed,
                .IsWireless = adapter.NetworkInterfaceType = NetworkInterfaceType.Wireless80211,
                .Mac = String.Join(":", adapter.GetPhysicalAddress().GetAddressBytes().Select(Function(part) part.ToString("X2")))}
            Dim settings = adapter.GetIPProperties()
            facts.Address = FindAddress(settings.UnicastAddresses.Select(Function(entry) entry.Address))
            facts.Gateway = FindAddress(settings.GatewayAddresses.Select(Function(entry) entry.Address))
            facts.Dns = FindAddress(settings.DnsAddresses)
            Return facts
        End Function

        ' The short IPv4 addresses are the ones people need, for example for the page of their router.
        Private Function FindAddress(addresses As IEnumerable(Of Net.IPAddress)) As String
            Return If(addresses.FirstOrDefault(Function(address) address.AddressFamily = AddressFamily.InterNetwork)?.ToString(), "")
        End Function
    End Module
End Namespace
