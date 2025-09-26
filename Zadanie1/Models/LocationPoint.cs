using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Zadanie1.Models
{
    public class LocationPoint
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Nazwa jest wymagana")]
        [StringLength(100, ErrorMessage = "Nazwa nie może przekraczać 100 znaków")]
        [Display(Name = "Nazwa punktu")]
        public string Name { get; set; }

        [Required(ErrorMessage = "Szerokość geograficzna jest wymagana")]
        [Display(Name = "Szerokość geograficzna")]
        public double Latitude { get; set; }

        [Required(ErrorMessage = "Długość geograficzna jest wymagana")]
        [Display(Name = "Długość geograficzna")]
        public double Longitude { get; set; }

        [Display(Name = "Opis")]
        public string? Description { get; set; }

        [Required]
        public int RoomId { get; set; }

        [ForeignKey("RoomId")]
        public Room Room { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}