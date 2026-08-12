using GameHub.Application.Interface.Repository;
using GameHub.Domain.Entities;
using GameHub.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GameHub.Infrastructure.Repository
{
    public class VideojuegoRepository : IVideojuegoRepository
    {
        private readonly ApplicationDbContext _context;

        public VideojuegoRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<Videojuego?> ObtenerPorIdAsync(int id)
        {
            return await _context.Videojuegos
                .Include(v => v.Genero)
                .Include(v => v.User)
                .Include(v => v.VideojuegoPlataformas)
                    .ThenInclude(vp => vp.Plataforma)
                .FirstOrDefaultAsync(v => v.Id == id);
        }

        public async Task<IEnumerable<Videojuego>> ObtenerPaginadoAsync(int pagina, int tamano)
        {
            return await _context.Videojuegos
                .Include(v => v.Genero)
                .Include(v => v.User)
                .Include(v => v.VideojuegoPlataformas)
                    .ThenInclude(vp => vp.Plataforma)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .ToListAsync();
        }

        public async Task<IEnumerable<Videojuego>> BuscarPaginadoAsync(string valor, int pagina, int tamano)
        {
            return await _context.Videojuegos
                .Include(v => v.Genero)
                .Include(v => v.User)
                .Include(v => v.VideojuegoPlataformas)
                    .ThenInclude(vp => vp.Plataforma)
                .Where(v => v.Titulo.Contains(valor) || v.Descripcion.Contains(valor))
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .ToListAsync();
        }

        public async Task<int> ContarAsync()
        {
            return await _context.Videojuegos.CountAsync();
        }

        public async Task<int> ContarBusquedaAsync(string valor)
        {
            return await _context.Videojuegos
                .Where(v => v.Titulo.Contains(valor) || v.Descripcion.Contains(valor))
                .CountAsync();
        }

        public async Task<Videojuego> CrearAsync(Videojuego videojuego)
        {
            _context.Videojuegos.Add(videojuego);
            await _context.SaveChangesAsync();

            return videojuego;
        }

        public async Task ActualizarAsync(Videojuego videojuego)
        {
            _context.Videojuegos.Update(videojuego);
            await _context.SaveChangesAsync();
        }

        public async Task EliminarAsync(int id)
        {
            // Borrar plataformas primero para evitar error de FK (Restrict)
            await EliminarPlataformasAsync(id);

            // Borrar el videojuego de forma directa, saltándose el Change Tracker
            await _context.Videojuegos
                .Where(v => v.Id == id)
                .ExecuteDeleteAsync();
        }

        public async Task<IEnumerable<Videojuego>> ObtenerPorUsuarioAsync(string userId, int pagina, int tamano)
        {
            return await _context.Videojuegos
                .Include(v => v.Genero)
                .Include(v => v.User)
                .Include(v => v.VideojuegoPlataformas)
                    .ThenInclude(vp => vp.Plataforma)
                .Where(v => v.UserId == userId)
                .Skip((pagina - 1) * tamano)
                .Take(tamano)
                .ToListAsync();
        }

        public async Task<int> ContarPorUsuarioAsync(string userId)
        {
            return await _context.Videojuegos
                .CountAsync(v => v.UserId == userId);
        }

        public async Task EliminarPlataformasAsync(int videojuegoId)
        {
            // Elimina directamente en BD sin necesidad de cargar las entidades en memoria
            await _context.VideojuegoPlataformas
                .Where(vp => vp.VideojuegoId == videojuegoId)
                .ExecuteDeleteAsync();
        }

        public async Task ActualizarConPlataformasAsync(Videojuego videojuego, List<int> nuevosPlataformaIds)
        {
            // 1. Desligar del change tracker las plataformas que EF cargó al hacer el Include
            //    Si no, EF intentará manejar esas entidades junto con el Update y entrará en conflicto
            var trackedVPs = _context.ChangeTracker
                .Entries<VideojuegoPlataforma>()
                .Where(e => e.Entity.VideojuegoId == videojuego.Id)
                .ToList();
            foreach (var entry in trackedVPs)
                entry.State = EntityState.Detached;

            // 2. Limpiar la colección en memoria para que Update() no intente tocar las relaciones
            videojuego.VideojuegoPlataformas = new List<VideojuegoPlataforma>();

            // 3. Actualizar solo las propiedades escalares del videojuego
            _context.Videojuegos.Update(videojuego);
            await _context.SaveChangesAsync();

            // 4. Borrar las plataformas antiguas de la BD directamente
            await _context.VideojuegoPlataformas
                .Where(vp => vp.VideojuegoId == videojuego.Id)
                .ExecuteDeleteAsync();

            // 5. Insertar las nuevas plataformas seleccionadas
            if (nuevosPlataformaIds.Any())
            {
                var nuevas = nuevosPlataformaIds.Select(pid => new VideojuegoPlataforma
                {
                    VideojuegoId = videojuego.Id,
                    PlataformaId = pid
                }).ToList();
                await _context.VideojuegoPlataformas.AddRangeAsync(nuevas);
                await _context.SaveChangesAsync();
            }
        }
    }
}