using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models;

public class Favorite
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser? User { get; set; }

    [Required]
    public int ListingId { get; set; }

    [ForeignKey(nameof(ListingId))]
    public virtual Listing? Listing { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}