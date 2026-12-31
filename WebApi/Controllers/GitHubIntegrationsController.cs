using Application.Features.GitHub.Dtos;
using Infrastructure.ApplicationDbContext;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApi.Filters;

namespace WebApi.Controllers
{
    [ApiController]
    [Route("api/integrations/github")]
    [Authorize]
    [EnforceFeature("GitHubIntegration")]
    public class GitHubIntegrationsController : BaseApiController
    {
        private readonly ProSyncContext _dbContext;

        public GitHubIntegrationsController(ProSyncContext dbContext)
        {
            _dbContext = dbContext;
        }

        [HttpPost("connect")]
        [Authorize(Roles = "Owner,Admin")]
        [ProducesResponseType(typeof(ConnectGitHubResponseDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> Connect([FromBody] ConnectGitHubRequestDto request)
        {
            if (request.ProjectId == Guid.Empty || request.InstallationId <= 0)
                return BadRequest(new { message = "ProjectId و InstallationId مطلوبان." });

            var tenantId = GetCurrentTenantId();

            var project = await _dbContext.Projects
                .FirstOrDefaultAsync(p => p.Id == request.ProjectId && p.TenantId == tenantId);

            if (project is null)
                return NotFound(new { message = "المشروع غير موجود أو لا يتبع شركتك." });

            var tenant = await _dbContext.Tenants
                .FirstOrDefaultAsync(t => t.Id == tenantId);

            if (tenant is null)
                return NotFound(new { message = "الشركة غير موجودة." });

            // حفظ InstallationId على مستوى الشركة (Tenant)
            tenant.GitHubInstallationId = request.InstallationId;

            // تحديث رابط الريبو على المشروع لو وصل من الفرونت
            if (!string.IsNullOrWhiteSpace(request.RepositoryUrl))
                project.RepositoryUrl = request.RepositoryUrl.Trim();

            await _dbContext.SaveChangesAsync();

            return Ok(new ConnectGitHubResponseDto
            {
                Connected = true,
                ProjectId = project.Id,
                InstallationId = request.InstallationId,
                RepositoryUrl = project.RepositoryUrl,
                Message = "تم ربط GitHub App بالشركة والمشروع بنجاح."
            });
        }
        [HttpPost("installation")]
        [Authorize(Roles = "Owner,Admin")]
        public async Task<IActionResult> SaveInstallation([FromBody] SaveInstallationRequestDto request)
        {
            if (request.InstallationId <= 0)
                return BadRequest(new { message = "InstallationId مطلوب." });

            var tenantId = GetCurrentTenantId();
            var tenant = await _dbContext.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId);
            if (tenant is null)
                return NotFound(new { message = "الشركة غير موجودة." });

            tenant.GitHubInstallationId = request.InstallationId;
            await _dbContext.SaveChangesAsync();

            return Ok(new { connected = true, installationId = request.InstallationId });
        }

    }
}
