using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TravelBuddy.Users;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Identity;
using Xunit;

namespace TravelBuddy.Application.Tests.Users;

public class TravelBuddyIdentityUserAppService_Tests
    : TravelBuddyApplicationTestBase<TravelBuddyApplicationTestModule>
{
    private readonly IIdentityUserAppService _service;
    private readonly IdentityUserManager _userManager;

    protected override void AfterAddApplication(IServiceCollection services)
    {
        services.AddAlwaysAllowAuthorization();
    }

    public TravelBuddyIdentityUserAppService_Tests()
    {
        _service = GetRequiredService<IIdentityUserAppService>();
        _userManager = GetRequiredService<IdentityUserManager>();
    }

    [Fact]
    public async Task UpdateAsync_Should_Reject_Username_Changes()
    {
        var user = new IdentityUser(Guid.NewGuid(), "unchangeable", "unchangeable@test.com");
        (await _userManager.CreateAsync(user)).CheckErrors();

        var exception = await Should.ThrowAsync<UserFriendlyException>(() =>
            _service.UpdateAsync(user.Id, new IdentityUserUpdateDto
            {
                UserName = "changed",
                Name = "Test",
                Surname = "User",
                Email = user.Email!,
                IsActive = true,
                LockoutEnabled = true
            }));

        exception.Message.ShouldContain("El nombre de usuario no se puede modificar");
        (await _userManager.GetByIdAsync(user.Id)).UserName.ShouldBe("unchangeable");
    }
}