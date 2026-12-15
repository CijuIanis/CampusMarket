using System.ComponentModel.DataAnnotations;

namespace CampusMarket.Models;

public class Category
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Numele categoriei este obligatoriu.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Numele categoriei trebuie să aibă între 2 și 100 de caractere.")]
    [Display(Name = "Nume categorie")]
    public string Name { get; set; } = string.Empty;

    public virtual ICollection<Listing> Listings { get; set; } = new List<Listing>();
}