using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace GameHub.Api.Request.Videojuego
{
    public class VideojuegoEditarRequest
    {
        [Required(ErrorMessage = "El título del videojuego es requerido.")]
        [MaxLength(100, ErrorMessage = "El título del videojuego no debe exceder los 100 caracteres.")]
        public string Titulo { get; set; } = null!;

        [Required(ErrorMessage = "La descripción del videojuego es requerida.")]
        [MaxLength(250, ErrorMessage = "La descripción del videojuego no debe exceder los 250 caracteres.")]
        public string Descripcion { get; set; } = null!;

        [Required(ErrorMessage = "La fecha de lanzamiento es requerida.")]
        public DateOnly FechaLanzamiento { get; set; }

        // Precio opcional, permite 0 para juegos gratuitos
        [Range(0, double.MaxValue, ErrorMessage = "El precio no puede ser negativo.")]
        public decimal Precio { get; set; }

        // Imagen opcional (si no se envía, se conserva la anterior)
        public IFormFile? UrlImagen { get; set; }

        [Required(ErrorMessage = "El género del videojuego es requerido.")]
        public int GeneroId { get; set; }

        // IDs de las plataformas seleccionadas
        public List<int> PlataformaIds { get; set; } = new();
    }
}