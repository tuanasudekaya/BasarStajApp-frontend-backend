using System.ComponentModel.DataAnnotations;

namespace BasarStajApp.DTOs
{
    public class PointCreateDto
    {
        [Required(ErrorMessage = "Name alanı boş olamaz.")]
        [MaxLength(50, ErrorMessage = "Name en fazla 50 karakter olabilir.")]
        public string Name { get; set; }

        [Required(ErrorMessage = "WKT alanı boş olamaz.")]
        public string WKT { get; set; }

        [Required(ErrorMessage = "Type alanı boş olamaz.")]
        public string Type { get; set; }
    }
}
