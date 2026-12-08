namespace ESeriesLink.Localization;

static partial class Strings
{
    static readonly (string Key, string En, string Hu)[] Shell =
    [
        ("App.Name", "ESeries Link", "ESeries Link"),

        ("Tray.Open", "Open ESeries Link", "ESeries Link megnyitása"),
        ("Tray.NoIcom", "No ICOM found", "Nincs ICOM"),
        ("Tray.Reserve", "Reserve {0}", "{0} foglalása"),
        ("Tray.Release", "Release {0}", "{0} felszabadítása"),
        ("Tray.Exit", "Exit", "Kilépés"),
        ("Tray.Notice.Title", "ESeries Link keeps running", "Az ESeries Link tovább fut"),
        ("Tray.Notice.Text", "It keeps searching and watching your ICOM here in the notification area. Quit from the right-click menu of the icon.",
            "Itt, az értesítési területen tovább keres és figyeli az ICOM-ot. Kilépni az ikon jobb klikkes menüjéből tudsz."),

        ("Nav.Devices", "Interfaces", "Interfészek"),
        ("Nav.Network", "Network", "Hálózat"),
        ("Nav.Activity", "Activity", "Tevékenység"),
        ("Nav.Settings", "Settings", "Beállítások"),
        ("Nav.About", "About", "Névjegy"),
        ("Nav.Toggle", "Collapse or expand the menu", "Menü összecsukása vagy kinyitása"),

        ("Shell.Language", "Language", "Nyelv"),
        ("Shell.MadeBy", "Made by", "Készítette:"),

        ("Common.OpenFolder", "Open folder", "Mappa megnyitása"),
        ("Common.Refresh", "Refresh", "Frissítés"),
        ("Common.Download", "Download", "Letöltés"),
        ("Common.Hide", "Hide", "Elrejtés"),
        ("Common.Clear", "Clear", "Törlés"),
        ("Common.Yes", "yes", "igen"),
        ("Common.No", "no", "nem"),

        ("Update.Available", "A new version is available: v{0} (you have v{1})", "Új verzió érhető el: v{0} (a tiéd: v{1})"),

        ("Error.Title", "ESeries Link – error", "ESeries Link – hiba"),
        ("Error.Unexpected", "An unexpected error occurred:\n\n{0}\n\nDetails are in the log file:\n{1}",
            "Váratlan hiba történt:\n\n{0}\n\nA részletek a naplófájlban vannak:\n{1}"),
        ("Error.OpenFolder", "The folder cannot be opened:\n{0}", "A mappa nem nyitható meg:\n{0}"),

        ("Exit.Release",
            "You reserved {0} ICOM(s) with this app:\n\n{1}\n\nRelease them before closing?\n\n" +
            "Yes: release, so other programs and PCs can use them.\nNo: keep them reserved (e.g. INPA or NCS Expert is still working).",
            "Ezzel az appal {0} ICOM-ot foglaltál le:\n\n{1}\n\nFelszabadítod őket bezárás előtt?\n\n" +
            "Igen: felszabadítás, így más programok és gépek is használhatják.\nNem: foglalva maradnak (pl. ha az INPA vagy az NCS Expert még dolgozik)."),
        ("Exit.ReleaseFailed", "These ICOMs could not be released: {0}\n\nClose the app anyway?",
            "Ezeket az ICOM-okat nem sikerült felszabadítani: {0}\n\nBezárod ennek ellenére az appot?"),
    ];
}
