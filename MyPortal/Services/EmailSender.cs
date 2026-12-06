
using System.Net;
using System.Net.Mail;

namespace MyPortal.Services
{
    public class EmailSender
    {
        private readonly IConfiguration _configuration;

        public EmailSender(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(
            string toEmail,
            string subject,
            string body,
            bool isBodyHtml = true)
        {
            var gmailAddress = _configuration[
                "EmailSettings:GmailAddress"];

            var appPassword = _configuration[
                "EmailSettings:AppPassword"];

            var displayName = _configuration[
                "EmailSettings:DisplayName"] ?? "MyPortal";

            if (string.IsNullOrWhiteSpace(gmailAddress) ||
                string.IsNullOrWhiteSpace(appPassword))
            {
                throw new InvalidOperationException(
                    "Gmail email settings are missing.");
            }

            using var message = new MailMessage();

            message.From = new MailAddress(
                gmailAddress,
                displayName);

            message.To.Add(toEmail);
            message.Subject = subject;
            message.Body = body;
            message.IsBodyHtml = isBodyHtml;

            using var smtpClient = new SmtpClient(
                "smtp.gmail.com",
                587);

            smtpClient.EnableSsl = true;

            smtpClient.Credentials = new NetworkCredential(
                gmailAddress,
                appPassword.Replace(" ", ""));

            await smtpClient.SendMailAsync(message);
        }
    }
}
