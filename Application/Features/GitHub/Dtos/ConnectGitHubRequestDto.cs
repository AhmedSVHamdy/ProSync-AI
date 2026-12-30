using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.GitHub.Dtos
{
    public class ConnectGitHubRequestDto
    {
        public Guid ProjectId { get; set; }
        public long InstallationId { get; set; }
        public string? SetupAction { get; set; }
        public string? RepositoryUrl { get; set; }
    }
    public class SaveInstallationRequestDto
    {
        public long InstallationId { get; set; }
    }

}
