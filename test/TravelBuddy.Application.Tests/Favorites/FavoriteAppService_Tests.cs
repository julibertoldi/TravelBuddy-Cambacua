using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using Volo.Abp.AuditLogging;
using Volo.Abp.Auditing;
using Volo.Abp.Uow;
using TravelBuddy.Cities;
using TravelBuddy.Destinations;
using TravelBuddy.Favorites;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Security.Claims;
using Volo.Abp.Users;
using Xunit;

namespace TravelBuddy.Favorites;

public class FavoriteAppService_Tests : TravelBuddyApplicationTestBase<TravelBuddyApplicationTestModule>
{
    private readonly IFavoriteAppService _favoriteAppService;
    private readonly IRepository<Destination, Guid> _destinationRepository;
    private readonly IRepository<Favorite> _favoriteRepository;
    private readonly IRepository<AuditLog, Guid> _auditLogRepository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly ICurrentUser _currentUser;
    private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;
    private FakeCitySearchService _citySearchService = null!;

    protected override void AfterAddApplication(IServiceCollection services)
    {
        _citySearchService = new FakeCitySearchService();
        services.Replace(ServiceDescriptor.Singleton<ICitySearchService>(_citySearchService));
    }

    // IDs de destinos
    private readonly Guid _destinoCanabacuaId = Guid.Parse("053ad7de-baf1-55de-dec4-3a1d69591b3e");
    private readonly Guid _destinoMarDelPlataId = Guid.Parse("eebc0c82-3b40-ecb8-5751-3a1d6be140fa");

    // ID falso para simular el usuario logueado
    private readonly Guid _usuarioSimuladoId = Guid.Parse("11111111-2222-3333-4444-555555555555");

    public FavoriteAppService_Tests()
    {
        _favoriteAppService = GetRequiredService<IFavoriteAppService>();
        _destinationRepository = GetRequiredService<IRepository<Destination, Guid>>();
        _favoriteRepository = GetRequiredService<IRepository<Favorite>>();
        _auditLogRepository = GetRequiredService<IRepository<AuditLog, Guid>>();
        _unitOfWorkManager = GetRequiredService<IUnitOfWorkManager>();
        _currentUser = GetRequiredService<ICurrentUser>();
        _currentPrincipalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
    }

    private IDisposable LoginUsuarioSimulado()
    {
        var claims = new[]
        {
            new Claim(AbpClaimTypes.UserId, _usuarioSimuladoId.ToString()),
            new Claim(AbpClaimTypes.UserName, "juliana")
        };

        var identity = new ClaimsIdentity(claims, "TestAuthType");
        var claimsPrincipal = new ClaimsPrincipal(identity);

        return _currentPrincipalAccessor.Change(claimsPrincipal);
    }

    private Task SeedDestinationAsync(Guid id, string name, DateTime? lastUpdated = null)
    {
        return _destinationRepository.InsertAsync(
            new Destination(id, name, "Description", "Region", "Country")
            {
                LastUpdated = lastUpdated ?? DateTime.UtcNow
            },
            autoSave: true);
    }

    [Fact]
    public async Task Agregar_Un_Destino_A_Favoritos()
    {
        await SeedDestinationAsync(_destinoCanabacuaId, "Canabacua");

        using (LoginUsuarioSimulado())
        {
            _currentUser.IsAuthenticated.ShouldBeTrue();
            _currentUser.Id.ShouldBe(_usuarioSimuladoId);

            // Agregamos Canabacua
            await _favoriteAppService.AgregarFavoritoAsync(_destinoCanabacuaId);

            // Ver que exista en la lista
            var favoritos = await _favoriteAppService.ObtenerMisFavoritosAsync();
            favoritos.ShouldNotBeEmpty();
            favoritos.Count.ShouldBe(1);
            favoritos[0].DestinoId.ShouldBe(_destinoCanabacuaId);
        }
    }

    [Fact]
    public async Task No_Debe_Duplicar_Favorito_Si_Ya_Existe()
    {
        await SeedDestinationAsync(_destinoMarDelPlataId, "Mar del Plata");

        using (LoginUsuarioSimulado())
        {
            // Act: Se agrega el mismo destino dos veces
            await _favoriteAppService.AgregarFavoritoAsync(_destinoMarDelPlataId);
            await _favoriteAppService.AgregarFavoritoAsync(_destinoMarDelPlataId);

            // Assert: Se guardan una sola vez
            var favoritos = await _favoriteAppService.ObtenerMisFavoritosAsync();
            favoritos.Count.ShouldBe(1);
        }
    }

    [Fact]
    public async Task Quitar_Un_Destino_De_Favoritos()
    {
        await SeedDestinationAsync(_destinoCanabacuaId, "Canabacua");
        await SeedDestinationAsync(_destinoMarDelPlataId, "Mar del Plata");

        using (LoginUsuarioSimulado())
        {
            // Arrange: Agregamos ambos destinos previamente
            await _favoriteAppService.AgregarFavoritoAsync(_destinoCanabacuaId);
            await _favoriteAppService.AgregarFavoritoAsync(_destinoMarDelPlataId);

            // Act: Eliminamos únicamente Canabacua
            await _favoriteAppService.QuitarFavoritoAsync(_destinoCanabacuaId);

            // Assert: Solo debe quedar Mar del Plata en la lista
            var favoritos = await _favoriteAppService.ObtenerMisFavoritosAsync();
            favoritos.Count.ShouldBe(1);
            favoritos[0].DestinoId.ShouldBe(_destinoMarDelPlataId);
        }
    }

    [Fact]
    public async Task Alta_y_baja_de_favorito_quedan_en_entity_history()
    {
        await SeedDestinationAsync(_destinoCanabacuaId, "Canabacua");

        using (LoginUsuarioSimulado())
        {
            await _favoriteAppService.AgregarFavoritoAsync(_destinoCanabacuaId);
            await _favoriteAppService.QuitarFavoritoAsync(_destinoCanabacuaId);
        }

        using (var uow = _unitOfWorkManager.Begin())
        {
            var auditLogsQuery = await _auditLogRepository.WithDetailsAsync(x => x.EntityChanges);
            var changes = auditLogsQuery
                .ToList()
                .SelectMany(auditLog => auditLog.EntityChanges)
                .Where(change => change.EntityTypeFullName == typeof(Favorite).FullName)
                .Select(change => change.ChangeType)
                .ToList();

            changes.ShouldContain(EntityChangeType.Created);
            changes.ShouldContain(EntityChangeType.Deleted);

            await uow.CompleteAsync();
        }
    }

    [Fact]
    public async Task Favorito_Expone_LastUpdated_Del_Destino()
    {
        var lastUpdated = new DateTime(2026, 11, 23, 12, 0, 0, DateTimeKind.Utc);
        await SeedDestinationAsync(_destinoCanabacuaId, "Canabacua", lastUpdated);

        using (LoginUsuarioSimulado())
        {
            await _favoriteAppService.AgregarFavoritoAsync(_destinoCanabacuaId);

            var favorite = await _favoriteAppService.ObtenerMisFavoritosAsync();

            favorite.ShouldHaveSingleItem().LastUpdated.ShouldBe(lastUpdated);
        }
    }

    [Fact]
    public async Task AgregarDesdeGeoDb_ImportaDestinoYAgregaFavoritoUnaSolaVez()
    {
        const int geoDbCityId = 987654;
        using var uow = _unitOfWorkManager.Begin();
        using (LoginUsuarioSimulado())
        {
            await _favoriteAppService.AgregarDesdeGeoDbAsync(geoDbCityId);
            await _favoriteAppService.AgregarDesdeGeoDbAsync(geoDbCityId);

            var destination = await _destinationRepository.FirstOrDefaultAsync(
                item => item.GeoDbCityId == geoDbCityId);
            destination.ShouldNotBeNull();
            destination!.Name.ShouldBe("Ciudad GeoDB de prueba");
            (await _destinationRepository.CountAsync(item => item.GeoDbCityId == geoDbCityId)).ShouldBe(1);
            (await _favoriteRepository.CountAsync(item => item.UsuarioId == _usuarioSimuladoId)).ShouldBe(1);
            _citySearchService.GetCityDetailsCallCount.ShouldBe(1);
        }

        await uow.CompleteAsync();
    }

    private sealed class FakeCitySearchService : ICitySearchService
    {
        public int GetCityDetailsCallCount { get; private set; }

        public Task<CitySearchResultDto> SearchCitiesAsync(CitySearchRequestDto request) =>
            Task.FromResult(new CitySearchResultDto());

        public Task<CityDetailDto> GetCityDetailsAsync(int cityId)
        {
            GetCityDetailsCallCount++;
            return Task.FromResult(new CityDetailDto
            {
                Id = cityId,
                Name = "Ciudad GeoDB de prueba",
                Country = "Argentina",
                Region = "Buenos Aires",
                Population = 100000
            });
        }

        public Task<CitySearchResultDto> GetPopularCitiesAsync() =>
            Task.FromResult(new CitySearchResultDto());

        public Task<List<CityRegionDto>> GetRegionsAsync(string countryCode) =>
            Task.FromResult(new List<CityRegionDto>());
    }
}