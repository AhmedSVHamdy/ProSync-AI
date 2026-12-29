using Domain.Invitations;
using Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Configurations
{
    public class InvitationConfiguration : TenantEntityConfiguration<Invitation>
    {
        public override void Configure(EntityTypeBuilder<Invitation> builder)
        {
            base.Configure(builder);   // Tenant relation + Query Filter تلقائي

            builder.ToTable("Invitations");
            builder.HasKey(i => i.Id);

            builder.Property(i => i.Email)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(i => i.TokenHash)
                .IsRequired()
                .HasMaxLength(500);
            builder.Property(i => i.Role)
                .IsRequired()
                .HasConversion<string>()
                .HasMaxLength(50);

            builder.Property(i => i.Specialty)
                .HasMaxLength(100);

            builder.Property(i => i.ExpiresAt).IsRequired();
            builder.Property(i => i.CreatedAt).IsRequired();
            builder.Property(i => i.IsAccepted).HasDefaultValue(false);

            builder.Property(i => i.ProjectId);

            builder.Property(i => i.RepositoryUrl)
                .HasMaxLength(500);

            builder.HasOne<Project>() // أو .HasOne(i => i.Project) لو ضفت navigation في Domain.Invitations.Invitation
                .WithMany()
                .HasForeignKey(i => i.ProjectId)
                .OnDelete(DeleteBehavior.NoAction);


            builder.HasOne(i => i.InvitedBy)
                .WithMany()
                .HasForeignKey(i => i.InvitedByUserId)
                .OnDelete(DeleteBehavior.NoAction);   // نفس منطق AuditLog، تفادي Cascade Cycle مع Tenant

            builder.HasIndex(i => i.TokenHash);
        }
    }
}
