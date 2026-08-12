using AutoMapper;
using GameHub.Application.Dtos.Videojuego;
using GameHub.Application.Interface.Repository;
using GameHub.Application.Interface.Service;
using GameHub.Domain.Entities;

namespace GameHub.Application.Service
{
    public class VideojuegoService : IVideojuegoService
    {
        private readonly IVideojuegoRepository _repository;
        private readonly IGeneroRepository _generoRepository;
        private readonly IPlataformaRepository _plataformaRepository;
        private readonly IImageStorageService _imageStorageService;
        private readonly IMapper _mapper;

        public VideojuegoService(
            IVideojuegoRepository repository,
            IGeneroRepository generoRepository,
            IPlataformaRepository plataformaRepository,
            IImageStorageService imageStorageService,
            IMapper mapper)
        {
            _repository = repository;
            _generoRepository = generoRepository;
            _plataformaRepository = plataformaRepository;
            _imageStorageService = imageStorageService;
            _mapper = mapper;
        }

        // ─────────────────────────────────────────────
        //  CREAR
        // ─────────────────────────────────────────────
        public async Task<VideojuegoDto> CrearAsync(VideojuegoCrearDto dto, string imagenUrl)
        {
            if (string.IsNullOrEmpty(imagenUrl))
                throw new InvalidOperationException("Se requiere una imagen.");

            // Validar que el género existe
            var genero = await _generoRepository.ObtenerPorIdAsync(dto.GeneroId);
            if (genero == null)
                throw new KeyNotFoundException($"El género con ID {dto.GeneroId} no existe.");

            // Validar que todas las plataformas existen
            foreach (var plataformaId in dto.PlataformaIds)
            {
                var plataforma = await _plataformaRepository.ObtenerPorIdAsync(plataformaId);
                if (plataforma == null)
                    throw new KeyNotFoundException($"La plataforma con ID {plataformaId} no existe.");
            }

            // Mapear entidad base
            var registro = _mapper.Map<Videojuego>(dto);
            registro.UrlImagen = imagenUrl;

            // Crear relaciones muchos-a-muchos con plataformas
            foreach (var plataformaId in dto.PlataformaIds)
            {
                registro.VideojuegoPlataformas.Add(new VideojuegoPlataforma
                {
                    PlataformaId = plataformaId
                });
            }

            try
            {
                await _repository.CrearAsync(registro);

                // Recargar con relaciones para mapear correctamente
                var registroCompleto = await _repository.ObtenerPorIdAsync(registro.Id);
                return _mapper.Map<VideojuegoDto>(registroCompleto);
            }
            catch
            {
                if (!string.IsNullOrEmpty(imagenUrl))
                    await _imageStorageService.EliminarImagenAsync(imagenUrl);

                throw;
            }
        }

        // ─────────────────────────────────────────────
        //  ACTUALIZAR
        // ─────────────────────────────────────────────
        public async Task<VideojuegoDto> ActualizarAsync(int id, VideojuegoEditarDto dto, string? nuevaImagenUrl)
        {
            var registro = await _repository.ObtenerPorIdAsync(id);
            if (registro == null)
                throw new InvalidOperationException("Registro no encontrado.");

            // Validar que el género existe
            var genero = await _generoRepository.ObtenerPorIdAsync(dto.GeneroId);
            if (genero == null)
                throw new KeyNotFoundException($"El género con ID {dto.GeneroId} no existe.");

            // Validar que todas las plataformas existen
            foreach (var plataformaId in dto.PlataformaIds)
            {
                var plataforma = await _plataformaRepository.ObtenerPorIdAsync(plataformaId);
                if (plataforma == null)
                    throw new KeyNotFoundException($"La plataforma con ID {plataformaId} no existe.");
            }

            var imagenAnterior = registro.UrlImagen;

            // Aplicar cambios escalares (mapper ignora UserId y VideojuegoPlataformas)
            _mapper.Map(dto, registro);

            if (!string.IsNullOrEmpty(nuevaImagenUrl))
                registro.UrlImagen = nuevaImagenUrl;

            try
            {
                // Actualizar propiedades escalares + reemplazar plataformas en una sola operación
                // Esto maneja correctamente el change tracker de EF para evitar conflictos de FK
                await _repository.ActualizarConPlataformasAsync(registro, dto.PlataformaIds);

                if (!string.IsNullOrEmpty(nuevaImagenUrl) && !string.IsNullOrEmpty(imagenAnterior))
                    await _imageStorageService.EliminarImagenAsync(imagenAnterior);

                // Recargar con relaciones para devolver DTO completo
                var registroActualizado = await _repository.ObtenerPorIdAsync(id);
                return _mapper.Map<VideojuegoDto>(registroActualizado!);
            }
            catch
            {
                if (!string.IsNullOrEmpty(nuevaImagenUrl))
                    await _imageStorageService.EliminarImagenAsync(nuevaImagenUrl);

                throw;
            }
        }

        // ─────────────────────────────────────────────
        //  CONSULTAS (sin cambios funcionales)
        // ─────────────────────────────────────────────
        public async Task<IEnumerable<VideojuegoDto>> BuscarVideojuegoDtosAsync(string valor, int pagina, int tamano)
        {
            var registros = await _repository.BuscarPaginadoAsync(valor, pagina, tamano);
            return _mapper.Map<IEnumerable<VideojuegoDto>>(registros);
        }

        public async Task EliminarAsync(int id)
        {
            if (id <= 0)
                throw new ArgumentException("El ID del videojuego debe ser mayor que cero.", nameof(id));

            var registro = await _repository.ObtenerPorIdAsync(id);
            if (registro == null)
                throw new KeyNotFoundException("Registro no encontrado.");

            await _repository.EliminarAsync(id);

            if (!string.IsNullOrEmpty(registro.UrlImagen))
                await _imageStorageService.EliminarImagenAsync(registro.UrlImagen);
        }

        public async Task<int> ContarAsync() => await _repository.ContarAsync();

        public async Task<int> ContarBusquedaAsync(string valor) => await _repository.ContarBusquedaAsync(valor);

        public async Task<VideojuegoDto?> ObtenerPorIdAsync(int id)
        {
            if (id <= 0)
                throw new ArgumentException("El ID del videojuego debe ser mayor que cero.", nameof(id));

            var registro = await _repository.ObtenerPorIdAsync(id);
            if (registro == null)
                throw new KeyNotFoundException("Registro no encontrado.");

            return _mapper.Map<VideojuegoDto>(registro);
        }

        public async Task<IEnumerable<VideojuegoDto>> ObtenerVideojuegoDtosAsync(int pagina, int tamano)
        {
            var registros = await _repository.ObtenerPaginadoAsync(pagina, tamano);
            return _mapper.Map<IEnumerable<VideojuegoDto>>(registros);
        }

        public async Task<IEnumerable<VideojuegoDto>> ObtenerPorUsuarioPaginadoAsync(string userId, int pagina, int tamano)
        {
            var registros = await _repository.ObtenerPorUsuarioAsync(userId, pagina, tamano);
            return _mapper.Map<IEnumerable<VideojuegoDto>>(registros);
        }

        public async Task<int> ContarPorUsuarioAsync(string userId) => await _repository.ContarPorUsuarioAsync(userId);
    }
}