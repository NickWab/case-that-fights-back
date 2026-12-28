using System.Net.NetworkInformation;
using System.Net.Sockets;
using QRCoder;

namespace Game.Api;

/// <summary>Prints where to point a phone on the same Wi-Fi.</summary>
public static class PhoneAddress
{
    public static void Print(int port, About about)
    {
        var addresses = Find();
        Console.WriteLine();
        Console.WriteLine("  THE CASE THAT FIGHTS BACK");
        Console.WriteLine($"  On this computer:  http://localhost:{port}");
        foreach (var address in addresses) Console.WriteLine($"  On your phone:     http://{address}:{port}");
        if (addresses.Count == 0)
            Console.WriteLine("  No network found. Connect this computer to Wi-Fi to play on your phone.");
        else
            Console.WriteLine(Qr($"http://{addresses[0]}:{port}"));
        Console.WriteLine(about.Suspects == SuspectsBy.Ai
            ? "  Suspects: played by AI, using your API key."
            : "  Suspects: following a script. The README shows how to turn on AI.");
        Console.WriteLine("  Your phone must be on the same Wi-Fi. Press Ctrl+C to stop; progress is saved.");
        Console.WriteLine();
    }

    /// <summary>Addresses on networks that lead somewhere, which leaves out most virtual adapters.</summary>
    private static List<string> Find() =>
    [
        .. NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
            .Select(n => n.GetIPProperties())
            .OrderByDescending(p => p.GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
            .SelectMany(p => p.UnicastAddresses.Select(a => a.Address)
                .Where(a => a.AddressFamily == AddressFamily.InterNetwork && !a.ToString().StartsWith("169.254."))
                .Select(a => (address: a.ToString(), routed: p.GatewayAddresses.Count > 0)))
            .GroupBy(x => x.routed).OrderByDescending(g => g.Key).Take(1)
            .SelectMany(g => g).Select(x => x.address).Distinct(),
    ];

    private static string Qr(string url)
    {
        using var data = QRCodeGenerator.GenerateQrCode(url, QRCodeGenerator.ECCLevel.L);
        return new AsciiQRCode(data).GetGraphicSmall();
    }
}
