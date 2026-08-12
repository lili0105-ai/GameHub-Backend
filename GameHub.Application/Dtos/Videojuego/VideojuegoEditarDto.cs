namespace GameHub.Application.Dtos.Videojuego
{
    public class VideojuegoEditarDto
    {
        public string Titulo { get; set; } = null!;
        public string Descripcion { get; set; } = null!;
        public DateOnly FechaLanzamiento { get; set; }
        public decimal Precio { get; set; }
        public string? UrlImagen { get; set; }

        // FK — UserId se omite: editar no cambia el propietario del videojuego
        public int GeneroId { get; set; }

        // Plataformas seleccionadas
        public List<int> PlataformaIds { get; set; } = new();
    }
}
