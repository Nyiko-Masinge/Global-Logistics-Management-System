using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations.Schema;

namespace Global_Logistics_Management_System.Models
{
    /*
//       Code attribution
//       This code was adapted from Microsoft ASP.NET Core Identity Documentation
//       https://learn.microsoft.com/en-us/aspnet/core/security/authentication/customize-identity-model
//       1 January 2021, accessed 22 April 2026
//       */

    // Extends the default IdentityUser to include a custom relationship to the Client entity and a FullName property.
    public class ApplicationUser : IdentityUser
    {
        public int? ClientId { get; set; }

        [ForeignKey("ClientId")]
        public Client? Client { get; set; }

        public string FullName { get; set; } = string.Empty;
    }
}
