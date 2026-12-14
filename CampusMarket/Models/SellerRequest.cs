using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models
{
    public class SellerRequestStatuses
    {
        public const string Pending = "În așteptare";
        public const string Approved = "Aprobată";
        public const string Rejected = "Respinsă";

    }

    public class SellerRequest
    {
        public int Id { get; set; }
        [Required]
        public string UserId { get; set; } = string.Empty;
        [ForeignKey(nameof(UserId))]
        public virtual ApplicationUser? User { get; set; }

        [StringLength(500, ErrorMessage = "Mesajul poate avea maximum 500 de caractere.")]
        public string? Message { get; set; }

        [Required]
        [StringLength(50)]
        public string Status { get; set; } = SellerRequestStatuses.Pending;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? ReviewedAt { get; set;}

        [StringLength(300)]
        public string? AdminNote { get; set; }
    }
}
