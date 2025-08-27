using System.Net.Mail;
using MailKit.Net.Smtp;
using MimeKit;
using SiteInspectionManagement11.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;

    public EmailService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        var emailMessage = new MimeMessage();
        emailMessage.From.Add(new MailboxAddress("Site Inspection", _configuration["EmailSettings:FromEmail"]));
        emailMessage.To.Add(new MailboxAddress("", to));
        emailMessage.Subject = subject;

        emailMessage.Body = new TextPart("html") { Text = body };

        using var client = new MailKit.Net.Smtp.SmtpClient();
        await client.ConnectAsync(
    _configuration["EmailSettings:SmtpServer"], int.Parse(_configuration["EmailSettings:Port"]), MailKit.Security.SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(_configuration["EmailSettings:Username"], _configuration["EmailSettings:Password"]);
        await client.SendAsync(emailMessage);
        await client.DisconnectAsync(true);
    }
    public async Task SendVerificationEmailAsync(string email, string setPasswordLink)
    {
        string subject = "Set Your Password - Site Inspection";

        string body = $@"
        <h2>Welcome to Site Inspection!</h2>
        <p>Click the button below to set your password and complete your registration:</p>
        <a href='{setPasswordLink}' style='padding: 10px 20px; background-color: #28a745; color: white; text-decoration: none;'>Set Password</a>
        <p>If you did not request this, please ignore this email.</p>
        <p>This link is valid for 1 hours.</p>";

        await SendEmailAsync(email, subject, body);
    }
    //-------------------Success message Async after set password-----------

    public async Task SendPasswordSetSuccessEmailAsync(string email)
    {
        string subject = "Your Password Has Been Created";

        string body = $@"
        <h2>Password Created Successfully</h2>
        <p>Your password has been created. You can now log in to the Site Inspection.</p>
        <a href='http://localhost:5240/Auth/Login' 
           style='padding: 10px 20px; background-color: #007bff; color: white; text-decoration: none;'>Login Now</a>
        <p>If you did not perform this action, please contact support immediately.</p>";

        await SendEmailAsync(email, subject, body);
    }

    //----------------------Send Email Assignment--------------------------

    public async Task SendAssignmentNotificationAsync(string toEmail, string recipientName, string siteCode, DateTime startDate, DateTime endDate)
    {
        string subject = "New Site Assignment Notification";

        string body = $@"
        <h2>Assignment Details</h2>
        <p>Hello {recipientName},</p>
        <p>You have been assigned to site <strong>{siteCode}</strong>.</p>
        <p><strong>Start Date:</strong> {startDate:dd MMM yyyy}</p>
        <p><strong>End Date:</strong> {endDate:dd MMM yyyy}</p>
        <p>Please login to the system for more details.</p>";

        await SendEmailAsync(toEmail, subject, body);
    }

    //----------------------Send Email Inspector Report--------------------------

    public async Task SendInspectionCreatedEmailAsync(string email, string name, string siteName)
    {
        string subject = "Inspection Report Created";
        string body = $@"
        <h3>Hello {name},</h3>
        <p>An inspection report has been created for the site: <strong>{siteName}</strong>.</p>
        <p>Please log in to the system to view the report.</p>
        <br/>
        <p>Thank you,<br/>Site Inspection Team</p>
           ";

        await SendEmailAsync(email, subject, body);
    }

    //---------------------- Send Reassessment Request Email --------------------------


    public async Task SendReassessmentRequestEmailAsync(string email, string name, int reportId, string reason)
    {
        
        string subject = "Reassessment Request Submitted";
        string body = $@"
        <h3>Hello {name},</h3>
        <p>A reassessment request has been submitted.</p>
        <p><strong>Reason:</strong> {reason}</p>
        <p>Please log in to the system to review the request.</p>
        <br/>
        <p>Regards,<br/>Site Inspection Team</p>";

        await SendEmailAsync(email, subject, body);

    }

}
