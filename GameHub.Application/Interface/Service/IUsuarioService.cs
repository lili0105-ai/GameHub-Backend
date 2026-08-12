using GameHub.Application.Dtos.Usuario;

namespace GameHub.Application.Interface.Service
{
    public interface IUsuarioService
    {
        Task<UsuarioDto?> ObtenerPorIdAsync(string id, string? callerId = null);
        Task<IEnumerable<UsuarioDto>> ObtenerTodosAsync(int pagina, int tamano, string? callerId = null);
        Task<int> ContarAsync();
        Task<UsuarioDto> EditarPerfilAsync(string usuarioId, UsuarioEditarPerfilDto dto, string? nuevaImagenUrl);
        Task EliminarUsuarioAsync(string usuarioId, string callerId);
    }
}