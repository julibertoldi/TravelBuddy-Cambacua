using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TravelBuddy.Users;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace TravelBuddy.Controllers;

[RemoteService]
[Area("app")]
[Authorize]
[Route("api/app/user-profile")]
public class DeleteMyAccountController : AbpControllerBase
{
    private readonly IUserProfileAppService _userProfileAppService;

    public DeleteMyAccountController(IUserProfileAppService userProfileAppService)
    {
        _userProfileAppService = userProfileAppService;
    }

    [HttpPost("delete-my-account")]
    public Task DeleteMyAccountAsync(DeleteMyAccountDto input)
        => _userProfileAppService.DeleteMyAccountAsync(input);
}