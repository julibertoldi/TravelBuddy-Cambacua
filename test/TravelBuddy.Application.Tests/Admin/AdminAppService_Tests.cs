using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using TravelBuddy.Admin;
using TravelBuddy.Destinations;
using TravelBuddy.Favorites;
using TravelBuddy.Statistics;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Xunit;

namespace TravelBuddy.Application.Tests.Admin;

public class AdminAppService_Tests : TravelBuddyApplicationTestBase<TravelBuddyApplicationTestModule>
{
    private readonly IAdminAppService _service;
    private readonly IdentityUserManager _userManager;
    private readonly IRepository<Destination, Guid> _destinationRepository;
    private readonly IRepository<Favorite> _favoriteRepository;
    private readonly IRepository<ApiCallLog, Guid> _apiCallLogRepository;

    protected override void AfterAddApplication(IServiceCollection services)
    {
        services.AddAlwaysAllowAuthorization();
    }

    public AdminAppService_Tests()
    {
        _service = GetRequiredService<IAdminAppService>();
        _userManager = GetRequiredService<IdentityUserManager>();
        _destinationRepository = GetRequiredService<IRepository<Destination, Guid>>();
        _favoriteRepository = GetRequiredService<IRepository<Favorite>>();
        _apiCallLogRepository = GetRequiredService<IRepository<ApiCallLog, Guid>>();
    }

    [Fact]
    public async Task GetDashboardStatsAsync_Returns_Current_User_Destination_Favorite_And_Error_Counts()
    {
        var before = await _service.GetDashboardStatsAsync();
        var suffix = Guid.NewGuid().ToString("N");
        var user = new IdentityUser(Guid.NewGuid(), $"adminstats_{suffix[..8]}", $"{suffix}@test.com");
        (await _userManager.CreateAsync(user)).CheckErrors();

        var destination = new Destination(Guid.NewGuid(), $"Stats {suffix}", "Description", "Region", "Country");
        await _destinationRepository.InsertAsync(destination, autoSave: true);
        await _favoriteRepository.InsertAsync(new Favorite(user.Id, destination.Id), autoSave: true);
        await _apiCallLogRepository.InsertAsync(
            new ApiCallLog(Guid.NewGuid(), "GET /stats-test", 503, 5, false, "Unavailable"),
            autoSave: true);

        var after = await _service.GetDashboardStatsAsync();

        after.TotalUsers.ShouldBe(before.TotalUsers + 1);
        after.TotalDestinations.ShouldBe(before.TotalDestinations + 1);
        after.TotalFavorites.ShouldBe(before.TotalFavorites + 1);
        after.ExternalApiErrorsCount.ShouldBe(before.ExternalApiErrorsCount + 1);
    }
}