using System.Net.NetworkInformation;
using System.Net.Sockets;
using QRCoder;

namespace Game.Api;

/// <summary>Prints where to point a phone on the same Wi-Fi.</summary>
public static class PhoneAddress
{
    public static void Print(int port, About about)
    {
        // Tailscale hands out addresses from 100.64.0.0/10 on its own adapter, which reaches this computer from anywhere.
        var all = Find();
        var addresses = all.Where(a => !IsTailscale(a)).ToList();
        var away = all.FirstOrDefault(IsTailscale);
        Console.WriteLine();
        Console.WriteLine("  THE CASE THAT FIGHTS BACK");
        Console.WriteLine($"  On this computer:  http://localhost:{port}");
        foreach (var address in addresses) Console.WriteLine($"  On your phone:     http://{address}:{port}");
        if (away is not null) Console.WriteLine($"  Away from home:    http://{away}:{port}   (phone needs Tailscale switched on)");
        if (all.Count == 0)
            Console.WriteLine("  No network found. Connect this computer to Wi-Fi to play on your phone.");
        else
            // The Tailscale address works at home as well, so it is the better one to keep on the phone.
            Console.WriteLine(Qr($"http://{away ?? addresses[0]}:{port}"));
        Console.WriteLine(about.Suspects == SuspectsBy.Ai
            ? "  Suspects: played by AI, using your API key."
            : "  Suspects: following a script. The README shows how to turn on AI.");
        Console.WriteLine(away is null
            ? "  Your phone must be on the same Wi-Fi. To play away from home, see the README."
            : "  This computer must stay on, with this window open.");
        Console.WriteLine("  Press Ctrl+C to stop; progress is saved.");
        Console.WriteLine();
    }

    public static bool IsTailscale(string address) =>
        address.Split('.') is ["100", var second, _, _] && int.TryParse(second, out var n) && n is >= 64 and <= 127;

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
            // Tailscale's adapter has no gateway of its own, so it is kept whichever group wins.
            .GroupBy(x => x.routed || IsTailscale(x.address)).OrderByDescending(g => g.Key).Take(1)
            .SelectMany(g => g).Select(x => x.address).Distinct(),
    ];

    private static string Qr(string url)
    {
        using var data = QRCodeGenerator.GenerateQrCode(url, QRCodeGenerator.ECCLevel.L);
        return new AsciiQRCode(data).GetGraphicSmall();
    }
}
