namespace GameHub.Application.Dtos.Usuario
{
    public class UsuarioDto
    {
        public string Id { get; set; } = null!;
        public string NombreDesarrollador { get; set; } = null!;
        public string? PhoneNumber { get; set; }
        public string Email { get; set; } = null!;
        public string Pais { get; set; } = null!;
        public string Rol { get; set; } = null!;
        public DateOnly FechaFundacion { get; set; }
        public DateOnly FechaRegistro { get; set; }
        public string? UrlImagen { get; set; }
        public int TotalVideojuegos { get; set; }
        public bool PuedeEliminar { get; set; }
    }
}