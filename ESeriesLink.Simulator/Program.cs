using System.Globalization;
using System.Net;
using ESeriesLink.Simulator;

// ESeriesLink.Simulator [--legacy | --workshop | --opps] [--no-car] [--reserved] [--bind <ip>] [--slp-port <n>] [--http-port <n>] [--volts <12.4>]
// Runs a pretend ICOM on this PC, so that ESeries Link finds it on any adapter without a real ICOM.
string? Arg(string name) => args.SkipWhile(a => a != name).Skip(1).FirstOrDefault();
bool Flag(string name) => args.Contains(name);

if (Flag("--help") || Flag("-h"))
{
    Console.WriteLine("""
        ESeries Link ICOM simulator

          --legacy           an old ICOM (ivm.agent) instead of an ICOM Next
          --workshop         a BMW workshop server (SSS with SSH, VNC, SUSE update) instead of an ICOM
          --opps             an OPPS interface instead of an ICOM
          --no-car           no car connected (no VIN, 0 V)
          --reserved         start reserved by somebody else (ISTA)
          --volts <v>        battery voltage, e.g. 12.1
          --bind <ip>        listen on one address only (default: all)
          --slp-port <n>     SLP port (default 427)
          --http-port <n>    nVM port (default 5302)

        Keys while running: R reserve as ISTA / release, C car on/off, I ignition on/off, + / - voltage, Q quit
        """);
    return;
}

var options = new SimulatedIcomOptions
{
    Model = Flag("--workshop") ? SimulatedModel.Workshop
        : Flag("--opps") ? SimulatedModel.Opps
        : Flag("--legacy") ? SimulatedModel.IcomLegacy
        : SimulatedModel.IcomNext,
    BindAddress = Arg("--bind") is { } bind ? IPAddress.Parse(bind) : IPAddress.Any,
    SlpPort = Arg("--slp-port") is { } slp ? int.Parse(slp, CultureInfo.InvariantCulture) : 427,
    HttpPort = Arg("--http-port") is { } port ? int.Parse(port, CultureInfo.InvariantCulture) : 5302,
    Vin = Flag("--no-car") ? null : "WBA00000000000001",
    BatteryMillivolts = Arg("--volts") is { } volts ? (int)(double.Parse(volts, CultureInfo.InvariantCulture) * 1000) : 12560,
};

using var icom = new SimulatedIcom(options);
icom.Log += line => Console.WriteLine($"{DateTime.Now:HH:mm:ss} {line}");
if (Flag("--reserved"))
    icom.ReserveAsOther();

Console.WriteLine($"Simulated {options.Model} {options.Serial} – SLP on UDP {icom.SlpPort}, nVM on http://*:{icom.HttpPort}/nVm");
Console.WriteLine("Keys: R reserve as ISTA / release, C car on/off, I ignition, + / - voltage, Q quit");

// Keys from the console, or the same characters piped in (scripted tests: e.g. "----" lowers the battery in steps)
if (Console.IsInputRedirected)
{
    int c;
    while ((c = Console.In.Read()) >= 0)
    {
        if (!Handle((char)c))
            return;
    }
    await Task.Delay(Timeout.Infinite);
    return;
}

while (Handle(Console.ReadKey(intercept: true).KeyChar))
{
}

bool Handle(char key)
{
    switch (char.ToUpperInvariant(key))
    {
        case 'Q':
            return false;
        case 'R':
            if (icom.IsAllocated)
                icom.ReleaseAll();
            else
                icom.ReserveAsOther();
            Console.WriteLine(icom.IsAllocated ? "Reserved by ISTA" : "Free");
            break;
        case 'C':
            icom.Vin = icom.Vin == null ? "WBA00000000000001" : null;
            icom.BatteryMillivolts = icom.Vin == null ? 0 : 12560;
            Console.WriteLine(icom.Vin == null ? "Car disconnected" : "Car connected");
            break;
        case 'I':
            icom.IgnitionOn = !icom.IgnitionOn;
            Console.WriteLine(icom.IgnitionOn ? "Ignition on" : "Ignition off");
            break;
        case '+' or '=':
            icom.BatteryMillivolts += 200;
            Console.WriteLine($"Battery {icom.BatteryMillivolts / 1000.0:0.00} V");
            break;
        case '-' or '_':
            icom.BatteryMillivolts = Math.Max(0, icom.BatteryMillivolts - 200);
            Console.WriteLine($"Battery {icom.BatteryMillivolts / 1000.0:0.00} V");
            break;
    }
    return true;
}
