using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using TravelBuddy.Users;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;

namespace TravelBuddy.Experiencias;

[Authorize]
public class ExperienciaAppService : ApplicationService, IExperienciaAppService
{
    private readonly IRepository<Experiencia, Guid> _repository;
    private readonly IdentityUserManager _userManager;

    public ExperienciaAppService(
        IRepository<Experiencia, Guid> repository,
        IdentityUserManager userManager)
    {
        _repository = repository;
        _userManager = userManager;
    }

    public async Task<ExperienciaDto> CreateAsync(CreateUpdateExperienciaDto input)
    {
        var usuarioId = CurrentUser.Id
            ?? throw new AbpAuthorizationException("Se requiere una sesión para crear una experiencia.");
        var entity = new Experiencia(
            GuidGenerator.Create(),
            input.DestinoId,
            usuarioId,
            input.Titulo,
            input.Contenido,
            input.Valoracion,
            input.PalabrasClave);

        await _repository.InsertAsync(entity, autoSave: true);
        return await MapToDtoAsync(entity);
    }

    public async Task<ExperienciaDto> UpdateAsync(Guid id, CreateUpdateExperienciaDto input)
    {
        var entity = await _repository.GetAsync(id);
        EnsureOwner(entity);

        entity.SetDestinoId(input.DestinoId);
        entity.SetTitulo(input.Titulo);
        entity.SetContenido(input.Contenido);
        entity.SetValoracion(input.Valoracion);
        entity.SetPalabrasClave(input.PalabrasClave);

        await _repository.UpdateAsync(entity, autoSave: true);
        return await MapToDtoAsync(entity);
    }

    public async Task DeleteAsync(Guid id)
    {
        var entity = await _repository.GetAsync(id);
        EnsureOwner(entity);
        await _repository.DeleteAsync(entity, autoSave: true);
    }

    public async Task<ExperienciaDto> GetAsync(Guid id)
    {
        var entity = await _repository.GetAsync(id);
        return await MapToDtoAsync(entity);
    }

    public async Task<Volo.Abp.Application.Dtos.PagedResultDto<ExperienciaDto>> GetListAsync(
        ExperienciaGetListInput input)
    {
        var query = await _repository.GetQueryableAsync();

        if (input.DestinoId.HasValue)
        {
            query = query.Where(x => x.DestinoId == input.DestinoId.Value);
        }

        if (input.Categoria.HasValue)
        {
            query = input.Categoria.Value switch
            {
                ExperienciaCategoria.Positiva => query.Where(x =>
                    x.Valoracion == ExperienciaValoracion.Buena ||
                    x.Valoracion == ExperienciaValoracion.MuyBuena ||
                    x.Valoracion == ExperienciaValoracion.Excelente),
                ExperienciaCategoria.Neutral => query.Where(x =>
                    x.Valoracion == ExperienciaValoracion.Regular),
                ExperienciaCategoria.Negativa => query.Where(x =>
                    x.Valoracion == ExperienciaValoracion.Mala),
                _ => throw new BusinessException("TravelBuddy:Experiencia:CategoriaInvalida")
            };
        }

        if (!string.IsNullOrWhiteSpace(input.PalabrasClave))
        {
            var keyword = input.PalabrasClave.Trim().ToLowerInvariant();
            query = query.Where(x =>
                x.Titulo.ToLower().Contains(keyword) ||
                x.Contenido.ToLower().Contains(keyword) ||
                x.PalabrasClave.ToLower().Contains(keyword));
        }

        var totalCount = await AsyncExecuter.CountAsync(query);
        var entities = await AsyncExecuter.ToListAsync(
            query.OrderByDescending(x => x.CreationTime)
                .ThenByDescending(x => x.Id)
                .Skip(input.SkipCount)
                .Take(input.MaxResultCount));

        var items = new System.Collections.Generic.List<ExperienciaDto>(entities.Count);
        foreach (var entity in entities)
        {
            items.Add(await MapToDtoAsync(entity));
        }

        return new Volo.Abp.Application.Dtos.PagedResultDto<ExperienciaDto>(totalCount, items);
    }

    private void EnsureOwner(Experiencia entity)
    {
        if (CurrentUser.Id != entity.UsuarioId)
        {
            throw new AbpAuthorizationException();
        }
    }

    private async Task<ExperienciaDto> MapToDtoAsync(Experiencia entity)
    {
        var author = await _userManager.FindByIdAsync(entity.UsuarioId.ToString());
        if (author == null)
        {
            throw new EntityNotFoundException(typeof(IdentityUser), entity.UsuarioId);
        }

        var authorName = string.Join(
            " ",
            new[] { author.Name, author.Surname }.Where(value => !string.IsNullOrWhiteSpace(value)));

        return new ExperienciaDto
        {
            Id = entity.Id,
            CreationTime = entity.CreationTime,
            CreatorId = entity.CreatorId,
            DestinoId = entity.DestinoId,
            UsuarioId = entity.UsuarioId,
            Titulo = entity.Titulo,
            Contenido = entity.Contenido,
            Valoracion = entity.Valoracion,
            PalabrasClave = entity.PalabrasClave,
            AutorNombre = string.IsNullOrWhiteSpace(authorName) ? author.UserName ?? string.Empty : authorName,
            AutorFotoUrl = author.GetProfilePicture()
        };
    }
}
