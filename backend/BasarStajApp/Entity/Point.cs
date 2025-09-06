using NetTopologySuite.Geometries;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BasarStajApp.Entity
{
    
    public class Point
    {
        
        public int Id {  get; set; }

        [Required(ErrorMessage = "Name alanı boş olamaz.")]
        [MaxLength(50, ErrorMessage = "Name en fazla 50 karakter olabilir.")]
        public string Name { get; set; }

        [Required(ErrorMessage = "WKT alanı boş olamaz.")]
        public string WKT { get; set; }

        public Geometry Geom { get; set; }

        [Required(ErrorMessage = "Type alanı boş olamaz.")]
        [MaxLength(20, ErrorMessage = "Type en fazla 20 karakter olabilir.")]
        public string Type { get; set; }  
    }
}
