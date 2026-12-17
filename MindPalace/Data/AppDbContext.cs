using MindPalace.Models;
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
    /// <summary>
    /// настройка связей и индексов
    /// </summary>
    /// <param name="mb"></param>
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
            // в одной клетке неделя + день + номер пары - одна пара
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
        });
        mb.Entity<FileAttachment>(e =>
        {
            e.Property(f => f.FileName).HasMaxLength(260).IsRequired();
            e.Property(f => f.FilePath).HasMaxLength(500).IsRequired();

            e.HasOne(f => f.Note)
                .WithMany(n => n.Attachments)
                .HasForeignKey(f => f.NoteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        mb.Entity<TaskComponent>(e =>
        {
            e.HasKey(t => t.Id);
            e.Property(t => t.Title).HasMaxLength(200).IsRequired();
            e.HasOne(t => t.Parent)
                .WithMany(t => t.Children)
                .HasForeignKey(t => t.ParentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        mb.Entity<TaskItem>(e =>
        {
            e.HasOne(t => t.Subject)
                .WithMany(s => s.Tasks)
                .HasForeignKey(t => t.SubjectId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        mb.Entity<Subtask>();

        mb.Entity<Homework>(e =>
        {
            e.Property(h => h.Title).HasMaxLength(200).IsRequired();

            e.HasOne(h => h.Subject)
                .WithMany(sub => sub.Homeworks)
                .HasForeignKey(h => h.SubjectId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(h => h.PutScheduleItem)
                .WithMany()
                .HasForeignKey(h => h.PutScheduleItemId)
                .OnDelete(DeleteBehavior.SetNull);

            e.HasOne(h => h.TakeScheduleItem)
                .WithMany()
                .HasForeignKey(h => h.TakeScheduleItemId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}