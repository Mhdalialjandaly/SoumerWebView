using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace SoumerMVCView.Services.Email
{
    public class SmtpEmailOptions
    {
        public string Host { get; set; }
        public int Port { get; set; } = 587;
        public string UserName { get; set; }
        public string Password { get; set; }
        public string FromEmail { get; set; }
        public string FromName { get; set; } = "منصة سومر";
        public bool EnableSsl { get; set; } = true;
    }

    public interface IAppEmailSender
    {
        Task SendAsync(string to, string subject, string htmlBody);
    }

    public class SmtpEmailSender : IAppEmailSender
    {
        private readonly SmtpEmailOptions _options;

        public SmtpEmailSender(IOptions<SmtpEmailOptions> options)
        {
            _options = options.Value;
        }

        public async Task SendAsync(string to, string subject, string htmlBody)
        {
            if (string.IsNullOrWhiteSpace(_options.Host) ||
                string.IsNullOrWhiteSpace(_options.FromEmail))
                throw new InvalidOperationException("إعدادات البريد الإلكتروني SMTP غير مكتملة.");

            using var message = new MailMessage
            {
                From = new MailAddress(_options.FromEmail, _options.FromName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            message.To.Add(to);

            using var client = new SmtpClient(_options.Host, _options.Port)
            {
                EnableSsl = _options.EnableSsl,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential(_options.UserName, _options.Password)
            };

            await client.SendMailAsync(message);
        }
    }
}
