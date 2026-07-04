namespace Wallet.Application.Interfaces;

public interface IEmailService
{
    Task SendEmailVerificationAsync(string toEmail, string fullName, string verificationLink);
    Task SendPasswordResetAsync(string toEmail, string fullName, string resetLink);
}
