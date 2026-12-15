using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models;

public class Review
{
    public int Id { get; set; }

    [Range(1, 5, ErrorMessage = "Rating-ul trebuie să fie între 1 și 5.")]
    [Display(Name = "Rating (1-5)")]
    public int? Rating { get; set; }

    [StringLength(1000, ErrorMessage = "Comentariul poate avea maximum 1000 de caractere.")]
    [Display(Name = "Comentariu")]
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required]
    public int ListingId { get; set; }

    [ForeignKey(nameof(ListingId))]
    public virtual Listing? Listing { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser? User { get; set; }
}