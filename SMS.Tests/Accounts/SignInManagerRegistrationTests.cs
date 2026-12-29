using System;
using System.IO;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using SMS.Entities;
using SMS_App.Utilities.Accounts;
using Xunit;

namespace SMS.Tests.Accounts
{
    /// <summary>
    /// AddDefaultUI() registers Identity's plain SignInManager again and the last registration wins, so
    /// AppSignInManager (inactive accounts, the school's two-step sign-in setting) must be added after it.
    /// It was once added before, and silently never ran.
    /// </summary>
    public class SignInManagerRegistrationTests
    {
        [Fact]
        public void AddDefaultUI_replaces_a_sign_in_manager_added_before_it()
        {
            // Documents the trap itself: the later registration is the one resolved.
            var services = new ServiceCollection();
            services.AddIdentityCore<ApplicationUser>()
                .AddSignInManager<AppSignInManager>()
                .AddSignInManager();
            var last = services[services.Count - 1];
            Assert.Equal(typeof(SignInManager<ApplicationUser>), last.ServiceType);
            Assert.Equal(typeof(SignInManager<ApplicationUser>), last.ImplementationType);
        }

        [Fact]
        public void Program_adds_AppSignInManager_after_AddDefaultUI()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "SMS_App", "Program.cs"))) dir = dir.Parent;
            Assert.NotNull(dir);
            var program = File.ReadAllText(Path.Combine(dir.FullName, "SMS_App", "Program.cs"));

            var ui = program.IndexOf(".AddDefaultUI()", StringComparison.Ordinal);
            var custom = program.IndexOf(".AddSignInManager<SMS_App.Utilities.Accounts.AppSignInManager>()", StringComparison.Ordinal);
            Assert.True(ui > 0, "AddDefaultUI() not found in Program.cs");
            Assert.True(custom > ui, "AppSignInManager must be registered after AddDefaultUI(), or the plain SignInManager is used.");
        }
    }
}
