using SMS.Entities.Security;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;

namespace SMS.BLL.Managers.GeoRestriction
{
    /// <summary>
    /// The pure country-access rules: parsing the country and IP lists, and deciding one request.
    /// <list type="bullet">
    /// <item>Full-access countries: everything; sign-in limited only against bursts (<see cref="HomeSignInLimit"/> a minute).</item>
    /// <item>Abroad countries: everything, but only a few sign-in attempts per address per 15 minutes.</item>
    /// <item>Unknown location: like abroad when allowed, otherwise like other countries.</item>
    /// <item>Other countries: refused everywhere, or only at sign-in.</item>
    /// <item>Always-allowed and private / local addresses are never refused.</item>
    /// </list>
    /// </summary>
    public static class GeoRestrictionRules
    {
        /// <summary>Sign-in attempts a full-access address may make per minute (a school's Wi-Fi shares one address).</summary>
        public const int HomeSignInLimit = 20;
        public const int HomeSignInWindowMinutes = 1;
        public const int AbroadSignInWindowMinutes = 15;

        /// <summary>
        /// Splits "bd, SA;ae" into distinct upper-case codes. Unknown codes are returned in
        /// <paramref name="invalid"/>.
        /// </summary>
        public static List<string> ParseCountries(string value, out List<string> invalid)
        {
            invalid = new List<string>();
            var codes = new List<string>();
            foreach (var part in (value ?? "").Split(new[] { ',', ';', ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var code = part.Trim().ToUpperInvariant();
                if (!GeoCountries.IsKnown(code)) { if (!invalid.Contains(part.Trim())) invalid.Add(part.Trim()); continue; }
                if (!codes.Contains(code)) codes.Add(code);
            }
            return codes;
        }

        public static string JoinCountries(IEnumerable<string> codes) => string.Join(",", codes);

        /// <summary>Parses one address ("103.4.5.6") or range ("103.4.0.0/16", "2400:cb00::/32").</summary>
        public static bool TryParseRange(string value, out IPAddress network, out int prefix)
        {
            network = null;
            prefix = 0;
            var text = (value ?? "").Trim();
            if (text.Length == 0) return false;
            var slash = text.IndexOf('/');
            var addressPart = slash < 0 ? text : text[..slash];
            if (!IPAddress.TryParse(addressPart, out var address)) return false;
            if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
            var max = address.AddressFamily == AddressFamily.InterNetwork ? 32 : 128;
            if (slash < 0) prefix = max;
            else if (!int.TryParse(text[(slash + 1)..], out prefix) || prefix < 0 || prefix > max) return false;
            network = address;
            return true;
        }

        /// <summary>Splits the always-allowed list (one per line, or comma separated); bad entries go to <paramref name="invalid"/>.</summary>
        public static List<(IPAddress Network, int Prefix)> ParseRanges(string value, out List<string> invalid)
        {
            invalid = new List<string>();
            var ranges = new List<(IPAddress, int)>();
            foreach (var part in (value ?? "").Split(new[] { ',', ';', ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (TryParseRange(part, out var network, out var prefix)) ranges.Add((network, prefix));
                else invalid.Add(part.Trim());
            }
            return ranges;
        }

        public static bool InRange(IPAddress address, IPAddress network, int prefix)
        {
            if (address == null || network == null) return false;
            if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
            if (address.AddressFamily != network.AddressFamily) return false;
            var a = address.GetAddressBytes();
            var n = network.GetAddressBytes();
            var whole = prefix / 8;
            for (var i = 0; i < whole; i++)
                if (a[i] != n[i]) return false;
            var rest = prefix % 8;
            if (rest == 0) return true;
            var mask = (byte)(0xFF << (8 - rest));
            return (a[whole] & mask) == (n[whole] & mask);
        }

        /// <summary>Loopback, private (10/8, 172.16/12, 192.168/16, fc00::/7) and link-local addresses: never located, never refused.</summary>
        public static bool IsPrivate(IPAddress address)
        {
            if (address == null) return false;
            if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();
            if (IPAddress.IsLoopback(address)) return true;
            if (address.AddressFamily == AddressFamily.InterNetwork)
            {
                var b = address.GetAddressBytes();
                return b[0] == 10
                    || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                    || (b[0] == 192 && b[1] == 168)
                    || (b[0] == 169 && b[1] == 254)
                    || (b[0] == 100 && b[1] >= 64 && b[1] <= 127); // carrier-grade NAT
            }
            if (address.IsIPv6LinkLocal || address.IsIPv6SiteLocal) return true;
            var first = address.GetAddressBytes()[0];
            return (first & 0xFE) == 0xFC; // unique local fc00::/7
        }

        /// <summary>
        /// Decides one request.
        /// </summary>
        /// <param name="setting">The school's settings (null = switched off).</param>
        /// <param name="address">The visitor's address.</param>
        /// <param name="country">ISO code of the address, or null when not known.</param>
        /// <param name="databaseLoaded">False while the country database is missing: then nothing is refused.</param>
        /// <param name="isSignIn">The request is a sign-in, registration or password-reset attempt.</param>
        public static GeoVerdict Decide(GeoRestrictionSetting setting, IPAddress address, string country, bool databaseLoaded, bool isSignIn)
        {
            if (setting == null || !setting.IsEnabled) return GeoVerdict.NotChecked;

            if (address == null || IsPrivate(address)
                || ParseRanges(setting.AllowedIps, out _).Any(r => InRange(address, r.Network, r.Prefix)))
                return Allow(GeoCountrySource.AllowedIp, country, HomeSignInLimit, HomeSignInWindowMinutes);

            var code = string.IsNullOrWhiteSpace(country) ? null : country.Trim().ToUpperInvariant();
            var abroadLimit = Math.Clamp(setting.AbroadSignInLimit, 1, 50);

            // Fail open: a missing country database must never lock a school out.
            if (!databaseLoaded) return Allow(GeoCountrySource.Unknown, null, HomeSignInLimit, HomeSignInWindowMinutes);

            if (code == null)
                return setting.AllowUnknown
                    ? Allow(GeoCountrySource.Unknown, null, abroadLimit, AbroadSignInWindowMinutes)
                    : Other(setting, GeoCountrySource.Unknown, null, isSignIn);

            if (ParseCountries(setting.HomeCountries, out _).Contains(code))
                return Allow(GeoCountrySource.Home, code, HomeSignInLimit, HomeSignInWindowMinutes);
            if (ParseCountries(setting.AbroadCountries, out _).Contains(code))
                return Allow(GeoCountrySource.Abroad, code, abroadLimit, AbroadSignInWindowMinutes);
            return Other(setting, GeoCountrySource.Other, code, isSignIn);
        }

        private static GeoVerdict Other(GeoRestrictionSetting setting, GeoCountrySource source, string code, bool isSignIn) =>
            setting.OtherCountriesMode == GeoOtherCountriesMode.BlockSignInOnly && !isSignIn
                ? new GeoVerdict { Access = GeoAccess.Allow, Source = source, Country = code }
                : new GeoVerdict { Access = GeoAccess.Block, Source = source, Country = code };

        private static GeoVerdict Allow(GeoCountrySource source, string code, int limit, int windowMinutes) => new()
        {
            Access = GeoAccess.Allow,
            Source = source,
            Country = string.IsNullOrWhiteSpace(code) ? null : code.Trim().ToUpperInvariant(),
            SignInLimit = limit,
            SignInWindowMinutes = windowMinutes
        };
    }
}
