using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Account;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Data;
using Volo.Abp.Identity;
using Volo.Abp.Identity.Settings;
using Volo.Abp.Users;

namespace TravelBuddy.Users;

[Dependency(ReplaceServices = true)]
[ExposeServices(typeof(IProfileAppService), typeof(ProfileAppService), typeof(TravelBuddyProfileAppService))]
public class TravelBuddyProfileAppService : ProfileAppService
{
    private readonly IdentityUserManager _userManager;

    public TravelBuddyProfileAppService(
        IdentityUserManager userManager,
        IOptions<IdentityOptions> identityOptions)
        : base(userManager, identityOptions)
    {
        _userManager = userManager;
    }

    [Authorize]
    public override async Task<ProfileDto> UpdateAsync(UpdateProfileDto input)
    {
        var currentUser = await _userManager.GetByIdAsync(CurrentUser.GetId());
        input.SetProperty(UserExtensionProperties.ProfilePictureUrl, currentUser.GetProfilePicture());

        if (!string.Equals(currentUser.UserName, input.UserName, StringComparison.Ordinal) ||
            !string.Equals(currentUser.PhoneNumber, input.PhoneNumber, StringComparison.Ordinal))
        {
            throw new UserFriendlyException("El nombre de usuario y el teléfono no se pueden modificar.");
        }

        return await base.UpdateAsync(input);
    }
}
