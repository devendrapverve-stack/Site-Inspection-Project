using SiteInspectionManagement11.Dtos;
using SiteInspectionManagement11.Models;

namespace SiteInspectionManagement11.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string to, string subject, string body);


        //  Task SendVerificationEmailAsync(string email , string otp);

        Task SendVerificationEmailAsync(string email, string setPasswordLink);

        Task SendPasswordSetSuccessEmailAsync(string email);

        Task SendAssignmentNotificationAsync(string toEmail, string recipientName, string siteCode, DateTime startDate, DateTime endDate);

        Task SendInspectionCreatedEmailAsync(string email, string name, string siteName);

        Task SendReassessmentRequestEmailAsync(string email, string name, int reportId, string reason);

    }
}

