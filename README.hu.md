<p align="center">
  <img src="ESeriesLink/Assets/icon_256.png" width="112" alt="ESeries Link ikon">
</p>

<h1 align="center">ESeries Link</h1>

<p align="center">
  <b>BMW ICOM és ICOM Next interfészek keresése, ellenőrzése, foglalása és felszabadítása az E-szériás toolokhoz, modern Windows 11-es appban.</b>
</p>

<p align="center">
  Készítette: <a href="https://bimmerdock.com"><b>BimmerDock</b></a> · <a href="https://bimmerdock.com">bimmerdock.com</a>
</p>

<p align="center">
  🇬🇧 <a href="README.md">English README</a>
</p>

<p align="center">
  <a href="https://github.com/BimmerDock/ESeriesLink/releases/latest/download/ESeriesLink.exe"><b>⬇️ ESeriesLink.exe letöltése</b></a> · <a href="https://github.com/BimmerDock/ESeriesLink/releases">összes kiadás</a>
</p>

<p align="center">
  <img src="docs/banner-hu.png" alt="ESeries Link: egy ICOM Next az autó alvázszámával és akkufeszültségével, lefoglalva az E-szériás toolokhoz">
</p>

---

## Miért

Az ICOM hálózati interfész: mielőtt az INPA, NCS Expert, Tool32 vagy WinKFP rajta keresztül beszélhetne az autóval, az
ICOM-ot **le kell foglalni**, a munka végén pedig **fel kell szabadítani**, különben más program vagy gép nem használhatja.
A régi „Standard Tools” mellett ez az ITool Radar dolga: egy régi Java-program, amely szolgáltatásonként és IP-címenként
külön sort mutat, és nem ismeri az ICOM Next járműszolgáltatását, így annak alvázszámát és akkufeszültségét sem mutatja.

Az **ESeries Link** ugyanezt végzi el, interfészenként egy kártyával: mi az, hol van, szabad-e, melyik autó van rajta, és
alkalmas-e az akkuja a kódolásra.

> F, G és újabb szériás autóknál az ISTA+, az E-Sys és a hasonló toolok maguk foglalják le az ICOM-ot; az ESeries Link az
> előre lefoglalt ICOM-ra építő E-szériás toolokhoz való.

## Funkciók

<p align="center">
  <img src="docs/features-hu.png" alt="Az ESeries Link funkciói: minden ICOM-ot megtalál, foglalás és felszabadítás, akkufigyelés, az autó adatai, az EDIABAS követi, tálcaikon és értesítések, együttműködés a Switch-csel, ingyenes és hordozható">
</p>

### Az ICOM

- **Megtalál minden ICOM-ot** a gép hálózatain, másodperceken belül, és élőben tartja a listát (1,5 másodpercenként egy
  keresési kör), akkor is, ha az ICOM újraindulás után új IP-címet kap.
- **Interfészenként egy kártya**: típus, sorozatszám, IP-cím, hálózati adapter, MAC-cím, firmware, EDIABAS-csatornák, a
  *Részletek* alatt pedig minden nyers attribútum, amit az ICOM küld.
- **Foglalás és felszabadítás** egy kattintással, az ITool Radarral kompatibilisen. Más program vagy gép foglalásánál a
  foglaló nevét is mutatja, ha az ICOM Next közli (pl. *Foglalja: ISTA*). Megjegyzi, melyik foglalás a tiéd, újraindítás
  után is.
- **Nem marad lefoglalva ICOM**: bezáráskor megkérdezi, felszabadítsa-e az általad foglaltakat (vagy a beállítás szerint
  mindig felszabadítja / foglalva hagyja őket).

### Az autó

- **Ami az OBD-csatlakozón van**: alvázszám, akkufeszültség (KL30), gyújtás (KL15), DoIP, átjáró.
- **Akkuellenőrzés** kódolás előtt, az utolsó 10 perc grafikonjával, így látszik, mennyit esett a feszültség kódolás vagy
  programozás közben:

  | Akku | |
  |---|---|
  | 🟢 legalább 12,5 V | alkalmas a kódolásra |
  | 🟡 12,5 V alatt | a kódolás kockázatos, programozáshoz töltő kell |
  | 🔴 12,0 V alatt | ne kódolj és ne programozz, előbb köss rá töltőt |

### Az EDIABAS és a Switch

- **Az EDIABAS követi az ICOM-ot** (csak E-szériás módban):
  - foglaláskor az ICOM címe bekerül az EDIABAS-ba (`Rplus.ini`, ICOM-on átmenő ENET-nél `[XEthernet]`), és naprakész is
    marad;
  - ha az EDIABAS Offline, K+DCAN vagy ENET-kábel módban van, az ICOM kártyája rákérdez, átállítsa-e ICOM-ra (vagy minden
    alkalommal magától megteszi, lásd *Beállítások*);
  - felszabadításkor visszaállítja az előző interfészt (ha nem volt, Offline-ra);
  - minden módosítás előtt mentés készül ide: `C:\ProgramData\BimmerDock\Backups`.
- **Együttműködik az [E-Series ⇄ ISTA+ Switch-csel](https://github.com/BimmerDock/ESeriesSwitch)** ([részletek lentebb](#együtt-az-e-series--ista-switch-csel)).

### Ami körülötte van

- **Ikon az értesítési területen**: a pöttye egy pillantásra mutatja az állapotot (tiéd lila, szabad zöld, foglalt piros,
  nincs ICOM szürke); a jobb klikkes menüből foglalhatsz, felszabadíthatsz és kiléphetsz. Az ablak bezárása után ott fut
  tovább (kikapcsolható).
- **Windows-értesítések**, ha az ICOM-od nem válaszol, egy másik program átveszi vagy felszabadítja, vagy az akku 12,0 V
  alá esik, akkor is, ha az ablak a háttérben van.
- **Hálózat oldal**: melyik adaptereken keres, a virtuálisak (VMware, VirtualBox, Hyper-V) kihagyva, hacsak nem kéred,
  közvetlenül lekérdezett címek router vagy VPN mögötti ICOM-hoz, és ellenőrzőlista arra az esetre, ha egy ICOM nem jelenik meg.
- **Tevékenység oldal**: mi lett megtalálva, lefoglalva, felszabadítva, vagy mi ment félre; másolással és naplófájlokkal.
- **Egyéb eszközök a hálózaton**: az SSS-szerverek, OPS / OPPS interfészek, Radiohead fejek és a műhelyi gépek
  szolgáltatásai (SSH, VNC, LDAP…) az ICOM-ok alatt látszanak, mint az ITool Radarban (foglalni nem lehet őket).
- **Diagnosztikai jelentés** (*Beállítások → Hibaelhárítás*): egyetlen szövegfájl mindennel, ami a hibakereséshez kell.
- **Magyar és angol** felület, világos és sötét téma, frissítésértesítés, egyetlen hordozható `.exe`, Java, telepítés és
  rendszergazdai jog nélkül.

## Képernyőképek

| Tiéd az ICOM, az autó alkalmas a kódolásra | Alacsony akku, és az EDIABAS még nem ICOM-on áll |
|---|---|
| <img src="docs/interfaces-hu.png" alt="Két ICOM Next a sötét témában, az elsőt te foglaltad"> | <img src="docs/ediabas-hu.png" alt="Piros akkufigyelmeztetés, és a kérdés, hogy átállítsa-e az EDIABAS-t ICOM-ra"> |

| Az ISTA foglalja, alatta az egyéb eszközök | Hol keres, és mit érdemes megnézni |
|---|---|
| <img src="docs/reserved-hu.png" alt="Az ISTA által foglalt ICOM alacsony akkufeszültséggel, alatta egy műhelyszerver"> | <img src="docs/network-hu.png" alt="A Hálózat oldal az adapterekkel és az ellenőrzőlistával"> |

| Mi történt, és mikor | Beállítások |
|---|---|
| <img src="docs/activity-hu.png" alt="A Tevékenység oldal: megtalálva, lefoglalva, az EDIABAS-cím beírva"> | <img src="docs/settings-hu.png" alt="A beállítások: nyelv, téma, értesítések, bezárás, EDIABAS"> |

> A képeken szimulált ICOM-ok láthatók, a rajtuk szereplő alvázszámok, sorozatszámok és MAC-címek kitaláltak.

## Követelmények

- Windows 10 vagy 11, 64 bites.
- BMW ICOM Next vagy eredeti ICOM (A/B/C), hálózati kábellel vagy Wi-Fi-n csatlakoztatva.

> Az eredeti ICOM (A/B/C) támogatása ugyanarra a protokollra épül, de valódi eszközön még nem volt kipróbálva. A
> visszajelzéseket szívesen fogadjuk: a *Beállítások → Hibaelhárítás* alatti diagnosztikai jelentésből látszik, mit küld az ICOM-od.

## Letöltés és használat

1. Töltsd le az [`ESeriesLink.exe`](https://github.com/BimmerDock/ESeriesLink/releases/latest/download/ESeriesLink.exe)-t a [legutóbbi kiadásból](https://github.com/BimmerDock/ESeriesLink/releases/latest), és indítsd el.
2. Csatlakoztasd az ICOM-ot az autóhoz és a géphez. Kb. egy percen belül a Windows automatikus 169.254.x.x címet ad az
   adapternek, és megjelenik az ICOM.
3. Nézd meg az akkufeszültséget, majd kattints a **Foglalás** gombra.
4. Indítsd el az INPA-t, NCS Expertet, Tool32-t vagy WinKFP-t.
5. Ha végeztél, kattints a **Felszabadítás** gombra (vagy bízd az appra bezáráskor).

> A **Windows SmartScreen** az első indításkor figyelmeztethet, mert az exe nincs aláírva. Kattints a *További információ* →
> *Futtatás mindenképpen* lehetőségre.

## Együtt az E-Series ⇄ ISTA+ Switch-csel

Az [E-Series ⇄ ISTA+ Switch](https://github.com/BimmerDock/ESeriesSwitch) egy gépet vált át a régi E-szériás toolok és az
ISTA+ között. Ha mindkét app fut:

| | Ettől |
|---|---|
| A Switch élőben mutatja az ICOM-odat, a foglalását és az akkut, és egy kattintással beírja a lefoglalt ICOM címét | Switch 1.7.0 |
| ISTA+-ra váltás előtt figyelmeztet, ha a Link még foglalja az ICOM-ot | Switch 1.7.0 |
| A Linken keresztül foglalja és szabadítja fel az ICOM-ot, ISTA+-ra váltás előtt is | Switch 1.8.0, Link 0.4.0 |

A Link a `C:\ProgramData\BimmerDock\link-state.json` fájlba írja ki, amit lát. A Switch minden kérése bekerül a
*Tevékenység* oldalra, azzal, hogy ki kérte, és csak a saját Windows-felhasználód küldhet ilyet. Az EDIABAS-t mindkét app
ugyanazzal a kóddal módosítja ([BimmerDock.Common](https://github.com/BimmerDock/BimmerDock.Common)).

## Hogyan működik

- **Keresés**: SLP 2-es verzió (RFC 2608), ahogy az ITool Radar is. Minden adapteren egy *service type request* megy a
  `239.255.255.253` multicast-csoportnak és az alhálózati broadcastnak az UDP 427-es porton; minden válaszoló eszköztől
  ezután lekéri a szolgáltatásai attribútumait.
- **Szolgáltatások**: a `bmw-vci` a foglalási (nVM) szolgáltatás az EDIABAS-csatornákkal; az `ivm.connector` (ICOM Next)
  vagy `ivm.agent` (ICOM) a járműszolgáltatás az alvázszámmal, a feszültségekkel és a firmware-rel. A kettő egy interfészként
  jelenik meg, MAC-cím alapján párosítva.
- **Foglalás**: HTTP `POST` az ICOM nVM-szolgáltatásának (TCP 5302-es port), ugyanazzal a kéréssel, amit az ITool Radar küld
  (tulajdonos: `EXPERT`), így bármelyik program felszabadíthatja a másik foglalását. Az ISTA vagy E-Sys foglalását csak ott
  lehet felszabadítani.
- A beállítások és a naplófájlok helye: `%LOCALAPPDATA%\ESeriesLink`. A 30 napnál régebbi naplók induláskor törlődnek, és a
  30 napnál régebbi EDIABAS-mentések is (fájlonként az 5 legújabb mindig megmarad).

## A többi BimmerDock app

- [E-Series ⇄ ISTA+ Switch](https://github.com/BimmerDock/ESeriesSwitch): egy kattintás a régi E-szériás toolok és az ISTA+ között.
- [ESeries Wiring](https://github.com/BimmerDock/ESeriesWiring): a saját BMW WDS-ed kapcsolási rajzai, gyorsan és kereshetően.

## Fejlesztés

```
ESeriesLink.Core        SLP-kliens, ICOM-modell, nVM-kliens (net10.0, Windows-függőség nélkül)
ESeriesLink             WPF app (.NET 10, Fluent téma)
ESeriesLink.Simulator   szimulált ICOM Next / ICOM a helyi hálózaton, eszköz nélküli fejlesztéshez
ESeriesLink.Tests       xUnit tesztek, köztük keresés és foglalás a szimulátor ellen
```

```powershell
dotnet test ESeriesLink.Tests/ESeriesLink.Tests.csproj
dotnet run --project ESeriesLink.Simulator -- --help
dotnet run --project ESeriesLink
```

A szimulátor úgy válaszol a keresésre, mint egy valódi ICOM Next (vagy `--legacy` esetén mint egy eredeti ICOM), és
elfogadja a foglalásokat; futás közben billentyűkkel változtatható az állapota (autó be/ki, gyújtás, feszültség, „ISTA”
foglalása).

> Valódi autók és eszközök trace-eit, képernyőképeit vagy attribútumlistáit soha ne commitold: alvázszám, sorozatszám és
> MAC-cím van bennük. A tesztek és a szimulátor kitalált adatokat használnak.

## Licenc

[MIT](LICENSE) © 2026 [BimmerDock](https://bimmerdock.com)

Nem kapcsolódik a BMW AG-hez, és a BMW AG nem támogatja vagy hagyja jóvá. A BMW, ICOM, ISTA, E-Sys, EDIABAS, INPA, NCS
Expert, Tool32, WinKFP és ITool Radar nevek a jogtulajdonosaik védjegyei. Használata saját felelősségre történik; a program
„ahogy van” alapon, mindennemű garancia nélkül érhető el.

## Változások

- **0.4.1**: a naplók és az EDIABAS-mentések 30 napig maradnak meg (fájlonként az 5 legújabb mentés mindig),
  a régebbiek induláskor törlődnek
- **0.4.0**: parancscsatorna (named pipe) a többi BimmerDock-appnak: az E-Series ⇄ ISTA+ Switch a Linken
  keresztül foglalja és szabadítja fel az ICOM-ot, és ISTA+-ra váltás előtt felszabadítja
- **0.3.0**: a hálózat egyéb SLP-eszközei (SSS, OPS / OPPS, Radiohead, műhelyi gépek szolgáltatásai) az ICOM-ok alatt
  megjelennek; E-szériás módban az EDIABAS követi a lefoglalt ICOM-ot (cím, átállítás ICOM-ra, visszaállítás
  felszabadításkor); állapotfájl az E-Series ⇄ ISTA+ Switch 1.7.0-nak (élő ICOM-panel, ISTA+-figyelmeztetés)
- **0.2.0**: egy másik program foglalásánál a foglaló neve is látszik (*Foglalja: ISTA*), és nincs gomb ahhoz a foglaláshoz,
  amit csak az a program szabadíthat fel; a sajátként megjegyzett foglalás törlődik, ha az ICOM más foglalót nevez meg;
  diagnosztikai jelentés a *Beállítások → Hibaelhárítás* alatt; az utolsó 10 perc akkufeszültség-grafikonja; ikon az
  értesítési területen foglalás / felszabadítás menüvel (az ablak bezárása után ott fut tovább); Windows-értesítések
- **0.1.2**: a foglalás az ITool Radar `/nVm` címére megy (az ICOM saját `NvmUrl`-jében szereplő `/nVM`-re az ICOM Next 404-et ad); a kihúzott ICOM 20 másodperc után lekerül a listáról
- **0.1.1**: az ICOM Next valódi `bmw-vci` attribútumlistáját (vesszők nélkül) is helyesen olvassa, így a foglalás működik; csak az éppen érvényes gomb (Foglalás vagy Felszabadítás) látszik; a napló az ICOM-ok nyers attribútumlistáit is tartalmazza
- **0.1.0**: első előzetes: keresés, eszközkártyák autóval és akkuval, foglalás / felszabadítás, hálózat és tevékenység oldal
