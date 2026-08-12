using GameHub.Application.Dtos.Usuario;
using GameHub.Application.Interface.Service;
using GameHub.Application.Response;
using GameHub.Api.Request.Usuario;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GameHub.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsuarioController : ControllerBase
    {
        private readonly IUsuarioService _service;
        private readonly IImageStorageService _imageService;
        private readonly IAuthService _authService;

        public UsuarioController(IUsuarioService service, IImageStorageService imageService, IAuthService authService)
        {
            _service = service;
            _imageService = imageService;
            _authService = authService;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<RespuestaPaginada<UsuarioDto>>> ObtenerTodos(
            [FromQuery] int pagina = 1,
            [FromQuery] int tamanio = 10)
        {
            var callerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var registros = await _service.ObtenerTodosAsync(pagina, tamanio, callerId);
            var total = await _service.ContarAsync();
            return Ok(new RespuestaPaginada<UsuarioDto>(registros, total, pagina, tamanio));
        }

        [HttpGet("{id}", Name = "ObtenerUsuario")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UsuarioDto>> ObtenerUsuario(string id)
        {
            var callerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            try
            {
                var registro = await _service.ObtenerPorIdAsync(id, callerId);
                return Ok(registro);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> EliminarUsuario(string id)
        {
            var callerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(callerId))
                return Unauthorized("Usuario no autenticado.");

            try
            {
                await _service.EliminarUsuarioAsync(id, callerId);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        /// <summary>
        /// Crea una nueva cuenta de Desarrollador. Solo accesible para Administradores.
        /// El rol se asigna automáticamente: no puede ser modificado por el llamador.
        /// </summary>
        [HttpPost("desarrolladores")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UsuarioDto>> CrearDesarrollador([FromBody] UsuarioRegistroDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Rol forzado por el backend; el Admin no puede elegir otro rol
            dto.Rol = "Desarrollador";

            try
            {
                var resultado = await _authService.RegistrarUsuarioAsync(dto);
                return Ok(resultado);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(ex.Message);
            }
        }

        /// <summary>
        /// Editar el perfil del usuario autenticado.
        /// Permite actualizar el nombre y la imagen de perfil.
        /// Requiere autenticación (cualquier rol).
        /// </summary>
        [HttpPut("perfil")]
        [Authorize]
        public async Task<ActionResult<UsuarioDto>> EditarPerfil([FromForm] PerfilEditarRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // Obtener el ID del usuario autenticado desde el JWT
            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId))
                return Unauthorized("Usuario no autenticado.");

            // Subir imagen a Cloudinary si se proporcionó una
            string? nuevaImagenUrl = null;

            if (request.Imagen != null && request.Imagen.Length > 0)
            {
                nuevaImagenUrl = await _imageService.SubirImagenAsync(
                    request.Imagen.OpenReadStream(),
                    request.Imagen.FileName,
                    request.Imagen.ContentType,
                    folder: "perfiles"
                );
            }

            // Mapear Request → DTO de Application
            var dto = new UsuarioEditarPerfilDto
            {
                NombreDesarrollador = request.NombreDesarrollador,
                Pais = request.Pais,
                FechaFundacion = request.FechaFundacion
            };

            var usuarioActualizado = await _service.EditarPerfilAsync(usuarioId, dto, nuevaImagenUrl);

            return Ok(usuarioActualizado);
        }
    }
}