using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models;

public class CartItem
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

    [Range(1, 100, ErrorMessage = "Cantitatea trebuie să fie între 1 și 100.")]
    [Display(Name = "Cantitate")]
    public int Quantity { get; set; } = 1;

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}