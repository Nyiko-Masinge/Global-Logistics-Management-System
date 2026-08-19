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

    // Represents a Service Request entity mapping to the database table, including cost breakdowns in multiple currencies.
    public class ServiceRequest
    {
        public int Id { get; set; }

        [Required]
        public int ContractId { get; set; }
        public Contract? Contract { get; set; }

        [Required]
        public string? Description { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal CostUSD { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal CostZAR { get; set; }

        [Required]
        [StringLength(50)]
        public string? Status { get; set; }
    }
}
