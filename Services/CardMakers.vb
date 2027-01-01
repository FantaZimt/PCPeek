Imports System.Text.RegularExpressions

Namespace Services
    ''' <summary>
    ''' Tells who built a graphics card. Its name only contains the chip, such as "NVIDIA GeForce RTX 5080",
    ''' but the device id also holds the number of the company, for example 1043 for ASUS in "SUBSYS_89E01043".
    ''' </summary>
    Public Module CardMakers
        Private ReadOnly Subsystem As New Regex("SUBSYS_[0-9A-F]{4}([0-9A-F]{4})", RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant)

        ' From the public list at https://pci-ids.ucw.cz.
        Private ReadOnly Makers As New Dictionary(Of String, String)(StringComparer.OrdinalIgnoreCase) From {
            {"1043", "ASUS"}, {"1462", "MSI"}, {"1458", "Gigabyte"}, {"1849", "ASRock"}, {"3842", "EVGA"},
            {"1569", "Palit"}, {"10B0", "Gainward"}, {"19DA", "Zotac"}, {"196E", "PNY"}, {"1B4C", "KFA2 / GALAX"},
            {"1771", "Inno3D"}, {"7377", "Colorful"}, {"1DD5", "Manli"}, {"1ED3", "Yeston"}, {"6688", "Maxsun"},
            {"1DA2", "Sapphire"}, {"174B", "Sapphire"}, {"148C", "PowerColor"}, {"1682", "XFX"}, {"1EAE", "XFX"},
            {"1787", "HIS"}, {"17AF", "HIS"}, {"172F", "Sparkle"}, {"1EF7", "Gunnir"}, {"107D", "Leadtek"}, {"1ACC", "Point of View"}, {"1565", "Biostar"},
            {"10DE", "NVIDIA"}, {"1002", "AMD"}, {"8086", "Intel"},
            {"1028", "Dell"}, {"103C", "HP"}, {"17AA", "Lenovo"}, {"1025", "Acer"}, {"1A58", "Razer"}, {"1E39", "Medion"}}

        ''' <param name="deviceId">For example "PCI\VEN_10DE&amp;DEV_2C02&amp;SUBSYS_89E01043&amp;REV_A1\...".</param>
        ''' <returns>Empty if unknown.</returns>
        Public Function Find(deviceId As String) As String
            Dim maker As String = Nothing
            Return If(Makers.TryGetValue(Subsystem.Match(deviceId).Groups(1).Value, maker), maker, "")
        End Function
    End Module
End Namespace
