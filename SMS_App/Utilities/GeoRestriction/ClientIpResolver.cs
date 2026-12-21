using Microsoft.AspNetCore.Http;
using SMS.BLL.Managers.GeoRestriction;
using System.Linq;
using System.Net;

namespace SMS_App.Utilities.GeoRestriction
{
    /// <summary>
    /// The visitor's real address. Behind nginx it is already restored by UseForwardedHeaders; behind
    /// Cloudflare (e.g. a site whose DNS is proxied) the connection comes from Cloudflare, so the
    /// address in CF-Connecting-IP is used, but only when the connection really is from Cloudflare,
    /// because anyone can send that header.
    /// </summary>
    public static class ClientIpResolver
    {
        // https://www.cloudflare.com/ips/ (stable for years; update here if Cloudflare adds ranges).
        private static readonly (IPAddress Network, int Prefix)[] Cloudflare = GeoRestrictionRules.ParseRanges(
            "173.245.48.0/20 103.21.244.0/22 103.22.200.0/22 103.31.4.0/22 141.101.64.0/18 108.162.192.0/18 " +
            "190.93.240.0/20 188.114.96.0/20 197.234.240.0/22 198.41.128.0/17 162.158.0.0/15 104.16.0.0/13 " +
            "104.24.0.0/14 172.64.0.0/13 131.0.72.0/22 2400:cb00::/32 2606:4700::/32 2803:f800::/32 " +
            "2405:b500::/32 2405:8100::/32 2a06:98c0::/29 2c0f:f248::/32", out _).ToArray();

        public static IPAddress Resolve(HttpContext context)
        {
            var remote = context.Connection.RemoteIpAddress;
            if (remote != null && remote.IsIPv4MappedToIPv6) remote = remote.MapToIPv4();
            if (remote != null && IsCloudflare(remote)
                && IPAddress.TryParse(context.Request.Headers["CF-Connecting-IP"].ToString().Trim(), out var real))
                return real.IsIPv4MappedToIPv6 ? real.MapToIPv4() : real;
            return remote;
        }

        public static bool IsCloudflare(IPAddress address) =>
            Cloudflare.Any(r => GeoRestrictionRules.InRange(address, r.Network, r.Prefix));
    }
}
