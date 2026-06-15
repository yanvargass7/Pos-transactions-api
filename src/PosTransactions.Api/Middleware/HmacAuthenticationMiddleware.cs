using System.Security.Cryptography;
using System.Text;

namespace PosTransactions.Api.Middleware
{
    public sealed class HmacAuthenticationMiddleware
    {
        private const string SignatureHeader = "X-Signature";
        private const string TimestampHeader = "X-Timestamp";
        private static readonly TimeSpan AllowedClockSkew = TimeSpan.FromMinutes(5);

        private readonly RequestDelegate _next;
        private readonly IConfiguration _configuration;

        public HmacAuthenticationMiddleware(
            RequestDelegate next,
            IConfiguration configuration)
        {
            _next = next;
            _configuration = configuration;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (context.Request.Path.StartsWithSegments("/swagger"))
            {
                await _next(context);
                return;
            }

            if (!context.Request.Headers.TryGetValue(SignatureHeader, out var receivedSignature) ||
                !context.Request.Headers.TryGetValue(TimestampHeader, out var receivedTimestamp))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { message = "Missing HMAC headers." });
                return;
            }

            if (!DateTimeOffset.TryParse(receivedTimestamp, out var timestamp))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { message = "Invalid timestamp." });
                return;
            }

            if (timestamp > DateTimeOffset.UtcNow.Add(AllowedClockSkew) ||
                timestamp < DateTimeOffset.UtcNow.Subtract(AllowedClockSkew))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { message = "Expired timestamp." });
                return;
            }

            context.Request.EnableBuffering();

            using var reader = new StreamReader(
                context.Request.Body,
                Encoding.UTF8,
                leaveOpen: true);

            var body = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;

            var secret = _configuration["Security:HmacSecret"];

            if (string.IsNullOrWhiteSpace(secret))
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsJsonAsync(new { message = "HMAC secret not configured." });
                return;
            }

            var payload = $"{receivedTimestamp}.{body}";
            var expectedSignature = ComputeHmacSha256(payload, secret);
            var receivedSignatureValue = receivedSignature.ToString();

            if (!IsValidSha256HexSignature(receivedSignatureValue))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { message = "Invalid signature." });
                return;
            }

            if (!CryptographicOperations.FixedTimeEquals(
                    Convert.FromHexString(expectedSignature),
                    Convert.FromHexString(receivedSignatureValue)))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { message = "Invalid signature." });
                return;
            }

            await _next(context);
        }

        private static string ComputeHmacSha256(string payload, string secret)
        {
            var keyBytes = Encoding.UTF8.GetBytes(secret);
            var payloadBytes = Encoding.UTF8.GetBytes(payload);

            using var hmac = new HMACSHA256(keyBytes);
            var hash = hmac.ComputeHash(payloadBytes);

            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        private static bool IsValidSha256HexSignature(string signature)
        {
            const int Sha256HexLength = 64;

            return signature.Length == Sha256HexLength &&
                   signature.All(Uri.IsHexDigit);
        }
    }
}
