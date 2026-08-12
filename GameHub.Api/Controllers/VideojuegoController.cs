using AutoMapper;
using GameHub.Api.Request.Videojuego;
using GameHub.Application.Dtos.Videojuego;
using GameHub.Application.Interface.Service;
using GameHub.Application.Response;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GameHub.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VideojuegoController : ControllerBase
    {
        private readonly IVideojuegoService _service;
        private readonly IImageStorageService _imageService;
        private readonly IMapper _mapper;

        public VideojuegoController(IVideojuegoService service, IImageStorageService imageService, IMapper mapper)
        {
            _service = service;
            _imageService = imageService;
            _mapper = mapper;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult<RespuestaPaginada<VideojuegoDto>>> ObtenerTodos([FromQuery] int pagina = 1, [FromQuery] int tamano = 10)
        {
            var registros = await _service.ObtenerVideojuegoDtosAsync(pagina, tamano);
            var total = await _service.ContarAsync();

            return Ok(new RespuestaPaginada<VideojuegoDto>(registros, total, pagina, tamano));
        }

        [HttpGet("buscar")]
        [AllowAnonymous]
        public async Task<ActionResult<RespuestaPaginada<VideojuegoDto>>> Buscar([FromQuery] string valor, [FromQuery] int pagina = 1, [FromQuery] int tamano = 10)
        {
            var registros = await _service.BuscarVideojuegoDtosAsync(valor, pagina, tamano);
            var total = await _service.ContarBusquedaAsync(valor);

            return Ok(new RespuestaPaginada<VideojuegoDto>(registros, total, pagina, tamano));
        }

        [HttpGet("admin")]
        [Authorize(Roles = "Admin,Desarrollador")]
        public async Task<ActionResult<RespuestaPaginada<VideojuegoDto>>> ObtenerParaAdmin([FromQuery] int pagina = 1, [FromQuery] int tamano = 10)
        {
            var esAdmin = User.IsInRole("Admin");

            IEnumerable<VideojuegoDto> registros;
            int total;

            if (esAdmin)
            {
                registros = await _service.ObtenerVideojuegoDtosAsync(pagina, tamano);
                total = await _service.ContarAsync();
            }
            else
            {
                var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(usuarioId)) return Unauthorized();

                registros = await _service.ObtenerPorUsuarioPaginadoAsync(usuarioId, pagina, tamano);
                total = await _service.ContarPorUsuarioAsync(usuarioId);
            }

            return Ok(new RespuestaPaginada<VideojuegoDto>(registros, total, pagina, tamano));
        }

        [HttpGet("usuario/{usuarioId}")]
        [AllowAnonymous]
        public async Task<ActionResult<RespuestaPaginada<VideojuegoDto>>> ObtenerPorUsuario(string usuarioId, [FromQuery] int pagina = 1, [FromQuery] int tamano = 10)
        {
            var registros = await _service.ObtenerPorUsuarioPaginadoAsync(usuarioId, pagina, tamano);
            var total = await _service.ContarPorUsuarioAsync(usuarioId);
            return Ok(new RespuestaPaginada<VideojuegoDto>(registros, total, pagina, tamano));
        }

        [HttpGet("{id:int}", Name = "ObtenerVideojuego")]
        [AllowAnonymous]
        public async Task<ActionResult<VideojuegoDto>> ObtenerPorId(int id)
        {
            var registro = await _service.ObtenerPorIdAsync(id);

            if (registro == null)
                return NotFound();

            return Ok(registro);
        }

        [HttpPost]
        [Authorize(Roles = "Desarrollador")]
        public async Task<ActionResult<VideojuegoDto>> Crear([FromForm] VideojuegoCrearRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // El servidor obtiene el ID del usuario desde el token JWT — el cliente no lo envía
            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(usuarioId))
                return Unauthorized("Usuario no autenticado.");

            // Subida a Cloudinary
            var imagenUrl = await _imageService.SubirImagenAsync(
                request.UrlImagen.OpenReadStream(),
                request.UrlImagen.FileName,
                request.UrlImagen.ContentType,
                folder: "videojuegos"
            );

            var dato = new VideojuegoCrearDto
            {
                Titulo = request.Titulo,
                Descripcion = request.Descripcion,
                Precio = request.Precio,
                FechaLanzamiento = request.FechaLanzamiento,
                GeneroId = request.GeneroId,
                UserId = usuarioId,
                PlataformaIds = request.PlataformaIds
            };

            try
            {
                var registroCreado = await _service.CrearAsync(dato, imagenUrl);
                return CreatedAtRoute("ObtenerVideojuego", new { id = registroCreado.Id }, registroCreado);
            }
            catch (KeyNotFoundException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpPut("{id:int}")]
        [Authorize(Roles = "Desarrollador")]
        public async Task<ActionResult<VideojuegoDto>> Editar(int id, [FromForm] VideojuegoEditarRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            // El servidor obtiene el ID del usuario desde el token JWT — el cliente no lo envía
            var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(usuarioId))
                return Unauthorized("Usuario no autenticado.");

            // Validar propiedad del videojuego
            var juegoExistente = await _service.ObtenerPorIdAsync(id);
            if (juegoExistente == null)
                return NotFound();
            if (juegoExistente.DesarrolladorId != usuarioId)
                return Forbid("No tienes permiso para editar este videojuego.");

            string? nuevaImagenUrl = null;

            if (request.UrlImagen != null)
            {
                nuevaImagenUrl = await _imageService.SubirImagenAsync(
                    request.UrlImagen.OpenReadStream(),
                    request.UrlImagen.FileName,
                    request.UrlImagen.ContentType,
                    folder: "videojuegos"
                );
            }

            var dato = new VideojuegoEditarDto
            {
                Titulo = request.Titulo,
                Descripcion = request.Descripcion,
                Precio = request.Precio,
                FechaLanzamiento = request.FechaLanzamiento,
                GeneroId = request.GeneroId,
                PlataformaIds = request.PlataformaIds
                // UserId se omite: el mapper preserva el desarrollador original
            };

            try
            {
                var registroActualizado = await _service.ActualizarAsync(id, dato, nuevaImagenUrl);
                return Ok(registroActualizado);
            }
            catch (KeyNotFoundException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin,Desarrollador")]
        public async Task<ActionResult> Eliminar(int id)
        {
            var esAdmin = User.IsInRole("Admin");
            if (!esAdmin)
            {
                var usuarioId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var juegoExistente = await _service.ObtenerPorIdAsync(id);
                if (juegoExistente == null)
                    return NotFound();
                if (juegoExistente.DesarrolladorId != usuarioId)
                    return Forbid("No tienes permiso para eliminar este videojuego.");
            }

            await _service.EliminarAsync(id);
            return NoContent();
        }
    }
}