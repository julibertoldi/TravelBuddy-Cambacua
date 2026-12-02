using Microsoft.AspNetCore.Identity;
using Shouldly;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Volo.Abp.Account;
using Volo.Abp.Identity;
using TravelBuddy.Users;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Security.Claims;
using Xunit;

namespace TravelBuddy.Users;

public class UserProfileAppService_Tests
    : TravelBuddyApplicationTestBase<TravelBuddyApplicationTestModule>
{
    private readonly IUserProfileAppService _service;
    private readonly IdentityUserManager _userManager;
    private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;
    private readonly IProfileAppService _accountProfileService;

    public UserProfileAppService_Tests()
    {
        _service = GetRequiredService<IUserProfileAppService>();
        _userManager = GetRequiredService<IdentityUserManager>();
        _currentPrincipalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
        _accountProfileService = GetRequiredService<IProfileAppService>();
    }

    private IDisposable LoginAs(Guid userId)
    {
        var claims = new List<Claim>
        {
            new Claim(AbpClaimTypes.UserId, userId.ToString()),
            new Claim(AbpClaimTypes.UserName, "testuser"),
            new Claim(AbpClaimTypes.Email, "test@test.com")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        return _currentPrincipalAccessor.Change(new ClaimsPrincipal(identity));
    }

    [Fact]
    public async Task Actualizar_El_Perfil_Correctamente()
    {
        // Prepara
        var user = new IdentityUser(Guid.NewGuid(), "juliana", "juliana@test.com");
        user.SetProfilePicture("/api/app/user-profile/profile-picture/legacy.jpg");
        (await _userManager.CreateAsync(user)).CheckErrors();

        // ejecuta
        using (LoginAs(user.Id))
        {
            await _service.UpdateMyProfileAsync(
                new UpdateUserProfileDto
                {
                    Email = user.Email!,
                    Nombre = "Juliana",
                    Apellido = "Bertoldi",
                    Preferencias = "playa"
                });
        }

        var updatedUser = await _userManager.GetByIdAsync(user.Id);

        updatedUser.UserName.ShouldBe("juliana");
        updatedUser.Name.ShouldBe("Juliana");
        updatedUser.Surname.ShouldBe("Bertoldi");
        updatedUser.Email.ShouldBe("juliana@test.com");

        updatedUser.GetProfilePicture().ShouldBe("/api/app/user-profile/profile-picture/legacy.jpg");
        updatedUser.GetPreferences().ShouldBe("playa");
    }

    [Fact]
    public async Task Obtener_El_Perfil_Completo()
    {
        var id = Guid.NewGuid();
        var user = new IdentityUser(id, "user_" + id.ToString("N")[..8], "user_" + id.ToString("N")[..8] + "@test.com")
        {
            Name = "Ana",
            Surname = "Gomez"
        };
        user.SetProfilePicture("https://example.com/foto.jpg");
        user.SetPreferences("montaña y playa");

        (await _userManager.CreateAsync(user)).CheckErrors();

        using (LoginAs(user.Id))
        {
            var profile = await _service.GetMyProfileAsync();

            profile.UserId.ShouldBe(user.Id);
            profile.UserName.ShouldBe(user.UserName);
            profile.Nombre.ShouldBe("Ana");
            profile.Apellido.ShouldBe("Gomez");
            profile.Email.ShouldBe(user.Email);
            profile.FotoPerfilUrl.ShouldBeNull();
            profile.Preferencias.ShouldBe("montaña y playa");
        }
    }

    [Fact]
    public async Task Obtener_El_Perfil_Publico()
    {
        var id = Guid.NewGuid();
        var user = new IdentityUser(id, "user_" + id.ToString("N")[..8], "user_" + id.ToString("N")[..8] + "@test.com")
        {
            Name = "Ana",
            Surname = "Gomez"
        };

        (await _userManager.CreateAsync(user)).CheckErrors();

        using (LoginAs(user.Id))
        {
            var profile = await _service.GetPublicProfileAsync(user.Id);

            profile.UserId.ShouldBe(user.Id);
            profile.Nombre.ShouldBe("Ana");
            profile.Apellido.ShouldBe("Gomez");
            profile.FotoPerfilUrl.ShouldBeNull();
        }
    }

    [Fact]
    public async Task NombreDeUsuario_DebePermanecerInmutable_AlActualizarPerfil()
    {
        var initialUsername = "inmutableUser";
        var user = new IdentityUser(Guid.NewGuid(), initialUsername, "inmutable@test.com")
        {
            Name = "NombreOriginal",
            Surname = "ApellidoOriginal"
        };
        (await _userManager.CreateAsync(user)).CheckErrors();

        using (LoginAs(user.Id))
        {
            await _service.UpdateMyProfileAsync(
                new UpdateUserProfileDto
                {
                    Email = user.Email!,
                    Nombre = "NuevoNombre",
                    Apellido = "NuevoApellido",
                });

            var profile = await _service.GetMyProfileAsync();

            // El username se mantiene inalterado y de solo lectura
            profile.UserName.ShouldBe(initialUsername);
            profile.Nombre.ShouldBe("NuevoNombre");
            profile.Apellido.ShouldBe("NuevoApellido");
        }

        var persistedUser = await _userManager.GetByIdAsync(user.Id);
        persistedUser.UserName.ShouldBe(initialUsername);
    }

    [Fact]
    public async Task Actualizar_Email_Valido()
    {
        var user = await CreateUserAsync("emailchange");

        using (LoginAs(user.Id))
        {
            await _service.UpdateMyProfileAsync(new UpdateUserProfileDto
            {
                Email = "nuevo-email@test.com",
                Nombre = "Nombre",
                Apellido = "Apellido"
            });
        }

        (await _userManager.GetByIdAsync(user.Id)).Email.ShouldBe("nuevo-email@test.com");
    }

    [Fact]
    public async Task Rechazar_Email_Duplicado()
    {
        var user = await CreateUserAsync("emailduplicate");
        var otherUser = await CreateUserAsync("emailowner");

        using (LoginAs(user.Id))
        {
            await Should.ThrowAsync<Exception>(() => _service.UpdateMyProfileAsync(new UpdateUserProfileDto
            {
                Email = otherUser.Email!,
                Nombre = "Nombre",
                Apellido = "Apellido"
            }));
        }

        (await _userManager.GetByIdAsync(user.Id)).Email.ShouldBe(user.Email);
    }

    [Fact]
    public async Task Rechazar_Email_Invalido()
    {
        var user = await CreateUserAsync("invalidemail");

        using (LoginAs(user.Id))
        {
            await Should.ThrowAsync<Volo.Abp.Validation.AbpValidationException>(() =>
                _service.UpdateMyProfileAsync(new UpdateUserProfileDto
                {
                    Email = "no-es-un-email",
                    Nombre = "Nombre",
                    Apellido = "Apellido"
                }));
        }

        (await _userManager.GetByIdAsync(user.Id)).Email.ShouldBe(user.Email);
    }

    [Fact]
    public async Task Perfil_ABP_Permite_Actualizar_Email()
    {
        await SeedUserSettingsAsync();
        var user = await CreateUserAsync("abpemail");
        (await GetRequiredService<Volo.Abp.Settings.ISettingProvider>()
            .GetOrNullAsync("Abp.Identity.User.IsEmailUpdateEnabled")).ShouldBe("True");

        using (LoginAs(user.Id))
        {
            var profile = await _accountProfileService.UpdateAsync(new UpdateProfileDto
            {
                UserName = user.UserName!,
                Email = "abp-new@test.com",
                PhoneNumber = user.PhoneNumber,
                Name = "Nombre",
                Surname = "Apellido"
            });
            profile.Email.ShouldBe("abp-new@test.com");
        }

        (await _userManager.GetByIdAsync(user.Id)).Email.ShouldBe("abp-new@test.com");
    }

    [Fact]
    public async Task Perfil_ABP_Rechaza_Cambiar_Username()
    {
        var user = await CreateUserAsync("abpusername");

        using (LoginAs(user.Id))
        {
            await Should.ThrowAsync<Volo.Abp.UserFriendlyException>(() =>
                _accountProfileService.UpdateAsync(new UpdateProfileDto
                {
                    UserName = "nuevo-username",
                    Email = user.Email!,
                    PhoneNumber = user.PhoneNumber,
                    Name = "Nombre",
                    Surname = "Apellido"
                }));
        }

        (await _userManager.GetByIdAsync(user.Id)).UserName.ShouldBe(user.UserName);
    }

    [Fact]
    public async Task Perfil_ABP_Rechaza_Cambiar_Telefono()
    {
        var user = await CreateUserAsync("abpphone");

        using (LoginAs(user.Id))
        {
            await Should.ThrowAsync<Volo.Abp.UserFriendlyException>(() =>
                _accountProfileService.UpdateAsync(new UpdateProfileDto
                {
                    UserName = user.UserName!,
                    Email = user.Email!,
                    PhoneNumber = "+5491122334455",
                    Name = "Nombre",
                    Surname = "Apellido"
                }));
        }

        (await _userManager.GetByIdAsync(user.Id)).PhoneNumber.ShouldBeNull();
    }

    [Fact]
    public async Task Cambiar_Contraseña_Correctamente()
    {
        var user = await CreateUserWithPasswordAsync("passwordchange");

        using (LoginAs(user.Id))
        {
            await _accountProfileService.ChangePasswordAsync(new ChangePasswordInput
            {
                CurrentPassword = "OldPassword1!",
                NewPassword = "NewPassword2!"
            });
        }

        var updatedUser = await _userManager.GetByIdAsync(user.Id);
        (await _userManager.CheckPasswordAsync(updatedUser, "NewPassword2!")).ShouldBeTrue();
    }

    [Fact]
    public async Task Rechazar_Cambio_De_Contraseña_Con_Contraseña_Actual_Incorrecta()
    {
        var user = await CreateUserWithPasswordAsync("wrongpassword");

        using (LoginAs(user.Id))
        {
            await Should.ThrowAsync<Exception>(() =>
                _accountProfileService.ChangePasswordAsync(new ChangePasswordInput
                {
                    CurrentPassword = "Incorrecta1!",
                    NewPassword = "NewPassword2!"
                }));
        }

        (await _userManager.CheckPasswordAsync(user, "OldPassword1!")).ShouldBeTrue();
    }

    [Fact]
    public async Task Eliminar_Cuenta_Con_Contraseña_Correcta_Y_Borra_La_Foto()
    {
        var user = await CreateUserWithPasswordAsync("deleteaccount");
        var blobName = Guid.NewGuid().ToString("N");
        user.SetProfilePicture($"/api/profile-pictures/{user.Id:D}/{blobName}");
        user.SetProfilePictureContentType("image/jpeg");
        (await _userManager.UpdateAsync(user)).CheckErrors();
        var blobContainer = GetRequiredService<Volo.Abp.BlobStoring.IBlobContainer<ProfilePictureContainer>>();
        await blobContainer.SaveAsync(blobName, new System.IO.MemoryStream([0xFF, 0xD8, 0xFF]), overrideExisting: false);

        using (LoginAs(user.Id))
        {
            await _service.DeleteMyAccountAsync(new DeleteMyAccountDto
            {
                Password = "OldPassword1!",
                ConfirmDeletion = true
            });
        }

        (await _userManager.FindByIdAsync(user.Id.ToString())).ShouldBeNull();
        (await blobContainer.ExistsAsync(blobName)).ShouldBeFalse();
    }

    [Fact]
    public async Task Rechazar_Eliminar_Cuenta_Con_Contraseña_Incorrecta()
    {
        var user = await CreateUserWithPasswordAsync("wrongdelete");

        using (LoginAs(user.Id))
        {
            await Should.ThrowAsync<Volo.Abp.UserFriendlyException>(() =>
                _service.DeleteMyAccountAsync(new DeleteMyAccountDto
                {
                    Password = "Incorrecta1!",
                    ConfirmDeletion = true
                }));
        }

        (await _userManager.FindByIdAsync(user.Id.ToString())).ShouldNotBeNull();
    }

    [Fact]
    public async Task Rechazar_Eliminar_Cuenta_Sin_Confirmacion()
    {
        var user = await CreateUserWithPasswordAsync("unconfirmeddelete");

        using (LoginAs(user.Id))
        {
            await Should.ThrowAsync<Volo.Abp.UserFriendlyException>(() =>
                _service.DeleteMyAccountAsync(new DeleteMyAccountDto
                {
                    Password = "OldPassword1!",
                    ConfirmDeletion = false
                }));
        }

        (await _userManager.FindByIdAsync(user.Id.ToString())).ShouldNotBeNull();
    }

    [Fact]
    public async Task No_Permitir_Eliminar_Al_Unico_Administrador()
    {
        var user = await CreateUserWithPasswordAsync("lastadmin");
        var roleManager = GetRequiredService<IdentityRoleManager>();
        if (await roleManager.FindByNameAsync("admin") == null)
        {
            (await roleManager.CreateAsync(new IdentityRole(Guid.NewGuid(), "admin"))).CheckErrors();
        }

        var unitOfWorkManager = GetRequiredService<Volo.Abp.Uow.IUnitOfWorkManager>();
        using (var unitOfWork = unitOfWorkManager.Begin(new Volo.Abp.Uow.AbpUnitOfWorkOptions(), requiresNew: true))
        {
            var administrators = await _userManager.GetUsersInRoleAsync("admin");
            foreach (var administrator in administrators)
            {
                (await _userManager.RemoveFromRoleAsync(administrator, "admin")).CheckErrors();
            }

            var trackedUser = await _userManager.GetByIdAsync(user.Id);
            (await _userManager.AddToRoleAsync(trackedUser, "admin")).CheckErrors();
            await unitOfWork.CompleteAsync();
        }

        using (LoginAs(user.Id))
        {
            var exception = await Should.ThrowAsync<Volo.Abp.UserFriendlyException>(() =>
                _service.DeleteMyAccountAsync(new DeleteMyAccountDto
                {
                    Password = "OldPassword1!",
                    ConfirmDeletion = true
                }));
            exception.Message.ShouldContain("única cuenta administradora");
        }

        (await _userManager.FindByIdAsync(user.Id.ToString())).ShouldNotBeNull();
    }

    [Fact]
    public async Task Registro_Asigna_El_Rol_Predeterminado_Usuario()
    {
        await SeedUserSettingsAsync();
        var username = "register_" + Guid.NewGuid().ToString("N")[..8];
        var accountService = GetRequiredService<IAccountAppService>();

        var registeredUser = await accountService.RegisterAsync(new RegisterDto
        {
            UserName = username,
            EmailAddress = $"{username}@test.com",
            Password = "Register1!",
            AppName = "TravelBuddy"
        });

        var user = await _userManager.GetByIdAsync(registeredUser.Id);
        (await _userManager.IsInRoleAsync(user, "Usuario")).ShouldBeTrue();
        var defaultRole = await GetRequiredService<IdentityRoleManager>().FindByNameAsync("Usuario")
                          ?? throw new InvalidOperationException("No se creó el rol Usuario.");
        defaultRole.IsDefault.ShouldBeTrue();
    }

    [Fact]
    public async Task Perfil_Publico_Devuelve_Nombre_Apellido_Y_Foto()
    {
        var id = Guid.NewGuid();
        var blobName = Guid.NewGuid().ToString("N");
        var user = new IdentityUser(id, $"public_{id:N}"[..15], $"{id:N}@test.com")
        {
            Name = "Ana",
            Surname = "Gomez"
        };
        user.SetProfilePicture($"/api/profile-pictures/{user.Id:D}/{blobName}");
        (await _userManager.CreateAsync(user)).CheckErrors();

        using (LoginAs(user.Id))
        {
            var profile = await _service.GetPublicProfileAsync(user.Id);

            profile.Nombre.ShouldBe("Ana");
            profile.Apellido.ShouldBe("Gomez");
            profile.FotoPerfilUrl.ShouldBe($"/api/profile-pictures/{user.Id:D}/{blobName}");
        }
    }

    private async Task<IdentityUser> CreateUserAsync(string name)
    {
        var id = Guid.NewGuid();
        var user = new IdentityUser(id, $"{name}_{id:N}"[..20], $"{id:N}@test.com");
        (await _userManager.CreateAsync(user)).CheckErrors();
        return user;
    }

    private async Task<IdentityUser> CreateUserWithPasswordAsync(string name)
    {
        var id = Guid.NewGuid();
        var user = new IdentityUser(id, $"{name}_{id:N}"[..20], $"{id:N}@test.com");
        (await _userManager.CreateAsync(user, "OldPassword1!")).CheckErrors();
        return user;
    }

    private Task SeedUserSettingsAsync() =>
        GetRequiredService<TravelBuddy.Data.TravelBuddyUserDataSeedContributor>()
            .SeedAsync(new Volo.Abp.Data.DataSeedContext());
}
   
