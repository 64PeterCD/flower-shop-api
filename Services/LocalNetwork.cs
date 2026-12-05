using System.Net;
using System.Net.Sockets;

namespace FlowerShop.Api.Services;

/// <summary>Nhận ra front-end được mở từ thiết bị trong mạng nội bộ (điện thoại cùng Wi-Fi với máy shop).</summary>
public static class LocalNetwork
{
    public static bool IsFrontendOrigin(string origin)
    {
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttp || uri.Port != 3000)
            return false;

        if (!IPAddress.TryParse(uri.Host, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
            return false;

        // Dải địa chỉ riêng: 10.x.x.x, 172.16-31.x.x, 192.168.x.x
        var b = ip.GetAddressBytes();
        return b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168);
    }
}
