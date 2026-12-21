using System;

namespace SMS_App.Utilities.GeoRestriction
{
    /// <summary>
    /// Marks an action that tries a password or a code (sign-in, registration, password reset, OTP).
    /// The country check limits how often one address may call it, and refuses it from other countries
    /// even when those may browse the site.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, Inherited = true)]
    public sealed class SignInEndpointAttribute : Attribute
    {
    }
}
