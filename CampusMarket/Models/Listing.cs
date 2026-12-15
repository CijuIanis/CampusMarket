using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace CampusMarket.Models;

public class Listing
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Titlul anunțului este obligatoriu.")]
    [StringLength(120, MinimumLength = 3, ErrorMessage = "Titlul trebuie să aibă între 3 și 120 de caractere.")]
    [Display(Name = "Titlu")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Descrierea este obligatorie.")]
    [StringLength(2000, ErrorMessage = "Descrierea poate avea maximum 2000 de caractere.")]
    [Display(Name = "Descriere")]
    public string Description { get; set; } = string.Empty;

    [Display(Name = "Imagine")]
    public string? ImagePath { get; set; }

    [Required(ErrorMessage = "Prețul este obligatoriu.")]
    [Range(0.01, 1000000, ErrorMessage = "Prețul trebuie să fie un număr mai mare decât 0.")]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Preț (RON)")]
    public decimal Price { get; set; }

    [Required(ErrorMessage = "Stocul este obligatoriu.")]
    [Range(0, 100000, ErrorMessage = "Stocul trebuie să fie un număr întreg mai mare sau egal cu 0.")]
    [Display(Name = "Stoc disponibil")]
    public int Stock { get; set; }

    [Required(ErrorMessage = "Starea produsului este obligatorie.")]
    [Display(Name = "Starea produsului")]
    public string Condition { get; set; } = ProductCondition.Used;

    [Required]
    [StringLength(40)]
    [Display(Name = "Status aprobare")]
    public string Status { get; set; } = ListingStatus.Pending;

    [StringLength(500)]
    [Display(Name = "Feedback administrator")]
    public string? AdminFeedback { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [Required(ErrorMessage = "Categoria este obligatorie.")]
    [Display(Name = "Categorie")]
    public int CategoryId { get; set; }

    [ForeignKey(nameof(CategoryId))]
    public virtual Category? Category { get; set; }

    [Required]
    public string SellerId { get; set; } = string.Empty;

    [ForeignKey(nameof(SellerId))]
    public virtual ApplicationUser? Seller { get; set; }

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    [Display(Name = "Scor mediu")]
    public double AverageRating { get; set; }
}