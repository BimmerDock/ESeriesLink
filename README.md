<p align="center">
  <img src="ESeriesLink/Assets/icon_256.png" width="112" alt="ESeries Link icon">
</p>

<h1 align="center">ESeries Link</h1>

<p align="center">
  <b>Find, check, reserve and release BMW ICOM and ICOM Next interfaces for the E-series tools, in a modern Windows 11 app.</b>
</p>

<p align="center">
  Made by <a href="https://bimmerdock.com"><b>BimmerDock</b></a> · <a href="https://bimmerdock.com">bimmerdock.com</a>
</p>

<p align="center">
  🇭🇺 <a href="README.hu.md">Magyar leírás / Hungarian README</a>
</p>

<p align="center">
  <a href="https://github.com/BimmerDock/ESeriesLink/releases/latest/download/ESeriesLink.exe"><b>⬇️ Download ESeriesLink.exe</b></a> · <a href="https://github.com/BimmerDock/ESeriesLink/releases">all releases</a>
</p>

<p align="center">
  <img src="docs/banner.png" alt="ESeries Link: an ICOM Next with the car's VIN and battery voltage, reserved for the E-series tools">
</p>

---

## Why

An ICOM is a network interface: before INPA, NCS Expert, Tool32 or WinKFP can talk to the car through it, the ICOM has to be
**reserved**, and when you are done it has to be **released**, or no other program or PC can use it. With the legacy
"Standard Tools" this is the job of the ITool Radar, an old Java program that shows one row per service and IP address,
does not recognise the ICOM Next's vehicle service and so never shows its VIN or battery voltage.

**ESeries Link** does the same job with one card per interface: what it is, where it is, whether it is free, which car is on
it and whether its battery is fit for coding.

> On F, G and newer series cars ISTA+, E-Sys and similar tools reserve the ICOM themselves; ESeries Link is for the E-series
> tools that rely on a reservation made beforehand.

## Features

<p align="center">
  <img src="docs/features.png" alt="ESeries Link features: finds every ICOM, reserve and release, battery guard, the car on the socket, EDIABAS follows, tray and notifications, works with the Switch, free and portable">
</p>

### The ICOM

- **Finds every ICOM** on the PC's networks within seconds and keeps the list live (a search round every 1.5 seconds), also
  for an ICOM that gets a new IP address after a restart.
- **One card per interface**: model, serial number, IP address, network adapter, MAC address, firmware, EDIABAS channels, and
  under *Details* every raw attribute the ICOM sends.
- **Reserve and release** with one click, compatible with the ITool Radar. A reservation of another program or PC is shown
  with the name of its holder when the ICOM Next tells it (e.g. *Reserved: ISTA*). The app remembers which reservations are
  yours, even after a restart.
- **Never forgets an ICOM reserved**: on exit it asks whether to release the ones you reserved (or always releases / keeps
  them, as you choose).

### The car

- **What is on the OBD socket**: VIN, battery voltage (KL30), ignition (KL15), DoIP, gateway.
- **Battery check** before coding, with a graph of the last 10 minutes, so a drop during coding or flashing is easy to see:

  | Battery | |
  |---|---|
  | 🟢 12.5 V or more | fit for coding |
  | 🟡 below 12.5 V | coding is risky, programming needs a charger |
  | 🔴 below 12.0 V | do not code or program, connect a charger first |

### EDIABAS and the Switch

- **EDIABAS follows the ICOM** (E-series mode only):
  - reserving an ICOM writes its address into EDIABAS (`Rplus.ini`, or `[XEthernet]` for ENET through the ICOM) and keeps it
    current;
  - if EDIABAS is set to Offline, K+DCAN or an ENET cable, the ICOM's card asks whether to switch it to ICOM (or does it
    every time, see *Settings*);
  - releasing the ICOM sets the previous interface back (Offline if there was none);
  - every change is backed up to `C:\ProgramData\BimmerDock\Backups` first.
- **Works with the [E-Series ⇄ ISTA+ Switch](https://github.com/BimmerDock/ESeriesSwitch)** ([details below](#with-the-e-series--ista-switch)).

### Around it

- **Notification area icon**: its dot shows the state at a glance (yours violet, free green, taken red, none grey); reserve,
  release and quit from its right-click menu. Closing the window keeps the app running there (can be turned off).
- **Windows notifications** when your ICOM stops answering, another program takes it over or frees it, or the battery
  falls below 12.0 V, also with the window in the background.
- **Network page**: which adapters are searched, virtual ones (VMware, VirtualBox, Hyper-V) left out unless you want them,
  addresses to ask directly for an ICOM behind a router or VPN, and a checklist for when an ICOM is not found.
- **Activity page**: what was found, reserved, released or went wrong, with copy and log files.
- **Other devices on the network**: SSS servers, OPS / OPPS interfaces, Radiohead heads and the PC services of workshop
  machines (SSH, VNC, LDAP…) are listed below the ICOMs, like in the ITool Radar (shown only, they cannot be reserved).
- **Diagnostic report** (*Settings → Troubleshooting*): one text file with everything needed when something does not work.
- **English and Hungarian**, light and dark theme, update notification, a single portable `.exe`, no Java, no installation,
  no administrator rights.

## Screenshots

| The ICOM is yours, the car is fit for coding | Low battery, and EDIABAS not set to ICOM yet |
|---|---|
| <img src="docs/interfaces.png" alt="Two ICOM Next interfaces in the dark theme, the first one reserved by you"> | <img src="docs/ediabas.png" alt="A red battery warning and the question whether to switch EDIABAS to ICOM"> |

| Reserved by ISTA, and the other devices | Where it searches, and what to check |
|---|---|
| <img src="docs/reserved.png" alt="An ICOM reserved by ISTA with a low battery warning, and a workshop server below it"> | <img src="docs/network.png" alt="The Network page with the adapters and the checklist"> |

| What happened, and when | Settings |
|---|---|
| <img src="docs/activity.png" alt="The Activity page: found, reserved, EDIABAS address written"> | <img src="docs/settings.png" alt="The settings: language, theme, notifications, closing, EDIABAS"> |

> The pictures show simulated ICOMs. The VINs, serial numbers and MAC addresses in them are made up.

## Requirements

- Windows 10 or 11, 64-bit.
- A BMW ICOM Next, or an original ICOM (A/B/C), connected by network cable or Wi-Fi.

> Support for the original ICOM (A/B/C) follows the same protocol but has not been tested on a real device yet. Reports are
> welcome: a diagnostic report from *Settings → Troubleshooting* shows what your ICOM sends.

## Download and usage

1. Download [`ESeriesLink.exe`](https://github.com/BimmerDock/ESeriesLink/releases/latest/download/ESeriesLink.exe) from the [latest release](https://github.com/BimmerDock/ESeriesLink/releases/latest) and start it.
2. Connect the ICOM to the car and to the PC. Within about a minute Windows gives the adapter an automatic 169.254.x.x
   address and the ICOM appears.
3. Check the battery voltage, then click **Reserve**.
4. Start INPA, NCS Expert, Tool32 or WinKFP.
5. When you are done, click **Release** (or let the app do it when it closes).

> **Windows SmartScreen** may warn you on the first start because the exe is not code-signed. Click *More info* → *Run anyway*.

## With the E-Series ⇄ ISTA+ Switch

The [E-Series ⇄ ISTA+ Switch](https://github.com/BimmerDock/ESeriesSwitch) changes one PC between the old E-series tools and
ISTA+. When both apps run:

| | From |
|---|---|
| The Switch shows your ICOM, its reservation and the battery live, and writes the reserved ICOM's address with one click | Switch 1.7.0 |
| It warns before switching to ISTA+ while the Link still holds the ICOM | Switch 1.7.0 |
| It reserves and releases the ICOM through the Link, also before switching to ISTA+ | Switch 1.8.0, Link 0.4.0 |

The Link writes what it sees into `C:\ProgramData\BimmerDock\link-state.json`. Every request of the Switch is logged on the
*Activity* page with who asked, and only your own Windows user can send them. Both apps change EDIABAS with the same code
([BimmerDock.Common](https://github.com/BimmerDock/BimmerDock.Common)).

## How it works

- **Search**: SLP version 2 (RFC 2608), like the ITool Radar. A *service type request* goes to the multicast group
  `239.255.255.253` and the subnet broadcast on UDP port 427 of every adapter; every answering device is then asked for the
  attributes of its services.
- **Services**: `bmw-vci` is the reservation (nVM) service with the EDIABAS channels; `ivm.connector` (ICOM Next) or
  `ivm.agent` (ICOM) is the vehicle service with the VIN, the voltages and the firmware. The two are shown as one interface,
  matched by MAC address.
- **Reservation**: an HTTP `POST` to the ICOM's nVM service (TCP port 5302) with the same request the ITool Radar sends
  (owner `EXPERT`), so either program can release a reservation of the other. A reservation of ISTA or E-Sys can only be
  released there.
- Settings and log files are in `%LOCALAPPDATA%\ESeriesLink`. Logs older than 30 days are removed when the app starts, and so
  are EDIABAS backups older than 30 days (the newest 5 of every file are always kept).

## The other BimmerDock apps

- [E-Series ⇄ ISTA+ Switch](https://github.com/BimmerDock/ESeriesSwitch): one click between the legacy E-series tools and ISTA+.
- [ESeries Wiring](https://github.com/BimmerDock/ESeriesWiring): the wiring diagrams of your own BMW WDS, fast and searchable.

## Development

```
ESeriesLink.Core        SLP client, ICOM model, nVM client (net10.0, no Windows dependency)
ESeriesLink             WPF app (.NET 10, Fluent theme)
ESeriesLink.Simulator   a simulated ICOM Next / ICOM on the local network, for work without a device
ESeriesLink.Tests       xUnit tests, including discovery and reservation against the simulator
```

```powershell
dotnet test ESeriesLink.Tests/ESeriesLink.Tests.csproj
dotnet run --project ESeriesLink.Simulator -- --help
dotnet run --project ESeriesLink
```

The simulator answers the search like a real ICOM Next (or `--legacy`: an original ICOM) and accepts reservations; keys
change its state while it runs (car on/off, ignition, voltage, a reservation by "ISTA").

> Never commit traces, screenshots or attribute dumps of real cars or devices: they contain VINs, serial numbers and MAC
> addresses. The tests and the simulator use invented ones.

## License

[MIT](LICENSE) © 2026 [BimmerDock](https://bimmerdock.com)

Not affiliated with, endorsed or supported by BMW AG. BMW, ICOM, ISTA, E-Sys, EDIABAS, INPA, NCS Expert, Tool32, WinKFP and
ITool Radar are trademarks of their respective owners. Use at your own risk; the software is provided "as is", without
warranty of any kind.

## Changelog

- **0.4.1**: logs and EDIABAS backups are kept 30 days (the newest 5 backups of every file always), older
  ones are removed at start
- **0.4.0**: command pipe for the other BimmerDock apps: the E-Series ⇄ ISTA+ Switch reserves and releases
  the ICOM through the Link, and releases it before switching to ISTA+
- **0.3.0**: other SLP devices of the network (SSS, OPS / OPPS, Radiohead, workshop PC services) are listed below the
  ICOMs; EDIABAS follows the reserved ICOM in E-series mode (address, switch to ICOM, restore on release); a state file for
  the E-Series ⇄ ISTA+ Switch 1.7.0 (live ICOM panel, ISTA+ warning)
- **0.2.0**: the holder of another program's reservation is shown (*Reserved: ISTA*), with no button for a reservation only
  that program can release; a reservation remembered as yours is dropped when the ICOM names another holder; diagnostic report
  under *Settings → Troubleshooting*; battery voltage graph of the last 10 minutes; notification area icon with a
  reserve / release menu (closing the window keeps the app running there); Windows notifications
- **0.1.2**: reservations go to the ITool Radar's `/nVm` path (the ICOM Next answers 404 on the `/nVM` of its own `NvmUrl`); an unplugged ICOM leaves the list after 20 seconds
- **0.1.1**: reads the ICOM Next's real `bmw-vci` attribute list (without commas), so reserving works; only the button that applies (Reserve or Release) is shown; the log holds the raw attribute lists of the ICOMs
- **0.1.0**: first preview: discovery, device cards with car and battery, reserve / release, network and activity pages
