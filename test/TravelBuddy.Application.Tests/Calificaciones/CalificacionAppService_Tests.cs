using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Shouldly;
using TravelBuddy.Users;
using Volo.Abp;
using Volo.Abp.AuditLogging;
using Volo.Abp.Auditing;
using TravelBuddy.Calificaciones;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Security.Claims;
using Volo.Abp.Uow;
using Xunit;

namespace TravelBuddy.Application.Tests.Calificaciones;

public class CalificacionAppService_Tests : TravelBuddyApplicationTestBase<TravelBuddyApplicationTestModule>
{
    private readonly ICalificacionAppService _service;
    private readonly IRepository<Calificacion, Guid> _repository;
    private readonly IRepository<AuditLog, Guid> _auditLogRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;
    private readonly IdentityUserManager _userManager;

    public CalificacionAppService_Tests()
    {
        _service = GetRequiredService<ICalificacionAppService>();
        _repository = GetRequiredService<IRepository<Calificacion, Guid>>();
        _auditLogRepository = GetRequiredService<IRepository<AuditLog, Guid>>();
        _unitOfWorkManager = GetRequiredService<IUnitOfWorkManager>();
        _currentPrincipalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
        _userManager = GetRequiredService<IdentityUserManager>();
    }

    private IDisposable LoginAs(Guid userId)
    {
        var claims = new List<Claim>
        {
            new(AbpClaimTypes.UserId, userId.ToString()),
            new(AbpClaimTypes.UserName, "reviewer")
        };

        return _currentPrincipalAccessor.Change(
            new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")));
    }

    [Fact]
    public async Task Promedio_y_total_incluyen_calificaciones_de_todos_los_usuarios()
    {
        var destinoId = Guid.NewGuid();
        var currentUserId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();

        await _repository.InsertAsync(new Calificacion(
            Guid.NewGuid(), destinoId, currentUserId, 4, "Buena", "Comentario propio", string.Empty));
        await _repository.InsertAsync(new Calificacion(
            Guid.NewGuid(), destinoId, currentUserId, 2, "Regular", "Otro comentario propio", string.Empty));
        await _repository.InsertAsync(new Calificacion(
            Guid.NewGuid(), destinoId, otherUserId, 5, "Excelente", "Comentario de otra persona", string.Empty));

        using (LoginAs(currentUserId))
        {
            var result = await _service.GetPromedioByDestinoAsync(destinoId);

            result.TotalCalificaciones.ShouldBe(3);
            result.Promedio.ShouldBe(11d / 3);
        }
    }

    [Fact]
    public async Task El_listado_por_destino_incluye_calificaciones_y_autor_de_otros_usuarios()
    {
        var destinoId = Guid.NewGuid();
        var currentUser = await CreateUserAsync("Current");
        var otherUser = await CreateUserAsync("Other");

        await _repository.InsertAsync(new Calificacion(
            Guid.NewGuid(), destinoId, currentUser.Id, 4, "Propia", "Comentario propio", string.Empty));
        await _repository.InsertAsync(new Calificacion(
            Guid.NewGuid(), destinoId, otherUser.Id, 5, "Ajena", "Comentario visible", string.Empty));

        using (LoginAs(currentUser.Id))
        {
            var result = await _service.GetListAsync(new CalificacionGetListInput
            {
                DestinoId = destinoId,
                MaxResultCount = 100
            });

            result.TotalCount.ShouldBe(2);
            var otherReview = result.Items.Single(item => item.UsuarioId == otherUser.Id);
            otherReview.Comentario.ShouldBe("Comentario visible");
            otherReview.AutorNombre.ShouldBe("Other Apellido");
            otherReview.AutorFotoUrl.ShouldBe("/api/profile-pictures/other.png");
        }
    }

    [Fact]
    public async Task Rechaza_una_segunda_calificacion_del_mismo_usuario_y_destino()
    {
        var user = await CreateUserAsync("Reviewer");
        using (LoginAs(user.Id))
        {
            var input = new CreateUpdateCalificacionDto
            {
                DestinoId = Guid.NewGuid(),
                Estrellas = 4,
                Titulo = "Primera",
                Comentario = "Primera calificación",
                PalabrasClave = string.Empty
            };

            await _service.CreateAsync(input);
            await Should.ThrowAsync<UserFriendlyException>(() => _service.CreateAsync(input));
        }
    }

    [Fact]
    public async Task Rechaza_editar_calificacion_de_otro_usuario()
    {
        var owner = await CreateUserAsync("Owner");
        var review = new Calificacion(
            Guid.NewGuid(), Guid.NewGuid(), owner.Id, 4, "Original", "Comentario original", string.Empty);
        await _repository.InsertAsync(review);

        using (LoginAs(Guid.NewGuid()))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => _service.UpdateAsync(
                review.Id,
                new CreateUpdateCalificacionDto
                {
                    DestinoId = review.DestinoId,
                    Estrellas = 1,
                    Titulo = "Alterada",
                    Comentario = "Intento de cambio",
                    PalabrasClave = string.Empty
                }));
        }
    }

    [Fact]
    public async Task Rechaza_eliminar_calificacion_de_otro_usuario()
    {
        var owner = await CreateUserAsync("Owner");
        var review = new Calificacion(
            Guid.NewGuid(), Guid.NewGuid(), owner.Id, 4, "Original", "Comentario original", string.Empty);
        await _repository.InsertAsync(review);

        using (LoginAs(Guid.NewGuid()))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(() => _service.DeleteAsync(review.Id));
        }

        (await _repository.GetAsync(review.Id)).ShouldNotBeNull();
    }

    [Fact]
    public async Task Alta_cambio_y_baja_de_calificacion_quedan_en_entity_history()
    {
        using (LoginAs(Guid.NewGuid()))
        {
            var input = new CreateUpdateCalificacionDto
            {
                DestinoId = Guid.NewGuid(),
                Estrellas = 4,
                Titulo = "Primera opinión",
                Comentario = "Comentario inicial",
                PalabrasClave = "viaje"
            };

            var created = await _service.CreateAsync(input);
            input.Estrellas = 5;
            input.Comentario = "Comentario actualizado";
            await _service.UpdateAsync(created.Id, input);
            await _service.DeleteAsync(created.Id);
        }

        using (var uow = _unitOfWorkManager.Begin())
        {
            var auditLogsQuery = await _auditLogRepository.WithDetailsAsync(x => x.EntityChanges);
            var changes = auditLogsQuery
                .ToList()
                .SelectMany(auditLog => auditLog.EntityChanges)
                .Where(change => change.EntityTypeFullName == typeof(Calificacion).FullName)
                .Select(change => change.ChangeType)
                .ToList();

            changes.ShouldContain(EntityChangeType.Created);
            changes.ShouldContain(EntityChangeType.Updated);
            changes.ShouldContain(EntityChangeType.Deleted);

            await uow.CompleteAsync();
        }
    }

    private async Task<IdentityUser> CreateUserAsync(string name)
    {
        var id = Guid.NewGuid();
        var suffix = id.ToString("N")[..12];
        var user = new IdentityUser(id, $"review_{suffix}", $"{suffix}@test.com")
        {
            Name = name,
            Surname = "Apellido"
        };
        user.SetProfilePicture("/api/profile-pictures/other.png");
        (await _userManager.CreateAsync(user)).CheckErrors();
        return user;
    }
}
