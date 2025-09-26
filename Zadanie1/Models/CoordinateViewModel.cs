using System.ComponentModel.DataAnnotations;

namespace Zadanie1.Models
{
    public class CoordinateViewModel
    {
        [Required]
        public double Latitude { get; set; }
        
        [Required]
        public double Longitude { get; set; }
    }
}