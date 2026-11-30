using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using TravelBuddy.Users;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace TravelBuddy.Calificaciones
{
    [Authorize]
    public class CalificacionAppService :
        CrudAppService<
            Calificacion,
            CalificacionDto,
            Guid,
            CalificacionGetListInput,
            CreateUpdateCalificacionDto>,
        ICalificacionAppService
    {
        private readonly IdentityUserManager _userManager;

        public CalificacionAppService(
            IRepository<Calificacion, Guid> repository,
            IdentityUserManager userManager)
            : base(repository)
        {
            _userManager = userManager;
        }

        public override async Task<CalificacionDto> CreateAsync(CreateUpdateCalificacionDto input)
        {
            var usuarioId = CurrentUser.Id ?? throw new UserFriendlyException("Debe iniciar sesión para calificar.");
            var query = await Repository.GetQueryableAsync();
            if (await AsyncExecuter.AnyAsync(
                    query,
                    x => x.DestinoId == input.DestinoId && x.UsuarioId == usuarioId))
            {
                throw new UserFriendlyException("Ya existe una calificación tuya para este destino.");
            }

            var entity = new Calificacion(
                GuidGenerator.Create(),
                input.DestinoId,
                usuarioId,
                input.Estrellas,
                input.Titulo,
                input.Comentario,
                input.PalabrasClave
            );

            await Repository.InsertAsync(entity, autoSave: true);
            return ObjectMapper.Map<Calificacion, CalificacionDto>(entity);
        }

        public override async Task<Volo.Abp.Application.Dtos.PagedResultDto<CalificacionDto>> GetListAsync(
            CalificacionGetListInput input)
        {
            var result = await base.GetListAsync(input);
            foreach (var review in result.Items)
            {
                var author = await _userManager.FindByIdAsync(review.UsuarioId.ToString());
                if (author == null)
                {
                    throw new Volo.Abp.Domain.Entities.EntityNotFoundException(
                        typeof(IdentityUser),
                        review.UsuarioId);
                }

                var authorName = string.Join(
                    " ",
                    new[] { author.Name, author.Surname }.Where(value => !string.IsNullOrWhiteSpace(value)));
                review.AutorNombre = string.IsNullOrWhiteSpace(authorName)
                    ? author.UserName ?? string.Empty
                    : authorName;
                review.AutorFotoUrl = author.GetProfilePicture();
            }

            return result;
        }

        public override async Task<CalificacionDto> UpdateAsync(Guid id, CreateUpdateCalificacionDto input)
        {
            var entity = await Repository.GetAsync(id);
            EnsureOwner(entity);

            entity.SetEstrellas(input.Estrellas);
            entity.SetTitulo(input.Titulo);
            entity.SetComentario(input.Comentario);
            entity.SetPalabrasClave(input.PalabrasClave);

            await Repository.UpdateAsync(entity, autoSave: true);
            return ObjectMapper.Map<Calificacion, CalificacionDto>(entity);
        }

        public override async Task DeleteAsync(Guid id)
        {
            var entity = await Repository.GetAsync(id);
            EnsureOwner(entity);

            await Repository.DeleteAsync(entity, autoSave: true);
        }

        public async Task<CalificacionPromedioDto> GetPromedioByDestinoAsync(Guid destinoId)
        {
            var query = await Repository.GetQueryableAsync();

            var filteredQuery = query.Where(x => x.DestinoId == destinoId);

            var total = await AsyncExecuter.CountAsync(filteredQuery);

            if (total == 0)
            {
                return new CalificacionPromedioDto();
            }

            var sum = await AsyncExecuter.SumAsync(
                filteredQuery,
                x => x.Estrellas
            );

            return new CalificacionPromedioDto
            {
                TotalCalificaciones = total,
                Promedio = (double)sum / total
            };
        }

        protected override async Task<IQueryable<Calificacion>> CreateFilteredQueryAsync(CalificacionGetListInput input)
        {
            var query = await base.CreateFilteredQueryAsync(input);

            if (input.DestinoId.HasValue)
            {
                query = query.Where(x => x.DestinoId == input.DestinoId.Value);
            }

            return query;
        }

        private void EnsureOwner(Calificacion entity)
        {
            if (CurrentUser.Id != entity.UsuarioId)
            {
                throw new AbpAuthorizationException();
            }
        }
    }
}