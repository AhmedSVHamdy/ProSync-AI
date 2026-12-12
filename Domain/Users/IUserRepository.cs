using Domain.Common;
using Domain.Subscriptions;
using Domain.Tenants;
using System;
using System.Collections.Generic;
using System.Text;

namespace Domain.Users
{
    public interface IUserRepository : IGenericRepository<User>
    {
        Task<User?> GetByIdWithTenantAsync(Guid id);
        Task<User?> GetByEmailAsync(string email);
        Task<List<User>> GetAllByTenantIdAsync(Guid tenantId);
        Task<List<User>> GetManagersByTenantIdForSystemAsync(Guid tenantId);
        // في IUserRepository
        Task AddTenantWithOwnerAsync(Tenant tenant, User owner, UserSettings ownerSettings, Subscription subscription);
        Task<int> GetEmployeeCountByTenantIdAsync(Guid tenantId);
        // يجيب كل الموظفين المفعّلين في شركة معينة
        Task<List<User>> GetActiveByTenantIdAsync(Guid tenantId, CancellationToken ct = default);
    }
}
