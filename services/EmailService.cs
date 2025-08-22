using System.Threading.Tasks;
using System.Net.Mail;
using System.Net;
using Microsoft.Extensions.Configuration;

namespace backend.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string body)
        {
            // For now, we'll just log the email details
            // In a production environment, you would integrate with an email service like SendGrid, SMTP, etc.
            
            // Example of how you might configure SMTP:
            /*
            var smtpSettings = _configuration.GetSection("Smtp");
            var client = new SmtpClient(smtpSettings["Host"], int.Parse(smtpSettings["Port"]))
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(smtpSettings["Username"], smtpSettings["Password"])
            };

            var mailMessage = new MailMessage
            {
                From = new MailAddress(smtpSettings["SenderEmail"], smtpSettings["SenderName"]),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            mailMessage.To.Add(toEmail);

            await client.SendMailAsync(mailMessage);
            */
            
            // For now, we'll just log it
            System.Console.WriteLine($"EMAIL SENT - To: {toEmail}, Subject: {subject}, Body: {body}");
            await Task.CompletedTask;
        }
    }
}