using DotNetEnv;
using KnitFlow_Api.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;

namespace KnitFlow_Api.Context;

public partial class KnitFlowContext : DbContext
{
    public KnitFlowContext()
    {
    }

    public KnitFlowContext(DbContextOptions<KnitFlowContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Bag> Bags { get; set; }

    public virtual DbSet<BagComponent> BagComponents { get; set; }

    public virtual DbSet<Distribution> Distributions { get; set; }

    public virtual DbSet<Log> Logs { get; set; }

    public virtual DbSet<LoginAttempt> LoginAttempts { get; set; }

    public virtual DbSet<MlPrediction> MlPredictions { get; set; }

    public virtual DbSet<Order> Orders { get; set; }

    public virtual DbSet<ProductComponent> ProductComponents { get; set; }

    public virtual DbSet<User> Users { get; set; }
    public virtual DbSet<WorkshopSetting> WorkshopSettings { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            var connectionString = Env.GetString("CONNECTION_STRING");
            optionsBuilder.UseNpgsql(connectionString);
        }
    }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Bag>(entity =>
        {
            entity.HasKey(e => e.BagId).HasName("Bags_pkey");

            entity.Property(e => e.DeviationNote).HasMaxLength(250);
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'Bekliyor'::character varying");

            entity.HasOne(d => d.CompletedByNavigation).WithMany(p => p.Bags)
                .HasForeignKey(d => d.CompletedBy)
                .HasConstraintName("Bags_CompletedBy_fkey");

            entity.HasOne(d => d.Distribution).WithMany(p => p.Bags)
                .HasForeignKey(d => d.DistributionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("Bags_DistributionId_fkey");
        });

        modelBuilder.Entity<BagComponent>(entity =>
        {
            entity.HasKey(e => e.BagComponentId).HasName("BagComponents_pkey");

            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'Bekliyor'::character varying");

            entity.HasOne(d => d.Bag).WithMany(p => p.BagComponents)
                .HasForeignKey(d => d.BagId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("BagComponents_BagId_fkey");

            entity.HasOne(d => d.Operator).WithMany(p => p.BagComponents)
                .HasForeignKey(d => d.OperatorId)
                .HasConstraintName("BagComponents_OperatorId_fkey");

            entity.HasOne(d => d.ProductComponent).WithMany(p => p.BagComponents)
                .HasForeignKey(d => d.ProductComponentId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("BagComponents_ProductComponentId_fkey");
        });

        modelBuilder.Entity<Distribution>(entity =>
        {
            entity.HasKey(e => e.DistributionId).HasName("Distribution_pkey");

            entity.ToTable("Distribution");

            entity.Property(e => e.Color).HasMaxLength(50);
            entity.Property(e => e.Size).HasMaxLength(20);

            entity.HasOne(d => d.Order).WithMany(p => p.Distributions)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("Distribution_OrderId_fkey");
        });

        modelBuilder.Entity<Log>(entity =>
        {
            entity.HasKey(e => e.LogId).HasName("Logs_pkey");

            entity.Property(e => e.LogId).HasColumnName("LogID");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(e => e.LogType).HasMaxLength(10);

            entity.HasOne(d => d.Bag).WithMany(p => p.Logs)
                .HasForeignKey(d => d.BagId)
                .HasConstraintName("Logs_BagId_fkey");

            entity.HasOne(d => d.Order).WithMany(p => p.Logs)
                .HasForeignKey(d => d.OrderId)
                .HasConstraintName("Logs_OrderId_fkey");

            entity.HasOne(d => d.User).WithMany(p => p.Logs)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("Logs_UserId_fkey");
        });

        modelBuilder.Entity<LoginAttempt>(entity =>
        {
            entity.HasKey(e => e.AttemptId).HasName("LoginAttempts_pkey");

            entity.Property(e => e.IpAddress).HasMaxLength(45);
            entity.Property(e => e.LastAttemptAt).HasDefaultValueSql("now()");
            entity.Property(e => e.LastUserName).HasMaxLength(50);
        });

        modelBuilder.Entity<MlPrediction>(entity =>
        {
            entity.HasKey(e => e.PredictionId).HasName("MlPredictions_pkey");

            entity.Property(e => e.PredictedAt).HasDefaultValueSql("now()");
            entity.Property(e => e.RemainingWorkHours).HasPrecision(6, 2);

            entity.HasOne(d => d.Order).WithMany(p => p.MlPredictions)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("MlPredictions_OrderId_fkey");
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.OrderNo).HasName("Orders_pkey");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(e => e.CustomerName).HasMaxLength(150);
            entity.Property(e => e.OrderName).HasMaxLength(200);
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValueSql("'Bekliyor'::character varying");

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.Orders)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("Orders_CreatedBy_fkey");
        });

        modelBuilder.Entity<ProductComponent>(entity =>
        {
            entity.HasKey(e => e.ProductComponentsId).HasName("ProductComponents_pkey");

            entity.Property(e => e.ProductComponentsId).HasColumnName("ProductComponentsID");
            entity.Property(e => e.ComponentName).HasMaxLength(100);
            entity.Property(e => e.Multiplier).HasDefaultValue(1);

            entity.HasOne(d => d.Order).WithMany(p => p.ProductComponents)
                .HasForeignKey(d => d.OrderId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("ProductComponents_OrderId_fkey");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId).HasName("Users_pkey");

            entity.HasIndex(e => e.UserName, "Users_UserName_key").IsUnique();

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("now()");
            entity.Property(e => e.FullName).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PasswordHash).HasMaxLength(255);
            entity.Property(e => e.Role)
                .HasMaxLength(20)
                .HasDefaultValueSql("'Operatör'::character varying");
            entity.Property(e => e.UserName).HasMaxLength(50);
        });

        modelBuilder.Entity<WorkshopSetting>(entity =>
        {
            entity.HasKey(e => e.SettingId).HasName("WorkshopSettings_pkey");
            entity.ToTable("WorkshopSettings");
            entity.Property(e => e.MachineCount).HasDefaultValue(8);
            entity.Property(e => e.DailyWorkHours).HasPrecision(4, 1).HasDefaultValue(23.0m);
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("now()");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
