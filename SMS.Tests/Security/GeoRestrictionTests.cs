using System;
using System.Net;
using Microsoft.AspNetCore.Http;
using SMS.BLL.Managers.GeoRestriction;
using SMS.Entities.Security;
using SMS_App.Utilities.GeoRestriction;
using Xunit;

namespace SMS.Tests.Security
{
    /// <summary>Country access: who is allowed, refused or limited, the settings checks, the sign-in throttle and the real client address.</summary>
    public class GeoRestrictionTests
    {
        private static readonly IPAddress Public = IPAddress.Parse("103.4.145.10");

        private static GeoRestrictionSetting On(GeoOtherCountriesMode mode = GeoOtherCountriesMode.BlockEverything, bool allowUnknown = true, string ips = null) => new()
        {
            IsEnabled = true,
            HomeCountries = "BD",
            AbroadCountries = "SA,AE",
            OtherCountriesMode = mode,
            AbroadSignInLimit = 5,
            AllowUnknown = allowUnknown,
            AllowedIps = ips
        };

        private static GeoVerdict Decide(GeoRestrictionSetting s, string country, bool signIn = false, IPAddress ip = null, bool loaded = true) =>
            GeoRestrictionRules.Decide(s, ip ?? Public, country, loaded, signIn);

        [Fact]
        public void Switched_off_checks_nothing()
        {
            var s = On(); s.IsEnabled = false;
            var v = Decide(s, "RU", signIn: true);
            Assert.False(v.IsBlocked);
            Assert.Equal(GeoCountrySource.NotChecked, v.Source);
            Assert.False(Decide(null, "RU").IsBlocked);
        }

        [Fact]
        public void Home_country_has_full_access_with_a_burst_limit_on_sign_in()
        {
            var v = Decide(On(), "bd", signIn: true);
            Assert.False(v.IsBlocked);
            Assert.Equal(GeoCountrySource.Home, v.Source);
            Assert.Equal("BD", v.Country);
            Assert.Equal(GeoRestrictionRules.HomeSignInLimit, v.SignInLimit);
            Assert.Equal(GeoRestrictionRules.HomeSignInWindowMinutes, v.SignInWindowMinutes);
        }

        [Fact]
        public void Abroad_country_is_allowed_with_a_tight_sign_in_limit()
        {
            var v = Decide(On(), "SA", signIn: true);
            Assert.False(v.IsBlocked);
            Assert.Equal(GeoCountrySource.Abroad, v.Source);
            Assert.Equal(5, v.SignInLimit);
            Assert.Equal(GeoRestrictionRules.AbroadSignInWindowMinutes, v.SignInWindowMinutes);
        }

        [Fact]
        public void Other_country_is_blocked_everywhere_by_default()
        {
            Assert.True(Decide(On(), "RU").IsBlocked);
            Assert.True(Decide(On(), "RU", signIn: true).IsBlocked);
        }

        [Fact]
        public void Block_sign_in_only_lets_other_countries_browse()
        {
            var s = On(GeoOtherCountriesMode.BlockSignInOnly);
            Assert.False(Decide(s, "RU").IsBlocked);
            Assert.True(Decide(s, "RU", signIn: true).IsBlocked);
        }

        [Fact]
        public void Unknown_location_is_limited_like_abroad_or_treated_as_other()
        {
            var allowed = Decide(On(allowUnknown: true), null, signIn: true);
            Assert.False(allowed.IsBlocked);
            Assert.Equal(GeoCountrySource.Unknown, allowed.Source);
            Assert.Equal(5, allowed.SignInLimit);

            Assert.True(Decide(On(allowUnknown: false), null).IsBlocked);
        }

        [Fact]
        public void Missing_country_database_never_blocks()
        {
            var v = Decide(On(allowUnknown: false), null, signIn: true, loaded: false);
            Assert.False(v.IsBlocked);
            Assert.Equal(GeoCountrySource.Unknown, v.Source);
        }

        [Theory]
        [InlineData("127.0.0.1")]
        [InlineData("::1")]
        [InlineData("10.1.2.3")]
        [InlineData("172.20.0.5")]
        [InlineData("192.168.1.9")]
        [InlineData("fd00::1")]
        public void Private_and_local_addresses_are_always_allowed(string ip)
        {
            var v = Decide(On(), "RU", signIn: true, ip: IPAddress.Parse(ip));
            Assert.False(v.IsBlocked);
            Assert.Equal(GeoCountrySource.AllowedIp, v.Source);
        }

        [Fact]
        public void Always_allowed_addresses_and_ranges_skip_the_country()
        {
            var s = On(ips: "203.0.113.7\n198.51.100.0/24, 2001:db8::/32");
            Assert.False(Decide(s, "RU", ip: IPAddress.Parse("203.0.113.7")).IsBlocked);
            Assert.False(Decide(s, "RU", ip: IPAddress.Parse("198.51.100.200")).IsBlocked);
            Assert.False(Decide(s, "RU", ip: IPAddress.Parse("2001:db8::5")).IsBlocked);
            Assert.True(Decide(s, "RU", ip: IPAddress.Parse("198.51.101.1")).IsBlocked);
        }

        [Theory]
        [InlineData("10.0.0.0", 8, "10.255.1.1", true)]
        [InlineData("172.16.0.0", 12, "172.31.0.1", true)]
        [InlineData("172.16.0.0", 12, "172.32.0.1", false)]
        [InlineData("203.0.113.0", 25, "203.0.113.127", true)]
        [InlineData("203.0.113.0", 25, "203.0.113.128", false)]
        [InlineData("2400:cb00::", 32, "2400:cb00:1::1", true)]
        [InlineData("2400:cb00::", 32, "10.0.0.1", false)]
        public void Range_matching(string network, int prefix, string address, bool expected) =>
            Assert.Equal(expected, GeoRestrictionRules.InRange(IPAddress.Parse(address), IPAddress.Parse(network), prefix));

        [Fact]
        public void Parsing_countries_normalises_and_reports_unknown_codes()
        {
            var codes = GeoRestrictionRules.ParseCountries(" bd, SA;sa  XX ", out var invalid);
            Assert.Equal(new[] { "BD", "SA" }, codes);
            Assert.Equal(new[] { "XX" }, invalid);
        }

        [Fact]
        public void Validation_cleans_the_lists_and_moves_home_countries_out_of_abroad()
        {
            var manager = new GeoRestrictionManager(null);
            var s = new GeoRestrictionSetting { IsEnabled = true, HomeCountries = "bd", AbroadCountries = "sa, BD ,ae", AbroadSignInLimit = 5, OtherCountriesMode = GeoOtherCountriesMode.BlockEverything };
            Assert.True(manager.Validate(s).Ok);
            Assert.Equal("BD", s.HomeCountries);
            Assert.Equal("SA,AE", s.AbroadCountries);
        }

        [Fact]
        public void Validation_refuses_bad_input()
        {
            var manager = new GeoRestrictionManager(null);
            GeoRestrictionSetting Good() => new() { IsEnabled = true, HomeCountries = "BD", AbroadSignInLimit = 5, OtherCountriesMode = GeoOtherCountriesMode.BlockEverything };

            var noHome = Good(); noHome.HomeCountries = "";
            Assert.Equal("Choose at least one full-access country.", manager.Validate(noHome).Error);

            var badCode = Good(); badCode.AbroadCountries = "SA,ZZ";
            var r = manager.Validate(badCode);
            Assert.False(r.Ok);
            Assert.Equal("ZZ", r.ErrorArgs[0]);

            var badIp = Good(); badIp.AllowedIps = "300.1.1.1";
            Assert.False(manager.Validate(badIp).Ok);

            var badLimit = Good(); badLimit.AbroadSignInLimit = 0;
            Assert.False(manager.Validate(badLimit).Ok);

            var badMode = Good(); badMode.OtherCountriesMode = (GeoOtherCountriesMode)9;
            Assert.False(manager.Validate(badMode).Ok);

            var off = Good(); off.IsEnabled = false; off.HomeCountries = "";
            Assert.True(manager.Validate(off).Ok); // switched off may be saved with an empty list
        }

        [Fact]
        public void Throttle_allows_the_limit_then_refuses_with_the_wait()
        {
            var throttle = new SignInThrottle();
            for (var i = 0; i < 5; i++)
                Assert.True(throttle.TryAcquire("t:a:1.2.3.4", 5, 15, out _));
            Assert.False(throttle.TryAcquire("t:a:1.2.3.4", 5, 15, out var wait));
            Assert.InRange(wait, TimeSpan.FromMinutes(14), TimeSpan.FromMinutes(15));
            Assert.True(throttle.TryAcquire("t:b:1.2.3.4", 5, 15, out _)); // another school or address has its own count
        }

        [Fact]
        public void Cloudflare_connections_use_the_visitor_address_others_cannot_fake_it()
        {
            var viaCloudflare = new DefaultHttpContext();
            viaCloudflare.Connection.RemoteIpAddress = IPAddress.Parse("172.68.10.20");
            viaCloudflare.Request.Headers["CF-Connecting-IP"] = "103.4.145.10";
            Assert.Equal(IPAddress.Parse("103.4.145.10"), ClientIpResolver.Resolve(viaCloudflare));

            var spoofed = new DefaultHttpContext();
            spoofed.Connection.RemoteIpAddress = IPAddress.Parse("45.10.20.30");
            spoofed.Request.Headers["CF-Connecting-IP"] = "103.4.145.10";
            Assert.Equal(IPAddress.Parse("45.10.20.30"), ClientIpResolver.Resolve(spoofed));
        }

        [Fact]
        public void Suggested_abroad_list_uses_known_codes_only()
        {
            GeoRestrictionRules.ParseCountries(GeoCountries.SuggestedAbroad, out var invalid);
            Assert.Empty(invalid);
            Assert.True(GeoCountries.IsKnown("BD"));
            Assert.Equal("Bangladesh", GeoCountries.NameOf("bd"));
        }
    }
}
