using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Global_Logistics_Management_System.ViewModels.ServiceRequests
{
    /// <summary>
    /// ViewModel for creating a Service Request with a safe, role-filtered contract dropdown.
    /// </summary>
    public class ServiceRequestCreateViewModel
    {
        [Required(ErrorMessage = "Please select an associated contract.")]
        [Display(Name = "Associated Contract")]
        public int? ContractId { get; set; }

        [Required]
        public string? Description { get; set; }

        [Required]
        [Display(Name = "Cost (USD)")]
        public decimal CostUSD { get; set; }

        [Required]
        public string? Status { get; set; }

        /// <summary>
        /// Dropdown options for the contracts the current user is allowed to use.
        /// </summary>
        public List<SelectListItem> Contracts { get; set; } = new();
    }
}

