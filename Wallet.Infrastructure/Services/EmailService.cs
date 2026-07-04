using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Wallet.Application.Interfaces;

namespace Wallet.Infrastructure.Services;

// Simple SMTP implementation — point it at Mailtrap (or similar) while developing,
// swap the host/credentials for a real provider (SendGrid, SES, etc.) in production.
public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public Task SendEmailVerificationAsync(string toEmail, string fullName, string verificationLink)
    {
        var subject = "Verify your Smart Digital Wallet account";
        var body = $"""
            <h2>Hi {fullName},</h2>
            <p>Please verify your email to activate your wallet account.</p>
            <p><a href="{verificationLink}">Verify Email</a></p>
            <p>If you didn't request this, you can ignore this email.</p>
            """;

        return SendAsync(toEmail, subject, body);
    }

    public Task SendPasswordResetAsync(string toEmail, string fullName, string resetLink)
    {
        var subject = "Reset your Smart Digital Wallet password";
        var body = $"""
            <h2>Hi {fullName},</h2>
            <p>We received a request to reset your password.</p>
            <p><a href="{resetLink}">Reset Password</a></p>
            <p>If you didn't request this, you can safely ignore this email.</p>
            """;

        return SendAsync(toEmail, subject, body);
    }

    private async Task SendAsync(string toEmail, string subject, string htmlBody)
    {
        var smtpSettings = _configuration.GetSection("SmtpSettings");

        try
        {
            using var client = new SmtpClient(smtpSettings["Host"], int.Parse(smtpSettings["Port"] ?? "587"))
            {
                Credentials = new NetworkCredential(smtpSettings["Username"], smtpSettings["Password"]),
                EnableSsl = true
            };

            var message = new MailMessage
            {
                From = new MailAddress(smtpSettings["FromEmail"] ?? "no-reply@smartwallet.com", "Smart Digital Wallet"),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(toEmail);

            await client.SendMailAsync(message);
        }
        catch (Exception ex)
        {
            // Don't let a broken SMTP config break registration/reset flows during development.
            // Log it loudly instead so it's obvious in the console/Serilog output.
            _logger.LogError(ex, "Failed to send email to {Email}", toEmail);
        }
    }
}
