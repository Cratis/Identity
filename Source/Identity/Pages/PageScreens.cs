// Copyright (c) Cratis. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.

namespace Cratis.Identity.Pages;

/// <summary>The screens Identity renders. Each name is also the template file name ({name}.html).</summary>
internal static class PageScreens
{
    /// <summary>Consent to a resource, with tenant selection.</summary>
    public const string Consent = "consent";

    /// <summary>Identity-only consent (sign-in without a resource).</summary>
    public const string IdentityConsent = "identity-consent";

    /// <summary>Manual device code entry.</summary>
    public const string DeviceEntry = "device-entry";

    /// <summary>Review and approval of a device request.</summary>
    public const string DeviceReview = "device-review";

    /// <summary>An invalid or expired device code.</summary>
    public const string DeviceUnavailable = "device-unavailable";

    /// <summary>Too many device code attempts.</summary>
    public const string DeviceThrottled = "device-throttled";

    /// <summary>Device verification finished.</summary>
    public const string DeviceComplete = "device-complete";

    /// <summary>Confirmation of an end-session (logout) request.</summary>
    public const string EndSession = "end-session";

    /// <summary>The standalone sign-out form.</summary>
    public const string SignOut = "sign-out";

    /// <summary>Sign-out finished.</summary>
    public const string SignedOut = "signed-out";

    /// <summary>A refused request, such as an expired form.</summary>
    public const string Error = "error";

    /// <summary>Gets every screen name; the only template file names Identity will read.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        Consent, IdentityConsent, DeviceEntry, DeviceReview, DeviceUnavailable, DeviceThrottled, DeviceComplete, EndSession, SignOut, SignedOut, Error
    ];
}
