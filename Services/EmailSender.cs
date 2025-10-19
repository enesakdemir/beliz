using Microsoft.AspNetCore.Identity.UI.Services;
using System.Threading.Tasks;

namespace DersProgramiMVC.Services
{
    // Basic placeholder implementation for IEmailSender
    public class EmailSender : IEmailSender
    {
        public Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            // In a real application, you would implement email sending logic here
            // using a service like SendGrid, MailKit, SMTP, etc.
            // For now, we just log it to the console or do nothing.
            System.Console.WriteLine($"Email to {email} subject {subject} message {htmlMessage}");
            return Task.CompletedTask;
        }
    }
} 