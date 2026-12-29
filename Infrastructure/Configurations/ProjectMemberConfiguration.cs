using Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Text;

namespace Infrastructure.Configurations
{
    public class ProjectMemberConfiguration : TenantEntityConfiguration<ProjectMember>
    {
        public override void Configure(EntityTypeBuilder<ProjectMember> builder)
        {
            base.Configure(builder);

            builder.ToTable("ProjectMembers");
            builder.HasKey(pm => pm.Id);

            builder.Property(pm => pm.JoinedAt).IsRequired();

            // منع تكرار نفس العضو داخل نفس المشروع
            builder.HasIndex(pm => new { pm.ProjectId, pm.UserId }).IsUnique();

            builder.HasOne(pm => pm.Project)
                .WithMany()
                .HasForeignKey(pm => pm.ProjectId)
                .OnDelete(DeleteBehavior.NoAction);

            builder.HasOne(pm => pm.User)
                .WithMany()
                .HasForeignKey(pm => pm.UserId)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }
}
