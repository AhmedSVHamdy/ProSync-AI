using Application.Common.Model;
using Application.Features.UserSettings.Commands.UpdateUserSettings;
using Application.Features.UserSettings.Dto;
using Domain.Users;
using Infrastructure.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/user-settings")]
    [Authorize]
    public class UserSettingsController : BaseApiController
    {
        private readonly IUserSettingsRepository _userSettingsRepository;
        private readonly IUserRepository _userRepository;

        public UserSettingsController(IUserSettingsRepository userSettingsRepository, IUserRepository userRepository)
        {
            _userSettingsRepository = userSettingsRepository;
            _userRepository = userRepository;
        }

        /// <summary>
        /// Retrieves notification settings for the current user.
        /// Returns default enabled flags (<c>true</c>) if no settings record exists yet.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(UserSettingsResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMySettings()
        {
            var userId = GetCurrentUserId();
            var settings = await _userSettingsRepository.GetByUserIdAsync(userId);

            if (settings is null)
            {
                return Ok(new UserSettingsResponseDto
                {
                    EmailNotifications = true,
                    NotificationsEnabled = true
                });
            }

            return Ok(new UserSettingsResponseDto
            {
                EmailNotifications = settings.EmailNotifications,
                NotificationsEnabled = settings.NotificationsEnabled
            });
        }

        /// <summary>
        /// Updates email and push notification settings for the current user.
        /// </summary>
        [HttpPut]
        [ProducesResponseType(typeof(UserSettingsResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateSettings([FromBody] UpdateUserSettingsCommand command)
        {
            var userId = GetCurrentUserId();
            var settings = await _userSettingsRepository.GetByUserIdAsync(userId)
                ?? throw new InvalidOperationException("الإعدادات غير موجودة.");

            settings.EmailNotifications = command.EmailNotifications;
            settings.NotificationsEnabled = command.NotificationsEnabled;

            await _userSettingsRepository.UpdateAsync(settings);

            return Ok(new UserSettingsResponseDto
            {
                EmailNotifications = settings.EmailNotifications,
                NotificationsEnabled = settings.NotificationsEnabled
            });
        }

        /// <summary>
        /// Updates the specialty field of the currently authenticated user.
        /// </summary>
        [HttpPut("specialty")]
        [ProducesResponseType(typeof(MessageResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateSpecialty([FromBody] UpdateSpecialtyCommand command)
        {
            var userId = GetCurrentUserId();
            var user = await _userRepository.GetByIdAsync(userId)
                ?? throw new InvalidOperationException("المستخدم غير موجود.");

            user.Specialty = command.Specialty;
            await _userRepository.UpdateAsync(user);

            return Ok(new MessageResponseDto { Message = "تم تحديث التخصص بنجاح." });
        }
    }
}
