using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace CyberLabAI.API.Security;

/// <summary>
/// Manages Secure, HttpOnly, SameSite refresh cookies and double-submit CSRF tokens for browser clients.
/// </summary>
public static class AuthCookieManager
{
    public const string RefreshTokenCookieName = "__Host-CyberLab.RefreshToken";
    public const string CsrfCookieName = "XSRF-TOKEN";
    public const string CsrfHeaderName = "X-CSRF-TOKEN";
    public const string ClientTypeHeaderName = "X-Client-Type";

    public static bool IsMobileClient(HttpRequest request)
    {
        if (request.Headers.TryGetValue(ClientTypeHeaderName, out var values))
        {
            return string.Equals(values.ToString().Trim(), "mobile", StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }

    public static void SetAuthCookies(
        HttpResponse response,
        string rawRefreshToken,
        DateTime refreshExpiresAtUtc)
    {
        response.Cookies.Append(RefreshTokenCookieName, rawRefreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            IsEssential = true,
            Expires = new DateTimeOffset(refreshExpiresAtUtc, TimeSpan.Zero)
        });

        var csrfToken = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        response.Cookies.Append(CsrfCookieName, csrfToken, new CookieOptions
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            IsEssential = true,
            Expires = new DateTimeOffset(refreshExpiresAtUtc, TimeSpan.Zero)
        });
    }

    public static void ClearAuthCookies(HttpResponse response)
    {
        var expiredOptions = new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            Expires = DateTimeOffset.UnixEpoch
        };

        response.Cookies.Delete(RefreshTokenCookieName, expiredOptions);
        response.Cookies.Delete(CsrfCookieName, new CookieOptions
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            Expires = DateTimeOffset.UnixEpoch
        });
    }

    public static bool ValidateCsrfToken(HttpRequest request)
    {
        if (!request.Cookies.TryGetValue(CsrfCookieName, out var cookieToken) ||
            string.IsNullOrWhiteSpace(cookieToken))
        {
            return false;
        }

        if (!request.Headers.TryGetValue(CsrfHeaderName, out var headerValues))
        {
            return false;
        }

        var headerToken = headerValues.ToString();
        if (string.IsNullOrWhiteSpace(headerToken))
        {
            return false;
        }

        var cookieBytes = System.Text.Encoding.UTF8.GetBytes(cookieToken);
        var headerBytes = System.Text.Encoding.UTF8.GetBytes(headerToken);

        return cookieBytes.Length == headerBytes.Length &&
               CryptographicOperations.FixedTimeEquals(cookieBytes, headerBytes);
    }
}
