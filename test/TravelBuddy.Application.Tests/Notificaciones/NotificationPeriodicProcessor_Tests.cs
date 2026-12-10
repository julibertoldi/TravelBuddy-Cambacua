using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shouldly;
using TravelBuddy.Cities;
using TravelBuddy.Destinations;
using TravelBuddy.Favorites;
using TravelBuddy.Notifications;
using TravelBuddy.Notifications.ExternalEvents;
using TravelBuddy.Users;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Emailing;
using Volo.Abp.Identity;
using Xunit;

namespace TravelBuddy.Notificaciones
{
    /// <summary>
    /// Pruebas del procesamiento periódico de notificaciones.
    /// No usan red: Ticketmaster, GeoDB y el correo se reemplazan por fakes en memoria.
    /// </summary>
    public class NotificationPeriodicProcessor_Tests : TravelBuddyApplicationTestBase<TravelBuddyApplicationTestModule>
    {
        private static readonly DateTime FechaEventoSimulado = new(2030, 3, 15, 21, 0, 0, DateTimeKind.Utc);

        private FakeTicketmasterService _ticketmaster = null!;
        private FakeEmailSender _emailSender = null!;

        private readonly IRepository<Destination, Guid> _destinationRepository;
        private readonly IRepository<Favorite> _favoriteRepository;
        private readonly IRepository<Notification, Guid> _notificationRepository;
        private readonly IdentityUserManager _userManager;

        protected override void AfterAddApplication(IServiceCollection services)
        {
            _ticketmaster = new FakeTicketmasterService();
            _emailSender = new FakeEmailSender();
            services.Replace(ServiceDescriptor.Singleton<ITicketmasterService>(_ticketmaster));
            services.Replace(ServiceDescriptor.Singleton<IEmailSender>(_emailSender));
            services.Replace(ServiceDescriptor.Singleton<ICitySearchService>(new FakeCitySearchService()));
        }

        public NotificationPeriodicProcessor_Tests()
        {
            _destinationRepository = GetRequiredService<IRepository<Destination, Guid>>();
            _favoriteRepository = GetRequiredService<IRepository<Favorite>>();
            _notificationRepository = GetRequiredService<IRepository<Notification, Guid>>();
            _userManager = GetRequiredService<IdentityUserManager>();
        }

        // 1) Destino favorito + evento nuevo simulado => consulta una vez y crea la notificación.
        [Fact]
        public async Task RunDailyAsync_ConsultaTicketmasterUnaVez_Y_CreaNotificacionParaElUsuario()
        {
            var user = await CreateUserAsync(new NotificationSettingsDto
            {
                UpcomingEventsEnabled = true,
                EmailNotificationsEnabled = true,
                Frequency = "immediate"
            });
            var destination = await CreateFavoriteDestinationAsync(user.Id, "Rosario");
            _ticketmaster.EventsByCity["Rosario"] = new List<UpcomingEventNotificationDto>
            {
                CreateEvent(destination, "Recital en el Monumento")
            };

            await RunProcessorAsync();

            _ticketmaster.CallCountFor(destination.Id).ShouldBe(1);

            var notifications = await _notificationRepository.GetListAsync(n => n.UserId == user.Id);
            var notification = notifications.ShouldHaveSingleItem();
            notification.Title.ShouldBe("Evento en Rosario: Recital en el Monumento");
            notification.Message.ShouldContain("Música");
            notification.IsRead.ShouldBeFalse();

            var email = _emailSender.SentEmails.ShouldHaveSingleItem();
            email.To.ShouldBe(user.Email);
            email.Subject.ShouldBe(notification.Title);
        }

        // 2a) Preferencias: con los avisos de eventos desactivados no se genera nada.
        [Fact]
        public async Task RunDailyAsync_ConEventosDesactivados_NoGeneraAviso()
        {
            var user = await CreateUserAsync(new NotificationSettingsDto
            {
                UpcomingEventsEnabled = false,
                EmailNotificationsEnabled = true,
                Frequency = "immediate"
            });
            var destination = await CreateFavoriteDestinationAsync(user.Id, "Córdoba");
            _ticketmaster.EventsByCity["Córdoba"] = new List<UpcomingEventNotificationDto>
            {
                CreateEvent(destination, "Festival de Jazz")
            };

            await RunProcessorAsync();

            (await _notificationRepository.GetListAsync(n => n.UserId == user.Id)).ShouldBeEmpty();
            _emailSender.SentEmails.ShouldBeEmpty();
            (await GetPendingWeeklyCountAsync(user.Id)).ShouldBe(0);
        }

        // 2b) Preferencias: con frecuencia semanal no se manda correo inmediato, queda pendiente para el resumen.
        [Fact]
        public async Task RunDailyAsync_ConFrecuenciaSemanal_NoEnviaCorreoInmediato()
        {
            var user = await CreateUserAsync(new NotificationSettingsDto
            {
                UpcomingEventsEnabled = true,
                EmailNotificationsEnabled = true,
                Frequency = "weekly"
            });
            var destination = await CreateFavoriteDestinationAsync(user.Id, "Mendoza");
            _ticketmaster.EventsByCity["Mendoza"] = new List<UpcomingEventNotificationDto>
            {
                CreateEvent(destination, "Fiesta de la Vendimia")
            };

            await RunProcessorAsync();

            _emailSender.SentEmails.ShouldBeEmpty();
            (await _notificationRepository.GetListAsync(n => n.UserId == user.Id)).ShouldBeEmpty();
            (await GetPendingWeeklyCountAsync(user.Id)).ShouldBe(1);
        }

        // 3) Ejecutar dos veces con el mismo evento no duplica avisos ni correos.
        [Fact]
        public async Task RunDailyAsync_DosVecesConElMismoEvento_NoDuplicaAvisos()
        {
            var user = await CreateUserAsync(new NotificationSettingsDto
            {
                UpcomingEventsEnabled = true,
                EmailNotificationsEnabled = true,
                Frequency = "immediate"
            });
            var destination = await CreateFavoriteDestinationAsync(user.Id, "Salta");
            _ticketmaster.EventsByCity["Salta"] = new List<UpcomingEventNotificationDto>
            {
                CreateEvent(destination, "Peña folklórica")
            };

            await RunProcessorAsync();
            await RunProcessorAsync();

            _ticketmaster.CallCountFor(destination.Id).ShouldBe(2);
            (await _notificationRepository.GetListAsync(n => n.UserId == user.Id)).Count.ShouldBe(1);
            _emailSender.SentEmails.Count.ShouldBe(1);
        }

        // 4) Si Ticketmaster responde con error (429) el procesamiento no se rompe ni crea avisos para ese destino.
        [Fact]
        public async Task RunDailyAsync_SiTicketmasterDevuelve429_NoRompeNiCreaAvisos()
        {
            var user = await CreateUserAsync(new NotificationSettingsDto
            {
                UpcomingEventsEnabled = true,
                EmailNotificationsEnabled = true,
                Frequency = "immediate"
            });
            var destination = await CreateFavoriteDestinationAsync(user.Id, "Bariloche");
            _ticketmaster.FailingCities.Add("Bariloche");

            await Should.NotThrowAsync(RunProcessorAsync);

            _ticketmaster.CallCountFor(destination.Id).ShouldBe(1);
            (await _notificationRepository.GetListAsync(n => n.UserId == user.Id)).ShouldBeEmpty();
            _emailSender.SentEmails.ShouldBeEmpty();
        }

        // 4b) Un destino que falla no impide procesar los demás destinos favoritos.
        [Fact]
        public async Task RunDailyAsync_SiUnDestinoFalla_SigueProcesandoLosDemas()
        {
            var user = await CreateUserAsync(new NotificationSettingsDto
            {
                UpcomingEventsEnabled = true,
                EmailNotificationsEnabled = false,
                Frequency = "immediate"
            });
            var failing = await CreateFavoriteDestinationAsync(user.Id, "Ushuaia");
            var working = await CreateFavoriteDestinationAsync(user.Id, "Tandil");
            _ticketmaster.FailingCities.Add("Ushuaia");
            _ticketmaster.EventsByCity["Tandil"] = new List<UpcomingEventNotificationDto>
            {
                CreateEvent(working, "Feria de las sierras")
            };

            await Should.NotThrowAsync(RunProcessorAsync);

            _ticketmaster.CallCountFor(failing.Id).ShouldBe(1);
            _ticketmaster.CallCountFor(working.Id).ShouldBe(1);
            var notification = (await _notificationRepository.GetListAsync(n => n.UserId == user.Id)).ShouldHaveSingleItem();
            notification.Title.ShouldBe("Evento en Tandil: Feria de las sierras");
        }

        #region Ayudas

        // Igual que NotificationBackgroundWorker: cada ciclo corre dentro de su propia unidad de trabajo.
        private Task RunProcessorAsync() => WithUnitOfWorkAsync(async () =>
        {
            var processor = GetRequiredService<NotificationPeriodicProcessor>();
            await processor.RunDailyAsync();
        });

        private async Task<IdentityUser> CreateUserAsync(NotificationSettingsDto settings)
        {
            var suffix = Guid.NewGuid().ToString("N");
            var user = new IdentityUser(Guid.NewGuid(), $"periodic_{suffix[..8]}", $"{suffix}@test.com");
            user.SetNotificationSettings(JsonSerializer.Serialize(settings));
            (await _userManager.CreateAsync(user)).CheckErrors();
            return user;
        }

        private async Task<Destination> CreateFavoriteDestinationAsync(Guid userId, string city)
        {
            // Sin GeoDbCityId: el procesador no intenta refrescar el destino contra GeoDB.
            var destination = await _destinationRepository.InsertAsync(
                new Destination(Guid.NewGuid(), city, $"Destino {city}", "Región", "Argentina"),
                autoSave: true);
            await _favoriteRepository.InsertAsync(new Favorite(userId, destination.Id), autoSave: true);
            return destination;
        }

        private static UpcomingEventNotificationDto CreateEvent(Destination destination, string title) => new()
        {
            DestinoId = destination.Id,
            NombreDestino = destination.Name,
            TituloEvento = title,
            Categoria = "Música",
            FechaEvento = FechaEventoSimulado,
            EventUrl = $"https://example.test/eventos/{Uri.EscapeDataString(title)}"
        };

        private async Task<int> GetPendingWeeklyCountAsync(Guid userId)
        {
            var user = await _userManager.GetByIdAsync(userId);
            var json = user.GetNotificationSettings();
            if (string.IsNullOrWhiteSpace(json))
            {
                return 0;
            }

            using var document = JsonDocument.Parse(json);
            return document.RootElement.TryGetProperty("PendingWeeklyNotifications", out var pending)
                && pending.ValueKind == JsonValueKind.Array
                ? pending.GetArrayLength()
                : 0;
        }

        #endregion

        #region Fakes

        /// <summary>Simula la API de Ticketmaster: devuelve eventos configurados o lanza un 429.</summary>
        private sealed class FakeTicketmasterService : ITicketmasterService
        {
            public Dictionary<string, List<UpcomingEventNotificationDto>> EventsByCity { get; } = new();
            public HashSet<string> FailingCities { get; } = new();
            public List<(Guid DestinationId, string CityName)> Calls { get; } = new();

            public int CallCountFor(Guid destinationId) => Calls.Count(call => call.DestinationId == destinationId);

            public Task<List<UpcomingEventNotificationDto>> GetEventsByCityAsync(Guid destinationId, string cityName)
            {
                Calls.Add((destinationId, cityName));

                if (FailingCities.Contains(cityName))
                {
                    throw new HttpRequestException(
                        "Ticketmaster respondió 429 Too Many Requests (simulado).",
                        null,
                        HttpStatusCode.TooManyRequests);
                }

                var events = EventsByCity.TryGetValue(cityName, out var configured)
                    ? configured.Select(item => new UpcomingEventNotificationDto
                    {
                        DestinoId = item.DestinoId,
                        NombreDestino = item.NombreDestino,
                        TituloEvento = item.TituloEvento,
                        Categoria = item.Categoria,
                        FechaEvento = item.FechaEvento,
                        EventUrl = item.EventUrl
                    }).ToList()
                    : new List<UpcomingEventNotificationDto>();

                return Task.FromResult(events);
            }
        }

        /// <summary>Guarda los correos en memoria en lugar de enviarlos.</summary>
        private sealed class FakeEmailSender : IEmailSender
        {
            public List<(string To, string? Subject, string? Body)> SentEmails { get; } = new();

            public Task SendAsync(string to, string? subject, string? body, bool isBodyHtml = true,
                AdditionalEmailSendingArgs? additionalEmailSendingArgs = null)
            {
                SentEmails.Add((to, subject, body));
                return Task.CompletedTask;
            }

            public Task SendAsync(string from, string to, string? subject, string? body, bool isBodyHtml = true,
                AdditionalEmailSendingArgs? additionalEmailSendingArgs = null)
            {
                SentEmails.Add((to, subject, body));
                return Task.CompletedTask;
            }

            public Task SendAsync(MailMessage mail, bool normalize = true)
            {
                SentEmails.Add((mail.To.ToString(), mail.Subject, mail.Body));
                return Task.CompletedTask;
            }

            public Task QueueAsync(string to, string subject, string body, bool isBodyHtml = true,
                AdditionalEmailSendingArgs? additionalEmailSendingArgs = null)
            {
                SentEmails.Add((to, subject, body));
                return Task.CompletedTask;
            }

            public Task QueueAsync(string from, string to, string subject, string body, bool isBodyHtml = true,
                AdditionalEmailSendingArgs? additionalEmailSendingArgs = null)
            {
                SentEmails.Add((to, subject, body));
                return Task.CompletedTask;
            }
        }

        /// <summary>Evita llamadas reales a GeoDB si algún destino tuviera GeoDbCityId.</summary>
        private sealed class FakeCitySearchService : ICitySearchService
        {
            public Task<CitySearchResultDto> SearchCitiesAsync(CitySearchRequestDto request) =>
                Task.FromResult(new CitySearchResultDto());

            public Task<CityDetailDto> GetCityDetailsAsync(int cityId) =>
                Task.FromResult(new CityDetailDto { Id = cityId });

            public Task<CitySearchResultDto> GetPopularCitiesAsync() =>
                Task.FromResult(new CitySearchResultDto());

            public Task<List<CityRegionDto>> GetRegionsAsync(string countryCode) =>
                Task.FromResult(new List<CityRegionDto>());
        }

        #endregion
    }
}
