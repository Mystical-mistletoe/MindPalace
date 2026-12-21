using MindPalace.Data;
using MindPalace.Models;

namespace MindPalace.Test
{
    /// <summary>
    /// Проверяет фасад работы с данными: расписание, дробные номера пар,
    /// звонки, заметки, файлы, дерево задач и домашние задания.
    /// </summary>
    public class DatabaseServiceTests
    {
        [Fact]
        public void Init_FillsEmptyDatabaseWithDemoData()
        {
            using var db = new TestDatabase();
            var service = db.Service;

            Assert.Equal(8, service.GetSubjects().Count);
            Assert.Single(service.GetWeeks());
            Assert.Equal(19, service.GetAllScheduleItems().Count);
            Assert.Equal(21, service.GetBells().Count);

            var notes = service.GetNotes();
            Assert.Equal(5, notes.Count);
            Assert.Equal(3, notes.Count(note => note.ScheduleItemId is not null));

            var homeworks = service.GetHomeworks();
            Assert.Equal(5, homeworks.Count);
            Assert.Contains(homeworks, homework => homework.IsOverdue);
            Assert.True(service.CountDebts() >= 1);

            var tasks = service.GetTaskTree();
            Assert.Equal(2, tasks.Count);
            Assert.Equal(9, service.CountTasks());
        }

        [Fact]
        public void Init_DoesNotDuplicateDemoDataOnSecondCall()
        {
            using var db = new TestDatabase();

            db.Service.Init();

            Assert.Equal(8, db.Service.GetSubjects().Count);
            Assert.Equal(5, db.Service.GetNotes().Count);
            Assert.Equal(5, db.Service.GetHomeworks().Count);
        }

        #region Расписание

        [Fact]
        public void AddScheduleItem_StoresDecimalPairNumberAndFormatsPairText()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var week = service.GetWeeks().Single();
            var rov = service.GetSubjects().Single(subject => subject.Name == "РОВ");

            var createdId = service.AddScheduleItem(week.Id, rov.Id, DayOfWeek.Sunday, 0.5m, "ОК-101");

            var stored = service.GetScheduleItems(week.Id)
                .Single(item => item.Id == createdId);
            Assert.Equal("0–1", stored.PairText);
            Assert.Equal(0.5m, stored.PairNumber);
            Assert.Equal(DayOfWeek.Sunday, stored.DayOfWeek);
            Assert.Equal("ОК-101", stored.Room);
            Assert.Equal("РОВ", stored.SubjectName);
        }

        [Fact]
        public void AddScheduleItem_RejectsDuplicatePairInSameWeekAndDay()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var week = service.GetWeeks().Single();
            var rov = service.GetSubjects().Single(subject => subject.Name == "РОВ");

            var error = Assert.Throws<InvalidOperationException>(() =>
                service.AddScheduleItem(week.Id, rov.Id, DayOfWeek.Monday, 3.5m, "ОК-207"));

            Assert.Contains("3–4", error.Message);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(13)]
        public void AddScheduleItem_RejectsOutOfRangePairNumber(double pairNumber)
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var week = service.GetWeeks().Single();
            var subject = service.GetSubjects().First();

            Assert.Throws<ArgumentException>(() =>
                service.AddScheduleItem(week.Id, subject.Id, DayOfWeek.Sunday, (decimal)pairNumber, ""));
        }

        [Fact]
        public void AddScheduleItem_RejectsUnknownWeekAndSubject()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var week = service.GetWeeks().Single();
            var subject = service.GetSubjects().First();

            Assert.Throws<InvalidOperationException>(() =>
                service.AddScheduleItem(99999, subject.Id, DayOfWeek.Sunday, 1m, ""));
            Assert.Throws<InvalidOperationException>(() =>
                service.AddScheduleItem(week.Id, 99999, DayOfWeek.Sunday, 1m, ""));
        }

        [Fact]
        public void UpdateScheduleItem_MovesPairToAnotherDayAndNumber()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var week = service.GetWeeks().Single();
            var item = service.GetScheduleItems(week.Id)
                .Single(pair => pair.DayOfWeek == DayOfWeek.Monday && pair.PairNumber == 4m);

            service.UpdateScheduleItem(item.Id, item.SubjectId, DayOfWeek.Sunday, 4m, " Новый кабинет ");

            var updated = service.GetScheduleItems(week.Id).Single(pair => pair.Id == item.Id);
            Assert.Equal(DayOfWeek.Sunday, updated.DayOfWeek);
            Assert.Equal(4m, updated.PairNumber);
            Assert.Equal("Новый кабинет", updated.Room);
        }

        [Fact]
        public void UpdateScheduleItem_RejectsCollisionWithAnotherPair()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var week = service.GetWeeks().Single();
            var items = service.GetScheduleItems(week.Id);
            var first = items.Single(pair => pair.DayOfWeek == DayOfWeek.Monday && pair.PairNumber == 2m);
            var second = items.Single(pair => pair.DayOfWeek == DayOfWeek.Monday && pair.PairNumber == 3m);

            Assert.Throws<InvalidOperationException>(() =>
                service.UpdateScheduleItem(first.Id, first.SubjectId, second.DayOfWeek, second.PairNumber, ""));
        }

        [Fact]
        public void SetPairSubject_CreatesUpdatesAndDeletesPair()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var week = service.GetWeeks().Single();
            var subjects = service.GetSubjects();
            var first = subjects[0];
            var second = subjects[1];

            service.SetPairSubject(week.Id, DayOfWeek.Sunday, 1m, first.Id);
            var created = service.GetScheduleItems(week.Id)
                .Single(pair => pair.DayOfWeek == DayOfWeek.Sunday && pair.PairNumber == 1m);
            Assert.Equal(first.Id, created.SubjectId);
            Assert.Equal(string.Empty, created.Room);

            service.SetPairSubject(week.Id, DayOfWeek.Sunday, 1m, second.Id);
            var updated = service.GetScheduleItems(week.Id).Single(pair => pair.Id == created.Id);
            Assert.Equal(second.Id, updated.SubjectId);

            service.SetPairSubject(week.Id, DayOfWeek.Sunday, 1m, null);
            Assert.DoesNotContain(service.GetScheduleItems(week.Id), pair => pair.Id == created.Id);
        }

        [Fact]
        public void DeleteScheduleItem_UnlinksRelatedNotesAndHomeworks()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var week = service.GetWeeks().Single();
            var tuesdayProgramming = service.GetScheduleItems(week.Id)
                .Single(pair => pair.DayOfWeek == DayOfWeek.Tuesday && pair.PairNumber == 3m);

            service.DeleteScheduleItem(tuesdayProgramming.Id);

            var note = service.GetNotes().Single(item => item.Title == "Практика: рефакторинг кода");
            Assert.Null(note.ScheduleItemId);

            var homework = service.GetHomeworks().Single(item => item.Title == "Практическая работа 2");
            Assert.Null(homework.PutScheduleItemId);
            Assert.NotNull(homework.TakeScheduleItemId);

            Assert.DoesNotContain(
                service.GetScheduleItems(week.Id),
                pair => pair.Id == tuesdayProgramming.Id);
        }

        [Fact]
        public void AddWeek_NormalizesStartDateToMondayAndRejectsDuplicateNumber()
        {
            using var db = new TestDatabase();
            var service = db.Service;

            var created = service.AddWeek(2, new DateTime(2027, 3, 10));

            Assert.Equal(new DateTime(2027, 3, 8), created.StartDate);
            Assert.Equal("Неделя 2: 08.03-14.03", created.DisplayName);
            Assert.Throws<InvalidOperationException>(() => service.AddWeek(2, new DateTime(2027, 3, 15)));
            Assert.Throws<ArgumentException>(() => service.AddWeek(0, DateTime.Today));
        }

        #endregion

        #region Звонки

        [Fact]
        public void AddBell_StoresDecimalPairNumberAndDay()
        {
            using var db = new TestDatabase();
            var service = db.Service;

            var created = service.AddBell(
                DayOfWeek.Sunday,
                2.5m,
                new TimeSpan(11, 0, 0),
                new TimeSpan(11, 45, 0));

            var stored = service.GetBells().Single(bell => bell.Id == created.Id);
            Assert.Equal("2–3", stored.PairText);
            Assert.Equal("Воскресенье", stored.DayText);
            Assert.Equal("11:00–11:45", stored.GetTimeString());
            Assert.Equal(22, service.GetBells().Count);
        }

        [Fact]
        public void AddBell_RejectsDuplicateAndInvalidTime()
        {
            using var db = new TestDatabase();
            var service = db.Service;

            Assert.Throws<InvalidOperationException>(() => service.AddBell(
                DayOfWeek.Monday, 3.5m, new TimeSpan(12, 0, 0), new TimeSpan(12, 30, 0)));
            Assert.Throws<InvalidOperationException>(() => service.AddBell(
                null, 1m, new TimeSpan(8, 30, 0), new TimeSpan(10, 0, 0)));
            Assert.Throws<ArgumentException>(() => service.AddBell(
                DayOfWeek.Sunday, 1m, new TimeSpan(10, 0, 0), new TimeSpan(9, 0, 0)));
            Assert.Throws<ArgumentException>(() => service.AddBell(
                DayOfWeek.Sunday, 0m, new TimeSpan(9, 0, 0), new TimeSpan(10, 0, 0)));
        }

        [Fact]
        public void UpdateAndDeleteBell_ChangeStoredBell()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var bell = service.GetBells().Single(item => item.DayOfWeek is null && item.PairNumber == 1m);

            service.UpdateBell(
                bell.Id,
                DayOfWeek.Sunday,
                1m,
                new TimeSpan(9, 0, 0),
                new TimeSpan(10, 30, 0));

            var updated = service.GetBells().Single(item => item.Id == bell.Id);
            Assert.Equal(DayOfWeek.Sunday, updated.DayOfWeek);
            Assert.Equal("09:00–10:30", updated.GetTimeString());

            service.DeleteBell(bell.Id);
            Assert.DoesNotContain(service.GetBells(), item => item.Id == bell.Id);
            service.DeleteBell(bell.Id);
        }

        #endregion

        #region Заметки и файлы

        [Fact]
        public void GetNotes_FiltersBySearchIgnoringCase()
        {
            using var db = new TestDatabase();
            var service = db.Service;

            var lower = service.GetNotes("экзамен");
            var upper = service.GetNotes("ЭКЗАМЕН");

            Assert.Single(lower);
            Assert.Equal("Вопросы к экзамену", lower[0].Title);
            Assert.Single(upper);
            Assert.Equal(5, service.GetNotes("   ").Count);
        }

        [Fact]
        public void AddNote_RejectsBlankTitleAndStoresLinkToPair()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var pair = service.GetScheduleItems(service.GetWeeks().Single().Id).First();

            Assert.Throws<ArgumentException>(() => service.AddNote("  ", "текст", null, null));

            var note = service.AddNote("Конспект", "Текст", pair.SubjectId, pair.Id);
            var stored = service.GetNotes().Single(item => item.Id == note.Id);
            Assert.Equal(pair.Id, stored.ScheduleItemId);
            Assert.Equal(pair.SubjectId, stored.SubjectId);
        }

        [Fact]
        public void DeleteNote_SoftDeletesNote()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var note = service.GetNotes().First();

            service.DeleteNote(note.Id);

            Assert.Equal(4, service.GetNotes().Count);
            Assert.DoesNotContain(service.GetNotes(), item => item.Id == note.Id);
            var deleted = Assert.Single(service.GetDeletedNotes(), item => item.Id == note.Id);
            Assert.True(deleted.IsDeleted);
            service.DeleteNote(note.Id);
            Assert.Single(service.GetDeletedNotes(), item => item.Id == note.Id);
        }

        [Fact]
        public void DeletedNotes_CanBeSearchedRestoredAndDeletedPermanently()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var note = service.GetNotes().Single(item => item.Title == "Вопросы к экзамену");
            var file = Path.Combine(Path.GetTempPath(), $"mindpalace_trash_{Guid.NewGuid():N}.txt");

            try
            {
                File.WriteAllText(file, "12345");
                service.AddAttachment(note.Id, file);
                service.DeleteNote(note.Id);

                Assert.DoesNotContain(service.GetNotes(), item => item.Id == note.Id);
                Assert.Equal(4, service.GetNotes().Count);
                Assert.DoesNotContain(service.GetNotes("экзамен"), item => item.Id == note.Id);
                var deleted = Assert.Single(service.GetDeletedNotes(), item => item.Id == note.Id);
                Assert.Single(deleted.Attachments);
                Assert.Single(service.GetDeletedNotes("ЭКЗАМЕН"));
                Assert.Empty(service.GetDeletedNotes("нет такого текста"));

                service.RestoreNote(note.Id);

                Assert.Empty(service.GetDeletedNotes());
                var restored = service.GetNotes().Single(item => item.Id == note.Id);
                Assert.False(restored.IsDeleted);
                Assert.Single(service.GetAttachments(note.Id));

                service.DeleteNote(note.Id);
                service.DeleteNotePermanently(note.Id);

                Assert.DoesNotContain(service.GetDeletedNotes(), item => item.Id == note.Id);
                Assert.Empty(service.GetAttachments(note.Id));
                Assert.Equal(4, service.GetNotes().Count);

                service.RestoreNote(99999);
                service.DeleteNotePermanently(99999);
            }
            finally
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
        }

        [Fact]
        public void UpdateNote_RejectsBlankTitleAndChangesFields()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var note = service.GetNotes().First();
            var pair = service.GetScheduleItems(service.GetWeeks().Single().Id).First();

            Assert.Throws<ArgumentException>(() =>
                service.UpdateNote(note.Id, "", "x", null, null));

            service.UpdateNote(note.Id, "Новый заголовок", "Новый текст", pair.SubjectId, pair.Id);
            var updated = service.GetNotes().Single(item => item.Id == note.Id);
            Assert.Equal("Новый заголовок", updated.Title);
            Assert.Equal("Новый текст", updated.Content);
            Assert.Equal(pair.Id, updated.ScheduleItemId);
        }

        [Fact]
        public void AddAttachment_StoresFileInfoAndRejectsMissingFile()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var note = service.GetNotes().First();
            var file = Path.Combine(Path.GetTempPath(), $"mindpalace_file_{Guid.NewGuid():N}.txt");

            try
            {
                File.WriteAllText(file, "12345");

                var attachment = service.AddAttachment(note.Id, file);
                var stored = service.GetAttachments(note.Id).Single();

                Assert.Equal(Path.GetFileName(file), attachment.FileName);
                Assert.Equal(5, stored.SizeBytes);
                Assert.Equal("5 Б", stored.SizeText);
                Assert.Equal(Path.GetFullPath(file), stored.FilePath);

                Assert.Throws<FileNotFoundException>(() =>
                    service.AddAttachment(note.Id, file + ".missing"));
                Assert.Throws<ArgumentException>(() => service.AddAttachment(note.Id, " "));
            }
            finally
            {
                if (File.Exists(file))
                {
                    File.Delete(file);
                }
            }
        }

        #endregion

        #region Задачи

        [Fact]
        public void GetTaskTree_BuildsTreeAndCalculatesCompletionPercentage()
        {
            using var db = new TestDatabase();
            var service = db.Service;

            var tasks = service.GetTaskTree();
            var exam = tasks.Single(task => task.Title == "Подготовка к экзамену по МДК 01.01");
            var practice = exam.Children.Single(child => child.Title == "Решить практику");

            Assert.Equal(3, exam.Children.Count);
            Assert.Equal(2, practice.Children.Count);
            Assert.Equal(100, practice.Children.Single(child => child.Title == "Задачи на массивы").GetCompletionPercentage());
            Assert.Equal(0, practice.Children.Single(child => child.Title == "Задачи на строки").GetCompletionPercentage());
            Assert.Equal(50, practice.GetCompletionPercentage());
            Assert.Equal(50, exam.GetCompletionPercentage());
        }

        [Fact]
        public void ToggleTask_TogglesTaskTogetherWithAllNestedSubtasks()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var exam = service.GetTaskTree().Single(task => task.Title == "Подготовка к экзамену по МДК 01.01");

            service.ToggleTask(exam.Id);

            var completed = service.GetTaskTree().Single(task => task.Id == exam.Id);
            Assert.True(completed.IsCompleted);
            Assert.Equal(TaskState.Done, ((TaskItem)completed).Status);
            Assert.All(completed.Children, child => Assert.True(child.IsCompleted));
            Assert.All(
                completed.Children.SelectMany(child => child.Children),
                child => Assert.True(child.IsCompleted));

            service.ToggleTask(exam.Id);

            var reopened = service.GetTaskTree().Single(task => task.Id == exam.Id);
            Assert.False(reopened.IsCompleted);
            Assert.Equal(TaskState.New, ((TaskItem)reopened).Status);
            Assert.All(reopened.Children, child => Assert.False(child.IsCompleted));
        }

        [Fact]
        public void ToggleTask_OnLeafChangesOnlyLeaf()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var exam = service.GetTaskTree().Single(task => task.Title == "Подготовка к экзамену по МДК 01.01");
            var leaf = exam.Children.Single(child => child.Title == "Разобрать вопросы");

            service.ToggleTask(leaf.Id);

            var updated = service.GetTaskTree().Single(task => task.Id == exam.Id);
            Assert.False(updated.IsCompleted);
            Assert.True(updated.Children.Single(child => child.Id == leaf.Id).IsCompleted);
            Assert.Equal(83.3, updated.GetCompletionPercentage());
        }

        [Fact]
        public void AddTaskAndSubtask_ValidateTitleAndParent()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var subject = service.GetSubjects().First();
            var exam = service.GetTaskTree().Single(task => task.Title == "Подготовка к экзамену по МДК 01.01");

            Assert.Throws<ArgumentException>(() => service.AddTask("  ", subject.Id, DateTime.Today));
            Assert.Throws<ArgumentException>(() =>
            {
                service.AddSubtask(exam.Id, " ");
            });
            Assert.Throws<InvalidOperationException>(() => service.AddSubtask(99999, "Подзадача"));

            var task = service.AddTask("Новая задача", subject.Id, DateTime.Today.AddDays(3));
            var subtask = service.AddSubtask(task.Id, "Подзадача");

            Assert.Equal(3, service.GetTaskTree().Count);
            Assert.Equal(task.Id, subtask.ParentId);
            Assert.Equal(11, service.CountTasks());
        }

        [Fact]
        public void DeleteTask_DeletesTaskTogetherWithSubtasks()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var course = service.GetTaskTree().Single(task => task.Title == "Курсовой проект");

            service.DeleteTask(course.Id);

            Assert.Single(service.GetTaskTree());
            Assert.Equal(6, service.CountTasks());
            Assert.DoesNotContain(service.GetTaskTree(), task => task.Title == "Курсовой проект");
            service.DeleteTask(course.Id);
        }

        #endregion

        #region Предметы и домашние задания

        [Fact]
        public void AddSubject_RejectsBlankAndDuplicateNames()
        {
            using var db = new TestDatabase();
            var service = db.Service;

            Assert.Throws<ArgumentException>(() => service.AddSubject("  "));
            Assert.Throws<InvalidOperationException>(() => service.AddSubject("РОВ"));

            var created = service.AddSubject(" Алгебра ", "Иванов И.И.");
            Assert.Equal("Алгебра", created.Name);
            Assert.Equal("Иванов И.И.", created.Teacher);
            Assert.Equal(9, service.GetSubjects().Count);
        }

        [Fact]
        public void UpdateSubject_ChangesExamTypeAndRejectsUnknownSubject()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var subject = service.GetSubjects().Single(item => item.Name == "РОВ");

            service.UpdateSubject(subject.Id, ExamType.Exam, 0);

            var updated = service.GetSubjects().Single(item => item.Id == subject.Id);
            Assert.Equal(ExamType.Exam, updated.ExamType);
            Assert.Equal("Экзамен", updated.ExamTypeText);
            Assert.Throws<InvalidOperationException>(() => service.UpdateSubject(99999, ExamType.None, 0));
        }

        [Fact]
        public void UpdateSubject_ChangesExamTypeAndHoursAndRejectsInvalidValues()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var subject = service.GetSubjects().Single(item => item.Name == "РОВ");
            Assert.Equal(0, subject.TotalHours);

            service.UpdateSubject(subject.Id, ExamType.Exam, 72);

            var updated = service.GetSubjects().Single(item => item.Id == subject.Id);
            Assert.Equal(ExamType.Exam, updated.ExamType);
            Assert.Equal("Экзамен", updated.ExamTypeText);
            Assert.Equal(72, updated.TotalHours);

            service.UpdateSubject(subject.Id, ExamType.None, 0);
            Assert.Equal(0, service.GetSubjects().Single(item => item.Id == subject.Id).TotalHours);

            Assert.Throws<ArgumentException>(() => service.UpdateSubject(subject.Id, ExamType.None, -1));
            Assert.Throws<ArgumentException>(() => service.UpdateSubject(subject.Id, ExamType.None, 10001));
            Assert.Throws<InvalidOperationException>(() => service.UpdateSubject(99999, ExamType.None, 10));
        }

        [Fact]
        public void Init_AddsTotalHoursColumnToExistingSubjectsTable()
        {
            using var db = new TestDatabase();
            var service = db.Service;

            using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={db.DatabasePath}"))
            {
                connection.Open();
                using var drop = connection.CreateCommand();
                drop.CommandText = "ALTER TABLE Subjects DROP COLUMN TotalHours;";
                drop.ExecuteNonQuery();
            }

            service.Init();

            var subject = service.GetSubjects().Single(item => item.Name == "РОВ");
            Assert.Equal(0, subject.TotalHours);
            service.UpdateSubject(subject.Id, ExamType.Exam, 72);
            Assert.Equal(72, service.GetSubjects().Single(item => item.Id == subject.Id).TotalHours);
        }

        [Fact]
        public void AddHomeworkForPair_ComputesDatesByNextPairOfSameSubject()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var week = service.GetWeeks().Single();
            var items = service.GetScheduleItems(week.Id);
            var mondayPair = items.Single(item => item.DayOfWeek == DayOfWeek.Monday && item.PairNumber == 2m);
            var nextPair = items.Single(item => item.DayOfWeek == DayOfWeek.Tuesday && item.PairNumber == 3m);

            var homework = service.AddHomeworkForPair("Домашнее задание к паре", mondayPair.Id);

            Assert.Equal(week.GetDate(DayOfWeek.Monday), homework.StartDate);
            Assert.Equal(week.GetDate(DayOfWeek.Tuesday), homework.PutDate);
            Assert.Equal(mondayPair.Id, homework.PutScheduleItemId);
            Assert.Equal(nextPair.Id, homework.TakeScheduleItemId);
            Assert.Equal(6, service.GetHomeworks().Count);
        }

        [Fact]
        public void AddHomeworkForPair_OnNextWeek_IsNotOverdue()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var currentWeek = service.GetWeeks().Single();
            var nextWeek = service.AddWeek(2, currentWeek.StartDate.AddDays(7));
            var subject = service.GetSubjects().Single(item => item.Name == "Экономика отрасли");

            var lessonId = service.AddScheduleItem(nextWeek.Id, subject.Id, DayOfWeek.Monday, 1m, "ОК-302");
            var seminarId = service.AddScheduleItem(nextWeek.Id, subject.Id, DayOfWeek.Wednesday, 2m, "ОК-303");

            var homework = service.AddHomeworkForPair("Задание на следующую неделю", lessonId);

            Assert.Equal(nextWeek.StartDate, homework.StartDate);
            Assert.Equal(nextWeek.GetDate(DayOfWeek.Wednesday), homework.PutDate);
            Assert.Equal(seminarId, homework.TakeScheduleItemId);
            Assert.False(homework.IsOverdue);
            Assert.True(homework.DaysLeft > 0);
        }

        [Fact]
        public void AddHomework_RejectsBlankTitleUnknownSubjectAndPastDueDate()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var subject = service.GetSubjects().First();
            var today = DateTime.Today;

            Assert.Throws<ArgumentException>(() => service.AddHomework(" ", subject.Id, today, today));
            Assert.Throws<InvalidOperationException>(() => service.AddHomework("Работа", 99999, today, today));
            Assert.Throws<InvalidOperationException>(() =>
                service.AddHomework("Работа", subject.Id, today, today.AddDays(-1)));
        }

        [Fact]
        public void ToggleHomeworkSubmitted_MarksHomeworkDoneAndRemovesFromDebts()
        {
            using var db = new TestDatabase();
            var service = db.Service;
            var homework = service.GetHomeworks().Single(item => item.Title == "Оформление отчета по лабораторной работе");
            var debtsBefore = service.CountDebts();

            Assert.True(homework.IsOverdue);
            Assert.StartsWith("Долг:", homework.StatusText);

            service.ToggleHomeworkSubmitted(homework.Id);

            var updated = service.GetHomeworks().Single(item => item.Id == homework.Id);
            Assert.True(updated.IsSub);
            Assert.False(updated.IsOverdue);
            Assert.Equal("Сдано", updated.StatusText);
            Assert.Equal(debtsBefore - 1, service.CountDebts());
            Assert.DoesNotContain(service.GetHomeworks(onlyDebts: true), item => item.Id == homework.Id);
            Assert.Throws<InvalidOperationException>(() => service.ToggleHomeworkSubmitted(99999));
        }

        [Fact]
        public void GetHomeworks_OnlyDebtsFilterReturnsOverdueItems()
        {
            using var db = new TestDatabase();
            var service = db.Service;

            var debts = service.GetHomeworks(onlyDebts: true);

            Assert.NotEmpty(debts);
            Assert.All(debts, homework => Assert.True(homework.IsOverdue));
            Assert.Equal(service.CountDebts(), debts.Count);
        }

        #endregion
    }
}
