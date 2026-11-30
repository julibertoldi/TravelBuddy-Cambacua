using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Shouldly;
using TravelBuddy.Experiencias;
using TravelBuddy.Users;
using Volo.Abp.Authorization;
using Volo.Abp.Identity;
using Volo.Abp.Security.Claims;
using Xunit;

namespace TravelBuddy.Experiencias.Tests;

public class ExperienciaAppService_Tests : TravelBuddyApplicationTestBase<TravelBuddyApplicationTestModule>
{
    private readonly IExperienciaAppService _service;
    private readonly IdentityUserManager _userManager;
    private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;

    public ExperienciaAppService_Tests()
    {
        _service = GetRequiredService<IExperienciaAppService>();
        _userManager = GetRequiredService<IdentityUserManager>();
        _currentPrincipalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    [Fact]
    public async Task Create_sets_the_current_user_as_author()
    {
        var author = await CreateUserAsync();
        using (LoginAs(author.Id))
        {
            var created = await _service.CreateAsync(Input());

            created.UsuarioId.ShouldBe(author.Id);
            created.AutorNombre.ShouldBe(author.Name + " " + author.Surname);
            created.AutorFotoUrl.ShouldBe(author.GetProfilePicture());
        }
    }

    [Fact]
    public async Task Author_can_edit_own_experience()
    {
        var author = await CreateUserAsync();
        using (LoginAs(author.Id))
        {
            var created = await _service.CreateAsync(Input());
            var updated = await _service.UpdateAsync(created.Id, Input(title: "Actualizada"));

            updated.Titulo.ShouldBe("Actualizada");
        }
    }

    [Fact]
    public async Task Editing_another_users_experience_is_rejected()
    {
        var author = await CreateUserAsync();
        ExperienciaDto created;
        using (LoginAs(author.Id))
        {
            created = await _service.CreateAsync(Input());
        }

        using (LoginAs(Guid.NewGuid()))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(
                () => _service.UpdateAsync(created.Id, Input()));
        }
    }

    [Fact]
    public async Task Author_can_delete_own_experience()
    {
        var author = await CreateUserAsync();
        using (LoginAs(author.Id))
        {
            var created = await _service.CreateAsync(Input());

            await _service.DeleteAsync(created.Id);

            await Should.ThrowAsync<Volo.Abp.Domain.Entities.EntityNotFoundException>(
                () => _service.GetAsync(created.Id));
        }
    }

    [Fact]
    public async Task Deleting_another_users_experience_is_rejected()
    {
        var author = await CreateUserAsync();
        ExperienciaDto created;
        using (LoginAs(author.Id))
        {
            created = await _service.CreateAsync(Input());
        }

        using (LoginAs(Guid.NewGuid()))
        {
            await Should.ThrowAsync<AbpAuthorizationException>(
                () => _service.DeleteAsync(created.Id));
        }
    }

    [Fact]
    public async Task List_includes_experiences_from_other_users_and_author_details()
    {
        var author = await CreateUserAsync();
        var reader = await CreateUserAsync();
        var destinoId = Guid.NewGuid();
        using (LoginAs(author.Id))
        {
            await _service.CreateAsync(Input(destinationId: destinoId));
        }

        using (LoginAs(reader.Id))
        {
            var result = await _service.GetListAsync(new ExperienciaGetListInput
            {
                DestinoId = destinoId
            });

            result.TotalCount.ShouldBe(1);
            result.Items.ShouldContain(item =>
                item.UsuarioId == author.Id &&
                item.AutorNombre == author.Name + " " + author.Surname);
        }
    }

    [Fact]
    public async Task List_filters_by_category()
    {
        var author = await CreateUserAsync();
        using (LoginAs(author.Id))
        {
            await _service.CreateAsync(Input(rating: ExperienciaValoracion.Mala));
            await _service.CreateAsync(Input(rating: ExperienciaValoracion.Excelente));

            var result = await _service.GetListAsync(new ExperienciaGetListInput
            {
                Categoria = ExperienciaCategoria.Positiva
            });

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Valoracion.ShouldBe(ExperienciaValoracion.Excelente);
        }
    }

    [Fact]
    public async Task List_searches_title_content_and_keywords()
    {
        var author = await CreateUserAsync();
        using (LoginAs(author.Id))
        {
            await _service.CreateAsync(Input(title: "Aventura", keywords: "montaña"));
            await _service.CreateAsync(Input(title: "Playa", content: "senderismo"));
            await _service.CreateAsync(Input(title: "Ciudad"));

            var result = await _service.GetListAsync(new ExperienciaGetListInput
            {
                PalabrasClave = "senderismo"
            });

            result.TotalCount.ShouldBe(1);
            result.Items.Single().Titulo.ShouldBe("Playa");

            var titleResult = await _service.GetListAsync(new ExperienciaGetListInput
            {
                PalabrasClave = "aventura"
            });
            titleResult.Items.Single().Titulo.ShouldBe("Aventura");

            var keywordsResult = await _service.GetListAsync(new ExperienciaGetListInput
            {
                PalabrasClave = "montaña"
            });
            keywordsResult.Items.Single().Titulo.ShouldBe("Aventura");
        }
    }

    private async Task<IdentityUser> CreateUserAsync()
    {
        var id = Guid.NewGuid();
        var suffix = id.ToString("N")[..12];
        var user = new IdentityUser(id, $"exp_{suffix}", $"{suffix}@test.com")
        {
            Name = "Ana",
            Surname = "Gomez"
        };
        user.SetProfilePicture("/api/profile-pictures/avatar.png");
        (await _userManager.CreateAsync(user)).CheckErrors();
        return user;
    }

    private IDisposable LoginAs(Guid userId)
    {
        var claims = new List<Claim>
        {
            new(AbpClaimTypes.UserId, userId.ToString()),
            new(AbpClaimTypes.UserName, "experience-user")
        };
        return _currentPrincipalAccessor.Change(
            new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")));
    }

    private static CreateUpdateExperienciaDto Input(
        string title = "Viaje",
        string content = "Una experiencia excelente",
        ExperienciaValoracion rating = ExperienciaValoracion.Buena,
    string? keywords = null,
    Guid? destinationId = null)
    {
        return new CreateUpdateExperienciaDto
        {
        DestinoId = destinationId ?? Guid.NewGuid(),
            Titulo = title,
            Contenido = content,
            Valoracion = rating,
            PalabrasClave = keywords
        };
    }
}
