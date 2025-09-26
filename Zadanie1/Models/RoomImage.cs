using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Zadanie1.Models
{
    public class RoomImage
    {
        public int Id { get; set; }

        [Required]
        public string FileName { get; set; }

        [Required]
        public string FilePath { get; set; }

        public string? OriginalFileName { get; set; }

        public long FileSize { get; set; }

        public string ContentType { get; set; }

        public DateTime UploadedAt { get; set; } = DateTime.Now;

        // Klucz obcy do pokoju
        [Required]
        public int RoomId { get; set; }

        [ForeignKey("RoomId")]
        public Room Room { get; set; }
    }
}