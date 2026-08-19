using System.ComponentModel.DataAnnotations;

namespace Global_Logistics_Management_System.Models
{
    /*
//       Code attribution
//       This code was adapted from Microsoft Entity Framework Core Documentation
//       https://learn.microsoft.com/en-us/ef/core/modeling/entity-types
//       1 January 2021, accessed 22 April 2026
//       */

    // Represents a Client entity mapping to the database table, containing contact details and associated contracts.
    public class Client
    {
        public int Id { get; set; }
        
        [Required]
        [StringLength(100)]
        public string? Name { get; set; }
        
        [Required]
        public string? ContactDetails { get; set; }
        
        [Required]
        public string? Region { get; set; }

        public ICollection<Contract> Contracts { get; set; } = new List<Contract>();
    }
}
