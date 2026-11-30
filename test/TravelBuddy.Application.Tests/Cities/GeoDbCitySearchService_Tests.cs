using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Shouldly;
using TravelBuddy.Cities;
using Volo.Abp;
using Xunit;

namespace TravelBuddy.Application.Tests.Cities;

public class GeoDbCitySearchService_Tests
{
    [Fact]
    public async Task ShouldReturnCitiesWhenSearchingByName()
    {
        var service = CreateService(
            """{"data":[{"id":1,"wikiDataId":"Q8678","city":"Rio de Janeiro","country":"Brazil","region":"Rio de Janeiro","population":6000000,"latitude":-22.9,"longitude":-43.2}]}""");

        var result = await service.SearchCitiesAsync(new CitySearchRequestDto { PartialName = "Rio" });

        result.Cities.Count.ShouldBe(1);
        result.Cities[0].Name.ShouldBe("Rio de Janeiro");
        result.Cities[0].WikiDataId.ShouldBe("Q8678");
        result.Cities[0].Region.ShouldBe("Rio de Janeiro");
    }

    [Fact]
    public async Task ShouldSearchByCountryWithoutNamePrefix()
    {
        string? requestUrl = null;
        var service = CreateService("""{"data":[]}""", request =>
        {
            requestUrl = request.RequestUri!.ToString();
        });

        await service.SearchCitiesAsync(new CitySearchRequestDto { Pais = "AR" });

        requestUrl!.ShouldContain("countryIds=AR");
        requestUrl!.ShouldNotContain("namePrefix");
    }

    [Fact]
    public async Task ShouldReturnEmptyWhenNoCitiesMatch()
    {
        var service = CreateService("""{"data":[]}""");

        var result = await service.SearchCitiesAsync(new CitySearchRequestDto { PartialName = "Unknown" });

        result.Cities.ShouldBeEmpty();
    }

    [Fact]
    public async Task ShouldCacheRegionsPerCountry()
    {
        var callCount = 0;
        var service = CreateService(string.Empty, responseFactory: _ =>
            {
                callCount++;
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """{"data":[{"isoCode":"BA","name":"Buenos Aires"}]}""",
                        Encoding.UTF8,
                        "application/json")
                };
            });

        var first = await service.GetRegionsAsync("AR");
        var second = await service.GetRegionsAsync("AR");

        first.ShouldBe(second);
        first.Count.ShouldBe(1);
        first[0].Code.ShouldBe("BA");
        first[0].Name.ShouldBe("Buenos Aires");
        callCount.ShouldBe(1);
    }

    [Fact]
    public async Task ShouldConvertTooManyRequestsToFriendlyMessage()
    {
        var service = CreateService(
            string.Empty,
            responseFactory: _ => new HttpResponseMessage(HttpStatusCode.TooManyRequests));

        var exception = await Should.ThrowAsync<UserFriendlyException>(
            () => service.GetRegionsAsync("AR"));

        exception.Message.ShouldContain("límite de consultas");
        exception.Message.ShouldContain("intentá nuevamente");
    }

    [Fact]
    public async Task ShouldSearchCountryAndRegionUsingGeoDbRoute()
    {
        string? requestPath = null;
        var service = CreateService(
            string.Empty,
            responseFactory: request =>
            {
                requestPath = request.RequestUri!.PathAndQuery;
                return JsonResponse("""{"data":[]}""");
            });

        await service.SearchCitiesAsync(new CitySearchRequestDto { Pais = "AR", Region = "BA" });

        requestPath.ShouldBe("/v1/geo/countries/AR/regions/BA/cities");
    }

    [Fact]
    public async Task ShouldSearchByMinimumPopulationWithoutNameFilter()
    {
        string? requestQuery = null;
        var service = CreateService(
            string.Empty,
            responseFactory: request =>
            {
                requestQuery = request.RequestUri!.Query;
                return JsonResponse("""{"data":[]}""");
            });

        await service.SearchCitiesAsync(new CitySearchRequestDto { PoblacionMinima = 10000 });

        requestQuery.ShouldBe("?minPopulation=10000");
    }

    [Fact]
    public async Task ShouldReturnCityDetailsFromGeoDb()
    {
        string? requestPath = null;
        var service = CreateService(
            string.Empty,
            responseFactory: request =>
            {
                requestPath = request.RequestUri!.PathAndQuery;
                return JsonResponse(
                    """{"data":{"id":123,"wikiDataId":"Q1486","city":"Buenos Aires","country":"Argentina","region":"Buenos Aires","latitude":-34.6,"longitude":-58.4,"population":3000000}}""");
            });

        var city = await service.GetCityDetailsAsync(123);

        requestPath.ShouldBe("/v1/geo/cities/123");
        city.WikiDataId.ShouldBe("Q1486");
        city.Name.ShouldBe("Buenos Aires");
        city.Country.ShouldBe("Argentina");
        city.Region.ShouldBe("Buenos Aires");
        city.Population.ShouldBe(3000000);
        city.Latitude.ShouldBe(-34.6);
        city.Longitude.ShouldBe(-58.4);
    }

    private static ICitySearchService CreateService(
        string json,
        System.Action<HttpRequestMessage>? requestCallback = null,
        System.Func<HttpRequestMessage, HttpResponseMessage>? responseFactory = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["GeoDb:BaseUrl"] = "https://example.test/v1/geo/cities",
                ["GeoDb:ApiKey"] = "test-key",
                ["GeoDb:ApiHost"] = "example.test"
            })
            .Build();
        var client = new HttpClient(new FakeGeoDbHttpMessageHandler(
            request =>
            {
                requestCallback?.Invoke(request);
                return responseFactory?.Invoke(request) ?? new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };
            }));

        return new GeoDbCitySearchService(client, configuration, new MemoryCache(new MemoryCacheOptions()));
    }

    private static HttpResponseMessage JsonResponse(string json)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }

    private sealed class FakeGeoDbHttpMessageHandler(
        System.Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(responseFactory(request));
        }
    }
}
