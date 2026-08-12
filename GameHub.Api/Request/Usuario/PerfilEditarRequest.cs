using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace GameHub.Api.Request.Usuario
{
    /// <summary>
    /// Request multipart/form-data para editar el perfil del usuario autenticado.
    /// </summary>
    public class PerfilEditarRequest
    {
        [Required(ErrorMessage = "El nombre del desarrollador es requerido.")]
        [StringLength(100, ErrorMessage = "El nombre no puede exceder 100 caracteres.")]
        public string NombreDesarrollador { get; set; } = null!;

        [Required(ErrorMessage = "El país es requerido.")]
        public string Pais { get; set; } = null!;

        public DateOnly? FechaFundacion { get; set; }

        /// <summary>
        /// Imagen de perfil opcional. Si no se envía, se conserva la imagen actual.
        /// </summary>
        public IFormFile? Imagen { get; set; }
    }
}
