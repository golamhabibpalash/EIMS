using System;
using System.Collections.Generic;

namespace SMS_App.Areas.API.Models;

/// <summary>Credentials posted by the mobile app to <c>POST /API/Auth/login</c>.</summary>
public class LoginRequestDto
{
    public string UserName { get; set; }
    public string Password { get; set; }

    /// <summary>
    /// The 6-digit authenticator-app code (or a recovery code) for a login with two-step sign-in. Send the
    /// login without it first; a <c>401</c> with <c>requiresTwoFactor: true</c> means ask for it and send again.
    /// </summary>
    public string Code { get; set; }
}

/// <summary>Body of <c>POST /API/Auth/refresh</c>.</summary>
public class RefreshRequestDto
{
    public string RefreshToken { get; set; }
}

/// <summary>
/// Body of <c>POST /API/Auth/forgot-password</c>: who to reset and how to
/// deliver the one-time code (<c>Channel</c> is "sms" or "email").
/// </summary>
public class ForgotPasswordRequestDto
{
    public string UserName { get; set; }
    public string Channel { get; set; }
}

/// <summary>Body of <c>POST /API/Auth/reset-password</c>.</summary>
public class ResetPasswordRequestDto
{
    public string UserName { get; set; }
    public string Otp { get; set; }
    public string NewPassword { get; set; }
}

public class TokensDto
{
    public string AccessToken { get; set; }
    public string RefreshToken { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}

/// <summary>
/// Lean user projection for the mobile client — NOT a Razor ViewModel.
/// <see cref="Permissions"/> carries the same claim strings EIMS uses
/// server-side (e.g. "View Academic Class") so the app can gate UI, while the
/// server remains the real authority.
/// </summary>
public class UserProfileDto
{
    public string Id { get; set; }
    public string UserName { get; set; }
    public string DisplayName { get; set; }
    public string Email { get; set; }
    public string PhoneNumber { get; set; }
    public string Designation { get; set; }
    public string PhotoUrl { get; set; }
    public List<string> Roles { get; set; } = new();
    public List<string> Permissions { get; set; } = new();
}

public class AuthResultDto
{
    public TokensDto Tokens { get; set; }
    public UserProfileDto User { get; set; }
}
