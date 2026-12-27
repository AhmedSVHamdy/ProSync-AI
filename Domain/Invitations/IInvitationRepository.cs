using Domain.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Invitations
{
    public interface IInvitationRepository : IGenericRepository<Invitation>
    {
        Task<List<Invitation>> GetPendingByEmailAsync(string email);
        Task<Invitation?> GetPendingByTokenHashAsync(string tokenHash);
    }
}
