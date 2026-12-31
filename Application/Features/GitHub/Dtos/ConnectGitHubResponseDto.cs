using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Features.GitHub.Dtos
{
    public class ConnectGitHubResponseDto
    {
        public bool Connected { get; set; }
        public Guid ProjectId { get; set; }
        public long InstallationId { get; set; }
        public string? RepositoryUrl { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
