using System.Net;
using System.Net.Mail;
using EStudy.Application.Identity;
using Microsoft.Extensions.Logging;

namespace EStudy.Infrastructure.Identity;

internal sealed class SmtpConfirmationDelivery(SmtpSettings settings,
    ILogger<SmtpConfirmationDelivery> logger) : IConfirmationDelivery
{
    public async Task SendAsync(EmailConfirmation confirmation, CancellationToken ct)
    {
        // No request Host header, credentials, token, recipient or SMTP exception text in logs.
        // Fragment avoids sending the confirmation token in HTTP request paths or proxy logs.
        var link = new Uri(settings.Origin, "/confirm-email#userId=" + confirmation.UserId + "&token=" + Uri.EscapeDataString(confirmation.Token));
        using var message = new MailMessage(settings.From,
            confirmation.Email, "EStudy – xác thực email",
            "Chỉ xác thực nếu chính bạn đã đăng ký EStudy. Mở liên kết trong 24 giờ:\n" + link.AbsoluteUri +
            "\nNếu bạn không đăng ký, hãy bỏ qua email này.");
        using var smtp = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = settings.EnableSsl,
            UseDefaultCredentials = false
        };
        if (settings.Username is { Length: > 0 } username)
            smtp.Credentials = new NetworkCredential(username, settings.Password);
        try { await smtp.SendMailAsync(message, ct); }
        catch (SmtpException)
        {
            // Account is already committed. Same public response for unknown/duplicate/accepted email;
            // resend is the recovery path. Do not log raw SMTP exceptions or message contents.
            logger.LogWarning("Email confirmation delivery failed; recipient may request a new link.");
        }
    }
}
