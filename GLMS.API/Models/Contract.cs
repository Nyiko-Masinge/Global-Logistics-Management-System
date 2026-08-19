using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Global_Logistics_Management_System.Models
{
    /*
//       Code attribution
//       This code was adapted from Microsoft Entity Framework Core Documentation
//       https://learn.microsoft.com/en-us/ef/core/modeling/entity-types
//       1 January 2021, accessed 22 April 2026
//       */

    // Represents a Contract entity mapping to the database table, establishing a relationship with the Client entity.
    public class Contract
    {
        public int Id { get; set; }

        [Required]
        public int ClientId { get; set; }
        public Client? Client { get; set; }

        [Required]
        public DateTime StartDate { get; set; }

        [Required]
        public DateTime EndDate { get; set; }

        [Required]
        [StringLength(50)]
        public string? Status { get; set; } // Draft, Active, Expired, OnHold

        [Required]
        public string? ServiceLevel { get; set; }

        public string? PdfPath { get; set; }

        public ICollection<ServiceRequest> ServiceRequests { get; set; } = new List<ServiceRequest>();
    }
}
