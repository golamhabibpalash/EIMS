using System;

namespace SMS_App.Utilities.GeoRestriction
{
    /// <summary>
    /// Never checked by country: machine traffic such as the attendance devices (/iclock) and the
    /// attendance sync API, which must keep working whatever an address looks like.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, Inherited = true)]
    public sealed class GeoExemptAttribute : Attribute
    {
    }
}
