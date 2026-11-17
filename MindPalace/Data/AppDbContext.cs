using MindPalace.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace MindPalace.Data;

/// <summary>Контекст базы: таблицы и связи.</summary>
public class AppDbContext : DbContext
{
    /// <summary>
    /// строка подключения
    /// </summary>
    /// <param name="opt"></param>
    public AppDbContext(DbContextOptions<AppDbContext> opt) : base(opt) { } // не привязывает в одной бд
    public DbSet<Subject> Subjects { get; set; }
    public DbSet<Week> Weeks { get; set; }
    public DbSet<BellSchedule> BellSchedules { get; set; }
    public DbSet<ScheduleItem> ScheduleItems { get; set; }
    public DbSet<Note> Notes { get; set; }
    public DbSet<TaskComponent> TaskComponents { get; set; }
    public DbSet<Homework> Homeworks { get; set; }
    public DbSet<FileAttachment> Attachments { get; set; }
    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Subject>(e =>
        {
            e.HasKey(s => s.Id);
            e.Property(s => s.Name).HasMaxLength(100).IsRequired();
            e.Property(s => s.Teacher).HasMaxLength(100);
        });

        mb.Entity<Week>(e =>
        {
            e.HasKey(w => w.Id);
            e.HasIndex(w => w.Number).IsUnique();
        });

        mb.Entity<BellSchedule>(e =>
        {
            e.HasKey(b => b.Id);
            e.HasIndex(b => new { b.DayOfWeek, b.PairNumber });
        });

        mb.Entity<BellSchedule>(e =>
        {
            e.HasKey(b => b.Id);
            e.HasIndex(b => new { b.DayOfWeek, b.PairNumber });
        });

        mb.Entity<ScheduleItem>(e =>
        {
            e.HasKey(si => si.Id);
            e.HasOne(si => si.Week)
                .WithMany(w => w.Items)
                .HasForeignKey(si => si.WeekId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(si => si.Subject)
                .WithMany(s => s.ScheduleItems)
                .HasForeignKey(si => si.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(si => new { si.WeekId, si.DayOfWeek, si.PairNumber }).IsUnique();
        });

        mb.Entity<Note>(e =>
        {
            e.HasKey(n => n.Id);
            e.Property(n => n.Title).HasMaxLength(200).IsRequired();
            e.HasOne(n => n.Subject)
                .WithMany(s => s.Notes)
                .HasForeignKey(n => n.SubjectId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(n => n.ScheduleItem)
                .WithMany()
                .HasForeignKey(n => n.ScheduleItemId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(n => n.IsDeleted);
        });

        
    }
}