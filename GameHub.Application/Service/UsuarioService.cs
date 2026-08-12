using AutoMapper;
using Ecommerce.Application.Interface.Repository;
using GameHub.Application.Dtos.Usuario;
using GameHub.Application.Interface.Service;
using GameHub.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace GameHub.Application.Service
{
    public class UsuarioService : IUsuarioService
    {
        private readonly IUsuarioRepository _repository;
        private readonly IMapper _mapper;
        private readonly UserManager<ApplicationUser> _userManager;

        public UsuarioService(
            IUsuarioRepository repository,
            IMapper mapper,
            UserManager<ApplicationUser> userManager)
        {
            _repository = repository;
            _mapper = mapper;
            _userManager = userManager;
        }

        public async Task<int> ContarAsync()
        {
            return await _repository.ContarAsync();
        }

        public async Task<UsuarioDto?> ObtenerPorIdAsync(string id, string? callerId = null)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("El ID es requerido.");

            var registro = await _repository.ObtenerPorIdAsync(id);

            if (registro == null)
                throw new KeyNotFoundException("Usuario no encontrado.");

            var roles = await _userManager.GetRolesAsync(registro);
            var dto = _mapper.Map<UsuarioDto>(registro);
            dto.Rol = roles.FirstOrDefault() ?? "";
            
            // Calculamos si es eliminable
            dto.PuedeEliminar = (dto.TotalVideojuegos == 0) && (id != callerId) && !(dto.Rol == "Admin" && await EsUltimoAdminAsync());
            
            return dto;
        }

        public async Task<IEnumerable<UsuarioDto>> ObtenerTodosAsync(int pagina, int tamano, string? callerId = null)
        {
            var registros = await _repository.ObtenerTodosAsync(pagina, tamano);
            var dtos = new List<UsuarioDto>();
            
            bool esUltimoAdmin = await EsUltimoAdminAsync();

            foreach (var registro in registros)
            {
                var roles = await _userManager.GetRolesAsync(registro);
                var dto = _mapper.Map<UsuarioDto>(registro);
                dto.Rol = roles.FirstOrDefault() ?? "";
                
                dto.PuedeEliminar = (dto.TotalVideojuegos == 0) && (registro.Id != callerId) && !(dto.Rol == "Admin" && esUltimoAdmin);
                
                dtos.Add(dto);
            }

            return dtos;
        }
        
        private async Task<bool> EsUltimoAdminAsync()
        {
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            return admins.Count <= 1;
        }

        public async Task<UsuarioDto> EditarPerfilAsync(
            string usuarioId,
            UsuarioEditarPerfilDto dto,
            string? nuevaImagenUrl)
        {
            if (string.IsNullOrWhiteSpace(usuarioId))
                throw new ArgumentException("El ID de usuario es requerido.");

            var usuario = await _repository.ObtenerPorIdAsync(usuarioId);

            if (usuario == null)
                throw new KeyNotFoundException("Usuario no encontrado.");

            // Actualizar nombre
            usuario.NombreDesarrollador = dto.NombreDesarrollador.Trim();

            // Actualizar país
            usuario.Pais = dto.Pais.Trim();

            // Verificar si el usuario tiene rol de Desarrollador
            var rolesUsuario = await _userManager.GetRolesAsync(usuario);
            bool esDesarrollador = rolesUsuario.Contains("Desarrollador");

            // Solo los desarrolladores pueden actualizar la fecha de fundación
            if (esDesarrollador && dto.FechaFundacion.HasValue)
            {
                usuario.FechaFundacion = dto.FechaFundacion.Value;
            }

            // Actualizar imagen solo si se proporcionó una nueva
            if (!string.IsNullOrWhiteSpace(nuevaImagenUrl))
                usuario.UrlImagen = nuevaImagenUrl;

            var resultado = await _userManager.UpdateAsync(usuario);

            if (!resultado.Succeeded)
            {
                var errores = string.Join(" | ", resultado.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Error al actualizar el perfil: {errores}");
            }

            var roles = await _userManager.GetRolesAsync(usuario);
            var usuarioDto = _mapper.Map<UsuarioDto>(usuario);
            usuarioDto.Rol = roles.FirstOrDefault() ?? "";
            return usuarioDto;
        }
        public async Task EliminarUsuarioAsync(string usuarioId, string callerId)
        {
            if (string.IsNullOrWhiteSpace(usuarioId))
                throw new ArgumentException("El ID de usuario es requerido.");

            var usuario = await _repository.ObtenerPorIdAsync(usuarioId);

            if (usuario == null)
                throw new KeyNotFoundException("Usuario no encontrado.");

            if (usuario.Id == callerId)
                throw new InvalidOperationException("No puedes eliminar tu propia cuenta.");

            if (usuario.Videojuegos != null && usuario.Videojuegos.Any())
                throw new InvalidOperationException("No se puede eliminar un usuario que posee videojuegos publicados.");

            var roles = await _userManager.GetRolesAsync(usuario);
            if (roles.Contains("Admin"))
            {
                if (await EsUltimoAdminAsync())
                    throw new InvalidOperationException("Debe existir al menos un administrador en el sistema.");
            }

            var resultado = await _userManager.DeleteAsync(usuario);
            if (!resultado.Succeeded)
            {
                var errores = string.Join(" | ", resultado.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Error al eliminar la cuenta: {errores}");
            }
        }
    }
}
