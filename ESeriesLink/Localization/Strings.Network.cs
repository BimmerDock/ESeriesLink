namespace ESeriesLink.Localization;

static partial class Strings
{
    static readonly (string Key, string En, string Hu)[] Network =
    [
        ("Network.Subtitle", "Where the app looks for ICOMs, and what to check when one is not found.",
            "Hol keresi az app az ICOM-okat, és mit nézz meg, ha valamelyik nem jelenik meg."),
        ("Network.NoLinkLocal",
            "None of the searched adapters has an automatic 169.254.x.x address. An ICOM connected straight to the PC gets one " +
            "within about a minute after the cable is plugged in; until then it can only be found by its address.",
            "Egyik keresett adapternek sincs automatikus 169.254.x.x címe. A géphez közvetlenül kötött ICOM a kábel bedugása után " +
            "kb. egy percen belül kap ilyet; addig csak a címe alapján található meg."),
        ("Network.Adapters", "Network adapters", "Hálózati adapterek"),
        ("Network.LinkLocal", "ICOM network (169.254)", "ICOM-hálózat (169.254)"),
        ("Network.Virtual", "virtual", "virtuális"),
        ("Network.Wireless", "Wi-Fi", "Wi-Fi"),
        ("Network.Searched", "searched", "keresés itt"),
        ("Network.NotSearched", "not searched", "itt nincs keresés"),
        ("Network.SearchVirtual", "Also search on virtual adapters (VMware, VirtualBox, Hyper-V, VPN)",
            "Keresés a virtuális adaptereken is (VMware, VirtualBox, Hyper-V, VPN)"),

        ("Network.Manual", "Addresses asked directly", "Közvetlenül lekérdezett címek"),
        ("Network.Manual.Text",
            "For an ICOM on another subnet, behind a router or over VPN, where the search of the local networks does not reach. " +
            "These addresses are asked in every round.",
            "Másik alhálózaton, router mögött vagy VPN-en lévő ICOM-hoz, ahová a helyi hálózatok keresése nem ér el. " +
            "Ezeket a címeket minden körben lekérdezi az app."),
        ("Network.Manual.Add", "Add", "Hozzáadás"),
        ("Network.Manual.Remove", "Remove", "Eltávolítás"),
        ("Network.Manual.Invalid", "Not an IPv4 address (e.g. 169.254.5.120).", "Nem IPv4-cím (pl. 169.254.5.120)."),

        ("Network.Help", "If an ICOM is not found", "Ha egy ICOM nem jelenik meg"),
        ("Network.Help.1",
            "The ICOM and the PC find each other on automatic private addresses (169.254.x.x): no fixed IP address is needed on " +
            "either side. Leave the adapter on “Obtain an IP address automatically”.",
            "Az ICOM és a gép automatikus privát címeken (169.254.x.x) találja meg egymást: egyik oldalon sem kell fix IP-cím. " +
            "Az adapter maradjon „IP-cím automatikus kérése” beállításon."),
        ("Network.Help.2",
            "VMware, VirtualBox, Hyper-V and Bluetooth adapters often have 169.254 addresses too. They are not searched unless " +
            "you turn that on above, which also keeps them from answering in place of the real network.",
            "A VMware, VirtualBox, Hyper-V és Bluetooth adaptereknek is gyakran van 169.254-es címük. Ezeken csak akkor keres az " +
            "app, ha fent bekapcsolod; így nem zavarják a valódi hálózatot."),
        ("Network.Help.3",
            "The search uses SLP on UDP port 427, the reservation HTTP on TCP port 5302 of the ICOM. A firewall or security " +
            "software that blocks these hides the ICOM: allow ESeries Link on private and public networks.",
            "A keresés SLP-vel megy az UDP 427-es porton, a foglalás HTTP-vel az ICOM 5302-es TCP portján. Ha tűzfal vagy " +
            "biztonsági program ezeket tiltja, az ICOM nem látszik: engedélyezd az ESeries Linket privát és nyilvános hálózaton."),
        ("Network.Help.4",
            "Only one program can use an ICOM at a time. If it shows as reserved, release it in the program or on the PC that " +
            "reserved it (ISTA, E-Sys, an ITool Radar).",
            "Egy ICOM-ot egyszerre csak egy program használhat. Ha foglaltként látszik, abban a programban vagy azon a gépen " +
            "szabadítsd fel, amelyik lefoglalta (ISTA, E-Sys, egy ITool Radar)."),
    ];
}
