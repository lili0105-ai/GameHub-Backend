using System.ComponentModel.DataAnnotations;

namespace GameHub.Application.Dtos.Usuario
{
    /// <summary>
    /// DTO de edición de perfil — sin IFormFile (eso es responsabilidad del Controller/API layer).
    /// La URL de imagen se pasa ya subida como string opcional.
    /// </summary>
    public class UsuarioEditarPerfilDto
    {
        [Required(ErrorMessage = "El nombre del desarrollador es requerido.")]
        [StringLength(100, ErrorMessage = "El nombre no puede exceder 100 caracteres.")]
        public string NombreDesarrollador { get; set; } = null!;

        [Required(ErrorMessage = "El país es requerido.")]
        public string Pais { get; set; } = null!;

        public DateOnly? FechaFundacion { get; set; }
    }
}
