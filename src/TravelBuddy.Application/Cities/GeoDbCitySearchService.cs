using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Volo.Abp;

namespace TravelBuddy.Cities
{
    public class GeoDbCitySearchService : ICitySearchService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _config;
        private readonly IMemoryCache _memoryCache;

        public GeoDbCitySearchService(HttpClient httpClient, IConfiguration config, IMemoryCache memoryCache)
        {
            _httpClient = httpClient;
            _config = config;
            _memoryCache = memoryCache;
        }

        public async Task<CitySearchResultDto> SearchCitiesAsync(CitySearchRequestDto request)
        {
            var url = GetCitiesUrl();
            var queryParams = new List<string>();

            if (!string.IsNullOrWhiteSpace(request.PartialName))
                queryParams.Add($"namePrefix={Uri.EscapeDataString(request.PartialName)}");

            if (!string.IsNullOrWhiteSpace(request.Pais) && !string.IsNullOrWhiteSpace(request.Region))
                url = $"{GetGeoDbRootUrl()}/countries/{Uri.EscapeDataString(request.Pais)}/regions/{Uri.EscapeDataString(request.Region)}/cities";
            else if (!string.IsNullOrWhiteSpace(request.Pais))
                queryParams.Add($"countryIds={Uri.EscapeDataString(request.Pais)}");
            else if (!string.IsNullOrWhiteSpace(request.Region))
                queryParams.Add($"regionCode={Uri.EscapeDataString(request.Region)}");

            if (request.PoblacionMinima.HasValue)
                queryParams.Add($"minPopulation={request.PoblacionMinima.Value}");

            if (queryParams.Any())
                url += "?" + string.Join("&", queryParams);

            var response = await _httpClient.SendAsync(CreateRequest(url));
            EnsureSuccessfulResponse(response);

            return ParseCityList(await response.Content.ReadAsStringAsync(), request.Pais);
        }

        private static CitySearchResultDto ParseCityList(string json, string? fallbackCountry = null)
        {
            using var doc = JsonDocument.Parse(json);
            var result = new CitySearchResultDto();

            foreach (var city in doc.RootElement.GetProperty("data").EnumerateArray())
            {
                if (!city.TryGetProperty("id", out var idElement) || idElement.ValueKind != JsonValueKind.Number)
                    continue;

                result.Cities.Add(new CityDto
                {
                    Id = idElement.GetInt32(),
                    WikiDataId = city.TryGetProperty("wikiDataId", out var wikiDataId)
                        ? wikiDataId.GetString()
                        : null,
                    Name = (city.TryGetProperty("city", out var cityName) ? cityName.GetString()
                            : city.TryGetProperty("name", out var altName) ? altName.GetString()
                            : null) ?? string.Empty,
                    Country = city.TryGetProperty("country", out var countryName)
                        ? countryName.GetString() ?? string.Empty
                        : fallbackCountry ?? string.Empty,
                    Region = city.TryGetProperty("region", out var region) ? region.GetString() : null,
                    Population = city.TryGetProperty("population", out var pop) ? pop.GetInt32() : 0,
                    Latitude = city.TryGetProperty("latitude", out var lat) ? lat.GetDouble() : 0,
                    Longitude = city.TryGetProperty("longitude", out var lon) ? lon.GetDouble() : 0
                });
            }

            return result;
        }

        public async Task<CityDetailDto> GetCityDetailsAsync(int cityId)
        {
            var response = await _httpClient.SendAsync(CreateRequest($"{GetCitiesUrl()}/{cityId}"));
            EnsureSuccessfulResponse(response);

            var json = await response.Content.ReadAsStringAsync();
            var city = JsonSerializer.Deserialize<GeoDbSingleResponse>(json)?.Data
                ?? throw new InvalidOperationException("GeoDB devolvió una respuesta de detalle vacía.");

            return new CityDetailDto
            {
                Id = city.Id,
                WikiDataId = city.WikiDataId,
                Name = city.City,
                Country = city.Country,
                Region = city.Region,
                Latitude = city.Latitude,
                Longitude = city.Longitude,
                Population = city.Population
            };
        }

        public async Task<CitySearchResultDto> GetPopularCitiesAsync()
        {
            var response = await _httpClient.SendAsync(CreateRequest($"{GetCitiesUrl()}?sort=-population&limit=10"));
            EnsureSuccessfulResponse(response);

            return ParseCityList(await response.Content.ReadAsStringAsync());
        }

        public async Task<List<CityRegionDto>> GetRegionsAsync(string countryCode)
        {
            var cacheKey = $"GeoDb:Regions:{countryCode.Trim().ToUpperInvariant()}";
            var regions = await _memoryCache.GetOrCreateAsync(cacheKey, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24);
                var url = $"{GetGeoDbRootUrl()}/countries/{Uri.EscapeDataString(countryCode.Trim())}/regions";
                var response = await _httpClient.SendAsync(CreateRequest(url));
                EnsureSuccessfulResponse(response);

                using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                return document.RootElement.GetProperty("data")
                    .EnumerateArray()
                    .Select(region => new CityRegionDto
                    {
                        Code = region.GetProperty("isoCode").GetString() ?? string.Empty,
                        Name = region.GetProperty("name").GetString() ?? string.Empty
                    })
                    .ToList();
            });

            return regions ?? throw new InvalidOperationException("GeoDB no devolvió regiones.");
        }

        private string GetCitiesUrl()
        {
            return (_config["GeoDb:BaseUrl"] ?? throw new InvalidOperationException("GeoDb:BaseUrl no está configurado."))
                .TrimEnd('/');
        }

        private string GetGeoDbRootUrl()
        {
            var citiesUrl = GetCitiesUrl();
            return citiesUrl.EndsWith("/cities", StringComparison.OrdinalIgnoreCase)
                ? citiesUrl[..^"/cities".Length]
                : citiesUrl;
        }

        private HttpRequestMessage CreateRequest(string url)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("X-RapidAPI-Key", _config["GeoDb:ApiKey"]);
            request.Headers.Add("X-RapidAPI-Host", _config["GeoDb:ApiHost"]);
            return request;
        }

        private static void EnsureSuccessfulResponse(HttpResponseMessage response)
        {
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new UserFriendlyException("GeoDB alcanzó el límite de consultas. Esperá un momento e intentá nuevamente.");

            response.EnsureSuccessStatusCode();
        }
    }
}