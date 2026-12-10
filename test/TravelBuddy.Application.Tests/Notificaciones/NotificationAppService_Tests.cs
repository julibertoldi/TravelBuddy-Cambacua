using Shouldly;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using TravelBuddy.Users;
using TravelBuddy.Notificaciones;
using TravelBuddy.Notifications;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Security.Claims;
using Xunit;

namespace TravelBuddy.Notificaciones
{
    public class NotificationAppService_Tests : TravelBuddyApplicationTestBase<TravelBuddyApplicationTestModule>
    {
        private readonly INotificationAppService _notificationAppService;
        private readonly IRepository<Notification, Guid> _notificationRepository;
        private readonly IdentityUserManager _userManager;
        private readonly ICurrentPrincipalAccessor _currentPrincipalAccessor;
        private readonly Guid _userId = Guid.NewGuid();

        public NotificationAppService_Tests()
        {
            _notificationAppService = GetRequiredService<INotificationAppService>();
            _notificationRepository = GetRequiredService<IRepository<Notification, Guid>>();
            _userManager = GetRequiredService<IdentityUserManager>();
            _currentPrincipalAccessor = GetRequiredService<ICurrentPrincipalAccessor>();
        }

        [Fact]
        public async Task GetListAsync_Solo_Devuelve_Notificaciones_Del_Usuario_Actual()
        {
            await _notificationRepository.InsertAsync(new Notification(Guid.NewGuid(), _userId, "Propia", "Mensaje propio"));
            await _notificationRepository.InsertAsync(new Notification(Guid.NewGuid(), Guid.NewGuid(), "Ajena", "Mensaje ajeno"));

            using (LoginAs(_userId))
            {
                var result = await _notificationAppService.GetListAsync();

                result.ShouldHaveSingleItem().Title.ShouldBe("Propia");
            }
        }

        [Fact]
        public async Task GetUpcomingFavoriteEventsAsync_Requiere_Usuario_Autenticado()
        {
            await Should.ThrowAsync<AbpAuthorizationException>(
                () => _notificationAppService.GetUpcomingFavoriteEventsAsync());
        }

        [Fact]
        public async Task MarkAsReadAsync_MarcaSoloLaNotificacionDelUsuarioActual()
        {
            var ownNotification = new Notification(Guid.NewGuid(), _userId, "Propia", "Mensaje");
            var otherNotification = new Notification(Guid.NewGuid(), Guid.NewGuid(), "Ajena", "Mensaje");
            await _notificationRepository.InsertAsync(ownNotification, autoSave: true);
            await _notificationRepository.InsertAsync(otherNotification, autoSave: true);

            using (LoginAs(_userId))
                await _notificationAppService.MarkAsReadAsync(ownNotification.Id);

            (await _notificationRepository.GetAsync(ownNotification.Id)).IsRead.ShouldBeTrue();
            (await _notificationRepository.GetAsync(otherNotification.Id)).IsRead.ShouldBeFalse();
        }

        [Fact]
        public async Task GetSettingsAsync_DevuelvePreferenciasDelUsuarioActual()
        {
            var user = await CreateUserAsync();
            user.SetNotificationSettings(JsonSerializer.Serialize(new NotificationSettingsDto
            {
                UpcomingEventsEnabled = true,
                EmailNotificationsEnabled = true,
                NewReviewNotificationsEnabled = false,
                Frequency = "weekly"
            }));
            (await _userManager.UpdateAsync(user)).CheckErrors();

            using (LoginAs(user.Id))
            {
                var settings = await _notificationAppService.GetSettingsAsync();

                settings.UpcomingEventsEnabled.ShouldBeTrue();
                settings.EmailNotificationsEnabled.ShouldBeTrue();
                settings.NewReviewNotificationsEnabled.ShouldBeFalse();
                settings.Frequency.ShouldBe("weekly");
            }
        }

        [Fact]
        public async Task UpdateSettingsAsync_PersistePreferenciasDelUsuarioActual()
        {
            var user = await CreateUserAsync();
            using (LoginAs(user.Id))
            {
                await _notificationAppService.UpdateSettingsAsync(new NotificationSettingsDto
                {
                    UpcomingEventsEnabled = true,
                    EmailNotificationsEnabled = false,
                    NewReviewNotificationsEnabled = true,
                    Frequency = "weekly"
                });

                var saved = await _notificationAppService.GetSettingsAsync();
                saved.UpcomingEventsEnabled.ShouldBeTrue();
                saved.EmailNotificationsEnabled.ShouldBeFalse();
                saved.NewReviewNotificationsEnabled.ShouldBeTrue();
                saved.Frequency.ShouldBe("weekly");
            }
        }

        private async Task<IdentityUser> CreateUserAsync()
        {
            var suffix = Guid.NewGuid().ToString("N");
            var user = new IdentityUser(Guid.NewGuid(), $"notification_{suffix[..8]}", $"{suffix}@test.com");
            (await _userManager.CreateAsync(user)).CheckErrors();
            return user;
        }

        private IDisposable LoginAs(Guid userId)
        {
            var claims = new List<Claim>
            {
                new(AbpClaimTypes.UserId, userId.ToString()),
                new(AbpClaimTypes.UserName, "notification-user")
            };

            return _currentPrincipalAccessor.Change(
                new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth")));
        }
    }
}