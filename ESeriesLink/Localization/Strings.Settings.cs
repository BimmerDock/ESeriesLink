namespace ESeriesLink.Localization;

static partial class Strings
{
    static readonly (string Key, string En, string Hu)[] Settings =
    [
        ("Settings.Appearance", "Appearance", "Megjelenés"),
        ("Settings.Theme", "Theme", "Téma"),
        ("Settings.Theme.System", "Windows setting", "Windows beállítása"),
        ("Settings.Theme.Light", "Light", "Világos"),
        ("Settings.Theme.Dark", "Dark", "Sötét"),

        ("Settings.Exit", "When the app closes", "Az app bezárásakor"),
        ("Settings.Tray", "Notification area", "Értesítési terület"),
        ("Settings.Tray.Close", "Closing the window keeps the app running in the notification area (quit from the icon's menu)",
            "Az ablak bezárása után az app az értesítési területen fut tovább (kilépés az ikon menüjéből)"),
        ("Settings.Tray.Notifications", "Windows notifications: your ICOM stopped answering or was taken over, the battery fell below 12.0 V",
            "Windows-értesítések: az ICOM-od nem válaszol vagy más vette át, az akku 12,0 V alá esett"),
        ("Settings.Exit.Text",
            "An ICOM stays reserved after the app is closed, and no other program or PC can use it until it is released.",
            "Az ICOM az app bezárása után is foglalt marad, és amíg fel nem szabadítják, más program vagy gép nem használhatja."),
        ("Settings.Exit.Ask", "Ask whether to release the ICOMs I reserved", "Kérdezzen rá, felszabadítsa-e az általam foglalt ICOM-okat"),
        ("Settings.Exit.Release", "Always release them", "Mindig szabadítsa fel őket"),
        ("Settings.Exit.Keep", "Keep them reserved", "Maradjanak foglalva"),

        ("Settings.Data", "Data", "Adatok"),
        ("Settings.Data.Text", "Settings and log files of the app:", "Az app beállításai és naplófájljai:"),
        ("Settings.Diagnostics", "Troubleshooting", "Hibaelhárítás"),
        ("Settings.Diagnostics.Text",
            "Only needed when something goes wrong, e.g. an ICOM is not found or cannot be reserved: save a report and send it to BimmerDock. It holds the raw answers of every device, the network adapters, the recent activity and today's log.",
            "Csak akkor kell, ha valami nem működik, pl. nem találja vagy nem tudja lefoglalni az ICOM-ot: ments egy jelentést, és küldd el a BimmerDocknak. Benne vannak az eszközök nyers válaszai, a hálózati adapterek, a legutóbbi tevékenység és a mai napló."),
        ("Settings.Diagnostics.Privacy",
            "It also holds the ICOM's serial number and MAC address and the car's VIN.",
            "Az ICOM sorozatszáma és MAC-címe, valamint az autó alvázszáma is benne van."),
        ("Settings.Diagnostics.Save", "Save report…", "Jelentés mentése…"),
        ("Settings.Diagnostics.Filter", "Text file", "Szövegfájl"),
        ("Settings.Diagnostics.Failed", "The report could not be saved: {0}", "A jelentést nem sikerült menteni: {0}"),
    ];
}
