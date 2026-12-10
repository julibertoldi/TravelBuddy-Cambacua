using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Volo.Abp.Account;
using Volo.Abp.Account.Emailing;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;

namespace TravelBuddy.Users;

[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IAccountAppService), typeof(AccountAppService), typeof(TravelBuddyAccountAppService))]
public class TravelBuddyAccountAppService : AccountAppService
{
    private const string DefaultUserRoleName = "Usuario";

    private readonly IdentityUserManager _userManager;
    private readonly IdentityRoleManager _roleManager;

    public TravelBuddyAccountAppService(
        IdentityUserManager userManager,
        IdentityRoleManager roleManager,
        IIdentityRoleRepository roleRepository,
        IAccountEmailer accountEmailer,
        IdentitySecurityLogManager securityLogManager,
        IOptions<IdentityOptions> identityOptions)
        : base(userManager, roleRepository, accountEmailer, securityLogManager, identityOptions)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public override async Task<IdentityUserDto> RegisterAsync(RegisterDto input)
    {
        var registeredUser = await base.RegisterAsync(input);
        var user = await _userManager.GetByIdAsync(registeredUser.Id);
        var defaultRole = await _roleManager.FindByNameAsync(DefaultUserRoleName);
        if (defaultRole == null)
        {
            defaultRole = new IdentityRole(GuidGenerator.Create(), DefaultUserRoleName)
            {
                IsDefault = true,
                IsPublic = true
            };
            (await _roleManager.CreateAsync(defaultRole)).CheckErrors();
        }

        if (!await _userManager.IsInRoleAsync(user, DefaultUserRoleName))
        {
            (await _userManager.AddToRoleAsync(user, DefaultUserRoleName)).CheckErrors();
        }

        return registeredUser;
    }
}
