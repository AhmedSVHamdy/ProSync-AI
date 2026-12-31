using Domain.Subscriptions;
using Domain.Tenants;
using Domain.Users;
using Infrastructure.ApplicationDbContext;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Repositories
{
    public class UserRepository : GenericRepository<User>, IUserRepository
    {
        public UserRepository(ProSyncContext context) : base(context)
        {
        }

        public async Task<User?> GetByIdWithTenantAsync(Guid id)
        {
            return await _dbSet
                .Include(u => u.Tenant)
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id);
                
        }

        public async Task<User?> GetByEmailAsync(string email)
        {
            return await _dbSet

                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Email == email);
        }

        public async Task<List<User>> GetAllByTenantIdAsync(Guid tenantId)
        {
            return await _dbSet
                .Include(u => u.Tenant)
                .AsNoTracking()
                .Where(u => u.TenantId == tenantId)
                .ToListAsync();
        }

        // في UserRepository (Implementation)
        public async Task AddTenantWithOwnerAsync(Tenant tenant, User owner, UserSettings ownerSettings, Subscription subscription)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    await _context.Tenants.AddAsync(tenant);
                    await _context.Users.AddAsync(owner);
                    await _context.UserSettings.AddAsync(ownerSettings);
                    await _context.Subscriptions.AddAsync(subscription);   // ← الإضافة الجديدة
                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            });
        }
        public async Task<List<User>> GetManagersByTenantIdForSystemAsync(Guid tenantId)
        {
            return await _dbSet
                .IgnoreQueryFilters()   // مقصودة هنا، لأنها Background Job context
                .AsNoTracking()
                .Where(u => u.TenantId == tenantId &&
                            (u.Role == UserRole.Owner.ToString() || u.Role == UserRole.Admin.ToString()))
                .ToListAsync();
        }
        public async Task<int> GetEmployeeCountByTenantIdAsync(Guid tenantId)
        {
            return await _dbSet.CountAsync(u => u.TenantId == tenantId && u.IsActive);
        }
        // يجيب كل الموظفين المفعّلين في شركة معينة
        public Task<List<User>> GetActiveByTenantIdAsync(Guid tenantId, CancellationToken ct = default)
            => _dbSet
                .AsNoTracking()                                          // قراءة بس، أسرع
                .Where(u => u.TenantId == tenantId && u.IsActive)        // نفس الشركة ومفعّل
                .ToListAsync(ct);
        public override async Task DeleteAsync(User user)
        {
            var hasAssignedTasks = await _context.TaskItems
                .IgnoreQueryFilters()
                .AnyAsync(t => t.AssigneeId == user.Id);

            if (hasAssignedTasks)
            {
                throw new InvalidOperationException(
                    "لا يمكن حذف هذا المستخدم لوجود مهام مسندة إليه. يرجى إعادة إسناد المهام أولاً.");
            }

            var strategy = _context.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    await _context.Database.ExecuteSqlInterpolatedAsync(
                        $"DELETE FROM [dbo].[ProjectMembers] WHERE [UserId] = {user.Id}");

                    await _context.Database.ExecuteSqlInterpolatedAsync(
                        $"DELETE FROM [dbo].[RefreshTokens] WHERE [UserId] = {user.Id}");

                    await _context.Database.ExecuteSqlInterpolatedAsync(
                        $"DELETE FROM [dbo].[UserSettings] WHERE [UserId] = {user.Id}");

                    // لو Notifications عاملة FK NoAction على User:
                    await _context.Database.ExecuteSqlInterpolatedAsync(
                        $"DELETE FROM [dbo].[Notifications] WHERE [UserId] = {user.Id}");

                    _dbSet.Remove(user);
                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }
            });
        }



    }
}
