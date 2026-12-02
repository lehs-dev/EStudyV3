using System.Net;
using System.Net.Mail;
using EStudy.Application.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace EStudy.Infrastructure.Identity;

internal sealed class SmtpConfirmationDelivery(IConfiguration config, IHostEnvironment environment,
    ILogger<SmtpConfirmationDelivery> logger) : IConfirmationDelivery
{
    public async Task SendAsync(EmailConfirmation confirmation, CancellationToken ct)
    {
        // No request Host header, credentials, token, recipient or SMTP exception text in logs.
        var origin = new Uri(config["Email:PublicOrigin"] ?? throw new InvalidOperationException("Email public origin is required."));
        if (origin.Scheme != "https" && !(environment.IsDevelopment() && origin.Scheme == "http" && origin.IsLoopback))
            throw new InvalidOperationException("Email public origin must use HTTPS.");
        if (origin.AbsolutePath != "/" || !string.IsNullOrEmpty(origin.Query) || !string.IsNullOrEmpty(origin.Fragment) || !string.IsNullOrEmpty(origin.UserInfo))
            throw new InvalidOperationException("Email public origin must be an origin, not a route.");
        var secure = config.GetValue("Email:EnableSsl", true);
        var host = config["Email:Host"] ?? throw new InvalidOperationException("Email host is required.");
        if (!secure && (!environment.IsDevelopment() || host is not ("localhost" or "127.0.0.1" or "::1")))
            throw new InvalidOperationException("SMTP without TLS is restricted to local development.");
        // Fragment avoids sending the confirmation token in HTTP request paths or proxy logs.
        var link = new Uri(origin, "/confirm-email#userId=" + confirmation.UserId + "&token=" + Uri.EscapeDataString(confirmation.Token));
        using var message = new MailMessage(config["Email:From"] ?? throw new InvalidOperationException("Email sender is required."),
            confirmation.Email, "EStudy – xác thực email",
            "Chỉ xác thực nếu chính bạn đã đăng ký EStudy. Mở liên kết trong 24 giờ:\n" + link.AbsoluteUri +
            "\nNếu bạn không đăng ký, hãy bỏ qua email này.");
        using var smtp = new SmtpClient(host, config.GetValue("Email:Port", 587))
        {
            EnableSsl = secure,
            UseDefaultCredentials = false
        };
        if (config["Email:Username"] is { Length: > 0 } username)
            smtp.Credentials = new NetworkCredential(username, config["Email:Password"]);
        try { await smtp.SendMailAsync(message, ct); }
        catch (SmtpException)
        {
            // Account is already committed. Same public response for unknown/duplicate/accepted email;
            // resend is the recovery path. Do not log raw SMTP exceptions or message contents.
            logger.LogWarning("Email confirmation delivery failed; recipient may request a new link.");
        }
    }
}
