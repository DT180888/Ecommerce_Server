using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Mail;
using ECommerce_API.Common.Extensions;
using System; // Thêm namespace này để dùng Exception
using System.Threading.Tasks;

namespace ECommerce_API.Infrastructure.Services.Email
{
    [RegisterTransient]
    public class EmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;

        public EmailSender(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string email, string subject, string htmlMessage)
        {
            // 1. Lấy và Validate cấu hình (Sử dụng ?? throw để đảm bảo không null)
            var smtpServer = _configuration["EmailSettings:SmtpServer"]
                             ?? throw new InvalidOperationException("Chưa cấu hình 'EmailSettings:SmtpServer'");

            var portStr = _configuration["EmailSettings:SmtpPort"]
                          ?? throw new InvalidOperationException("Chưa cấu hình 'EmailSettings:SmtpPort'");

            // Parse port an toàn hơn
            if (!int.TryParse(portStr, out var port))
            {
                throw new InvalidOperationException("'EmailSettings:SmtpPort' không phải là số hợp lệ.");
            }

            // SỬA LỖI CHÍNH Ở ĐÂY: Đảm bảo senderEmail không bao giờ null
            var senderEmail = _configuration["EmailSettings:SenderEmail"]
                              ?? throw new InvalidOperationException("Chưa cấu hình 'EmailSettings:SenderEmail'");

            var password = _configuration["EmailSettings:Password"]
                           ?? throw new InvalidOperationException("Chưa cấu hình 'EmailSettings:Password'");

            // SenderName có thể null (MailAddress cho phép displayName là null), nhưng nên có giá trị mặc định
            var senderName = _configuration["EmailSettings:SenderName"] ?? "E-Commerce Support";

            // 2. Gửi Email
            using (var client = new SmtpClient(smtpServer, port))
            {
                client.EnableSsl = true;
                client.UseDefaultCredentials = false;
                client.Credentials = new NetworkCredential(senderEmail, password);

                var mailMessage = new MailMessage
                {
                    // senderEmail ở đây trình biên dịch đã hiểu là string (không null)
                    From = new MailAddress(senderEmail, senderName),
                    Subject = subject,
                    Body = htmlMessage,
                    IsBodyHtml = true
                };
                mailMessage.To.Add(email);

                await client.SendMailAsync(mailMessage);
            }
        }
    }
}
