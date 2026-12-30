using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CampusMarket.Models;

public class ListingFaq
{
    public int Id { get; set; }

    [Required]
    public int ListingId { get; set; }

    [ForeignKey(nameof(ListingId))]
    public virtual Listing? Listing { get; set; }

    [Required(ErrorMessage = "Întrebarea este obligatorie.")]
    [StringLength(300, MinimumLength = 3, ErrorMessage = "Întrebarea trebuie să aibă între 3 și 300 de caractere.")]
    [Display(Name = "Întrebare frecventă")]
    public string Question { get; set; } = string.Empty;

    [Required(ErrorMessage = "Răspunsul este obligatoriu.")]
    [StringLength(1000, MinimumLength = 2, ErrorMessage = "Răspunsul trebuie să aibă între 2 și 1000 de caractere.")]
    [Display(Name = "Răspuns")]
    public string Answer { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}