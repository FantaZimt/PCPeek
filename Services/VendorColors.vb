Imports System.Text.RegularExpressions

Namespace Services
    ''' <summary>Typical color of a manufacturer, recognized by the name of the device.</summary>
    Public Module VendorColors
        ' The first match counts. Drives often report only a model number, such as "ST4000DM004" for Seagate.
        ' Close to the brands, but adjusted where a logo is only black and white or several brands would look the same.
        Private ReadOnly Vendors As (Pattern As String, Color As String)() = {
            ("NVIDIA|GeForce|Quadro", "#76B900"),
            ("AMD|Radeon|Ryzen", "#F0303A"),
            ("Samsung|MZ\w{6,}", "#4C7DFF"),
            ("WD|WDC|WDS\w*|WD_\w+|Western Digital", "#1E9BE8"),
            ("Seagate|ST\d{3,}\w*", "#6EBE49"),
            ("Crucial|Micron|CT\d+\w*", "#00A9E0"),
            ("Kingston|HyperX|KF\d\w*|KVR\w*|SA400\w*|SKC\d\w*|SNV\w+", "#F0324B"),
            ("SanDisk|SDSSD\w*", "#F4453C"),
            ("XPG", "#E8433C"),
            ("ADATA", "#3A8DDE"),
            ("G\.?Skill|F[45]-\w+", "#EB3545"),
            ("Corsair|CM[A-Z]\d*\w*", "#F5D000"),
            ("Toshiba|KIOXIA", "#FF4B3E"),
            ("(SK ?)?hynix|HFS\w*", "#F47725"),
            ("MSI|Micro-Star", "#FF2B36"),
            ("ASUS\w*", "#3D8BFF"),
            ("Gigabyte|AORUS", "#FF7A1A"),
            ("Realtek", "#3C8EDB"),
            ("Killer|Broadcom", "#E8384F"),
            ("Qualcomm", "#5470F0"),
            ("MediaTek", "#F7A11A"),
            ("TP-Link", "#4ACBD6"),
            ("Aquantia|Marvell|AQtion", "#B065D8"),
            ("Atheros", "#F0622D"),
            ("Ralink", "#4FB0E0"),
            ("D-Link", "#1FA3B8"),
            ("Netgear", "#7C83FF"),
            ("AVM|FRITZ!?\w*", "#E8453C"),
            ("Ubiquiti|UniFi", "#3E8BFF"),
            ("Mellanox", "#4FAF6A"),
            ("ASRock", "#18B6A4"),
            ("EVGA", "#C7CDD6"),
            ("Zotac", "#FFB81C"),
            ("Palit", "#F58A1F"),
            ("Gainward", "#FF5A36"),
            ("PNY", "#E5476A"),
            ("KFA2|GALAX", "#8E7BFF"),
            ("Inno3D|iChill", "#E8483F"),
            ("Colorful|iGame", "#E8468C"),
            ("Sapphire", "#2C86F0"),
            ("PowerColor", "#E6353B"),
            ("XFX", "#AEB9C6"),
            ("Manli", "#F0A030"),
            ("Yeston", "#FF8FC7"),
            ("Maxsun", "#E2574C"),
            ("Sparkle", "#2FA8E0"),
            ("Gunnir", "#4F8CFF"),
            ("Leadtek", "#3FA566"),
            ("Point of View", "#9BC23C"),
            ("HIS", "#4D9DE0"),
            ("Biostar", "#EE4B3C"),
            ("NZXT", "#A06BFF"),
            ("Supermicro", "#3FAE5A"),
            ("Dell|Alienware", "#2C8FD6"),
            ("HP|Hewlett[- ]Packard", "#2A9BDB"),
            ("Lenovo", "#F0433A"),
            ("Acer|Predator", "#8CC63F"),
            ("Razer", "#44D62C"),
            ("Medion", "#3D86C6"),
            ("Fujitsu", "#E8433C"),
            ("Framework", "#F07A50"),
            ("Patriot|Viper", "#D9534F"),
            ("Team ?Group|T-Force|TEAM", "#3C8CE0"),
            ("Lexar", "#2D7FF9"),
            ("GeIL", "#F29A2E"),
            ("Thermaltake", "#E5383B"),
            ("Mushkin", "#5BBF4A"),
            ("Apacer", "#20A695"),
            ("Silicon Power", "#3F8FD8"),
            ("Transcend|TS\d+[GT]\w+", "#DB3F3F"),
            ("Nanya", "#2F9BD0"),
            ("Intenso", "#2E7BD6"),
            ("HGST|Hitachi|HUS\w{6,}|HTS\w{6,}|HDS\w{6,}", "#E8543F"),
            ("Solidigm", "#9A6CFF"),
            ("Sabrent", "#3B82D0"),
            ("Phison", "#2FA4C7"),
            ("Fanxiang", "#F2A33A"),
            ("Netac", "#E0473E"),
            ("Verbatim", "#E6423A"),
            ("LaCie", "#5B8DEF"),
            ("Plextor", "#4BA3DC"),
            ("Maxtor", "#3FA46A"),
            ("Intel|SSDPE\w+|SSDSC\w+", "#1C8DEB")
        }

        ''' <summary>Nothing if the manufacturer is not known.</summary>
        Public Function Find(deviceName As String) As String
            If String.IsNullOrEmpty(deviceName) Then Return Nothing
            For Each vendor In Vendors
                If Regex.IsMatch(deviceName, "(?<![A-Za-z0-9])(?:" & vendor.Pattern & ")(?![A-Za-z0-9])", RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant) Then Return vendor.Color
            Next
            Return Nothing
        End Function
    End Module
End Namespace
