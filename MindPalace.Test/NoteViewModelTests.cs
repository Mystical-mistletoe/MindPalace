using MindPalace.Models;
using MindPalace.ViewModels;

namespace MindPalace.Test
{
    /// <summary>
    /// Проверяет модель вкладки «Заметки»: группировку, поиск, редактор,
    /// привязку к паре выбранной недели и список файлов.
    /// </summary>
    public class NoteViewModelTests
    {
        [Fact]
        public void Constructor_GroupsNotesAndLoadsPairOptions()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var vm = new NoteViewModel(db.Service, schedule);

            Assert.Equal(5, vm.NoteItems.Count);
            Assert.NotNull(vm.NoteView);
            Assert.Equal(8, vm.Subjects.Count);
            Assert.Empty(vm.Attachments);

            Assert.Equal(2, vm.NoteItems.Count(item => item.GroupName == NoteListItem.NoPairGroup));
            Assert.Equal(3, vm.NoteItems.Count(item => item.GroupName != NoteListItem.NoPairGroup));

            var rovItem = vm.NoteItems.Single(item => item.Note.Title == "Тема занятия РОВ");
            Assert.Contains("3–4", rovItem.GroupName);
            Assert.Contains("РОВ", rovItem.GroupName);
            Assert.StartsWith("Пн", rovItem.GroupName);

            Assert.Equal(20, vm.NotePairOptions.Count);
            Assert.Null(vm.NotePairOptions[0].Id);
            Assert.Equal("(без пары)", vm.NotePairOptions[0].Name);
            Assert.NotNull(vm.SelectedNote);
            Assert.Equal(vm.SelectedNote!.Id, vm.SelectedNoteItem!.Note.Id);
        }

        [Fact]
        public void SelectingLinkedNote_ShowsItsPairInDropDown()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var vm = new NoteViewModel(db.Service, schedule);
            var linked = vm.NoteItems.Single(item => item.Note.Title == "Тема занятия РОВ");

            vm.SelectedNoteItem = linked;

            Assert.True(vm.IsNoteSelected);
            Assert.Equal(linked.Note.Id, vm.SelectedNote!.Id);
            Assert.NotNull(vm.SelectedNotePairOption);
            Assert.Equal(linked.Note.ScheduleItemId, vm.SelectedNotePairOption!.Id);
            Assert.Contains("РОВ", vm.SelectedNotePairOption.Name);
        }

        [Fact]
        public void NoteSearch_FiltersNotesIgnoringCase()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var vm = new NoteViewModel(db.Service, schedule);

            vm.NoteSearch = "экзамен";

            var found = Assert.Single(vm.NoteItems);
            Assert.Equal("Вопросы к экзамену", found.Title);
            Assert.Equal(found.Note.Id, vm.SelectedNote!.Id);

            vm.NoteSearch = "ЭКЗАМЕН";
            Assert.Single(vm.NoteItems);

            vm.NoteSearch = "   ";
            Assert.Equal(5, vm.NoteItems.Count);
            Assert.Equal(found.Note.Id, vm.SelectedNoteItem!.Note.Id);
        }

        [Fact]
        public void AddCommand_CreatesNoteAndRaisesEvents()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var vm = new NoteViewModel(db.Service, schedule);
            var statuses = new List<string>();
            var changed = 0;
            var openRequested = false;
            vm.StatusChanged += statuses.Add;
            vm.Changed += () => changed++;
            vm.OpenNotesRequested += () => openRequested = true;

            vm.AddCommand.Execute(null);

            Assert.Equal(6, vm.NoteItems.Count);
            Assert.Equal(1, changed);
            Assert.True(openRequested);
            Assert.NotNull(vm.SelectedNote);
            Assert.Equal("Новая заметка", vm.SelectedNote!.Title);
            Assert.Equal(string.Empty, vm.SelectedNote.Content);
            Assert.Equal(NoteListItem.NoPairGroup, vm.SelectedNoteItem!.GroupName);
            Assert.Equal(6, db.Service.GetNotes().Count);
            Assert.Contains("Заметка создана", statuses.Last());
        }

        [Fact]
        public void SaveCommand_PersistsTitleContentAndPair()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var vm = new NoteViewModel(db.Service, schedule);
            var statuses = new List<string>();
            var changed = 0;
            vm.StatusChanged += statuses.Add;
            vm.Changed += () => changed++;
            var item = vm.NoteItems.Single(note => note.Note.Title == "Вопросы к экзамену");
            vm.SelectedNoteItem = item;
            var option = vm.NotePairOptions.First(choice => choice.Id is not null);

            vm.SelectedNote!.Title = "Вопросы к экзамену (обновлено)";
            vm.SelectedNote.Content = "Повторить темы 1–31 и практику.";
            vm.SelectedNotePairOption = option;
            vm.SaveCommand.Execute(null);

            Assert.Equal(1, changed);
            var stored = db.Service.GetNotes().Single(note => note.Id == item.Note.Id);
            Assert.Equal("Вопросы к экзамену (обновлено)", stored.Title);
            Assert.Equal("Повторить темы 1–31 и практику", stored.Content);
            Assert.Equal(option.Id, stored.ScheduleItemId);
            Assert.Equal(item.Note.Id, vm.SelectedNote!.Id);
            Assert.Equal("Заметка сохранена.", statuses.Last());
            Assert.Equal(1, vm.NoteItems.Count(note => note.Note.Id == item.Note.Id && note.GroupName != NoteListItem.NoPairGroup));
        }

        [Fact]
        public void DeleteCommand_RemovesNoteFromList()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var vm = new NoteViewModel(db.Service, schedule);
            var statuses = new List<string>();
            var changed = 0;
            vm.StatusChanged += statuses.Add;
            vm.Changed += () => changed++;
            var item = vm.NoteItems.Single(note => note.Note.Title == "Вопросы к экзамену");
            vm.SelectedNoteItem = item;

            vm.DeleteCommand.Execute(null);

            Assert.Equal(4, vm.NoteItems.Count);
            Assert.Equal(4, vm.ActiveNoteCount);
            Assert.Equal(1, changed);
            Assert.DoesNotContain(vm.NoteItems, note => note.Note.Title == "Вопросы к экзамену");
            Assert.Equal("Заметка перемещена в корзину.", statuses.Last());
            Assert.Equal(4, db.Service.GetNotes().Count);
            Assert.Single(db.Service.GetDeletedNotes());
        }

        [Fact]
        public void ShowDeleted_ShowsTrashAndRestoreReturnsNoteToActiveList()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var vm = new NoteViewModel(db.Service, schedule);
            var statuses = new List<string>();
            var changed = 0;
            vm.StatusChanged += statuses.Add;
            vm.Changed += () => changed++;
            var item = vm.NoteItems.Single(note => note.Note.Title == "Вопросы к экзамену");
            vm.SelectedNoteItem = item;
            vm.DeleteCommand.Execute(null);

            vm.ShowDeleted = true;

            var deletedItem = Assert.Single(vm.NoteItems);
            Assert.Equal(item.Note.Id, deletedItem.Note.Id);
            Assert.True(vm.IsSelectedNoteDeleted);
            Assert.False(vm.CanEditSelectedNote);
            Assert.Equal(4, vm.ActiveNoteCount);

            vm.SelectedNote!.Title = "Попытка изменить";
            vm.SaveCommand.Execute(null);
            Assert.Equal("Заметка находится в корзине. Сначала восстановите ее", statuses.Last());
            Assert.Equal("Вопросы к экзамену", db.Service.GetDeletedNotes().Single().Title);

            var changedBeforeRestore = changed;
            vm.RestoreNoteCommand.Execute(null);

            Assert.False(vm.ShowDeleted);
            Assert.Equal(5, vm.NoteItems.Count);
            Assert.Equal(5, vm.ActiveNoteCount);
            Assert.Equal(item.Note.Id, vm.SelectedNote!.Id);
            Assert.False(vm.IsSelectedNoteDeleted);
            Assert.True(vm.CanEditSelectedNote);
            Assert.Equal(changedBeforeRestore + 1, changed);
            Assert.Equal("Заметка восстановлена", statuses.Last());
            Assert.Empty(db.Service.GetDeletedNotes());
        }

        [Fact]
        public void DeleteNotePermanently_WithoutDeletedSelection_ReportsStatus()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var vm = new NoteViewModel(db.Service, schedule);
            var statuses = new List<string>();
            vm.StatusChanged += statuses.Add;

            vm.ShowDeleted = true;

            Assert.Empty(vm.NoteItems);
            Assert.Null(vm.SelectedNote);
            vm.DeleteNotePermanentlyCommand.Execute(null);
            Assert.Equal("Заметка не выбрана", statuses.Last());

            vm.ShowDeleted = false;
            Assert.NotNull(vm.SelectedNote);
            vm.DeleteNotePermanentlyCommand.Execute(null);
            Assert.Equal("Удалить навсегда можно только заметку из корзины", statuses.Last());
            Assert.Equal(5, db.Service.GetNotes().Count);
        }

        [Fact]
        public void OpenNote_LeavesTrashAndSelectsActiveNote()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var vm = new NoteViewModel(db.Service, schedule);
            var notes = db.Service.GetNotes();
            var active = notes.First();
            var deleted = notes.Last();
            db.Service.DeleteNote(deleted.Id);

            vm.ShowDeleted = true;

            Assert.True(vm.IsSelectedNoteDeleted);
            Assert.Equal(deleted.Id, vm.SelectedNote!.Id);

            vm.OpenNote(active.Id);

            Assert.False(vm.ShowDeleted);
            Assert.Equal(active.Id, vm.SelectedNote!.Id);
            Assert.False(vm.IsSelectedNoteDeleted);
            Assert.True(vm.CanEditSelectedNote);
        }

        [Fact]
        public void ReloadPairOptions_ShowsPairOfAnotherWeekForLinkedNote()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var vm = new NoteViewModel(db.Service, schedule);
            var nextWeek = db.Service.AddWeek(2, schedule.SelectedWeek!.StartDate.AddDays(7));
            var subject = vm.Subjects.Single(item => item.Name == "РОВ");
            var pairId = db.Service.AddScheduleItem(nextWeek.Id, subject.Id, DayOfWeek.Tuesday, 3.5m, "ОК-1");
            var note = db.Service.AddNote("Заметка следующей недели", string.Empty, subject.Id, pairId);

            vm.OpenNote(note.Id);

            Assert.Equal(note.Id, vm.SelectedNote!.Id);
            var option = vm.SelectedNotePairOption;
            Assert.NotNull(option);
            Assert.Equal(pairId, option!.Id);
            Assert.Contains("Неделя 2", option.Name);
            Assert.Contains("3–4", option.Name);
            Assert.Contains(vm.NotePairOptions, choice => choice.Id == pairId);
            Assert.Equal(21, vm.NotePairOptions.Count);
        }

        [Fact]
        public void PairOptions_FollowSelectedWeek()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var vm = new NoteViewModel(db.Service, schedule);
            vm.SelectedNoteItem = vm.NoteItems.First(note => note.GroupName == NoteListItem.NoPairGroup);

            schedule.AddNextWeekCommand.Execute(null);

            var emptyWeek = Assert.Single(vm.NotePairOptions);
            Assert.Equal("(без пары)", emptyWeek.Name);

            schedule.PreviousWeekCommand.Execute(null);

            Assert.Equal(20, vm.NotePairOptions.Count);
            var rovOption = vm.NotePairOptions.Single(option =>
                option.Name.Contains("3–4") && option.Name.Contains("Понедельник"));
            Assert.NotNull(rovOption.Id);
            Assert.Contains("РОВ", rovOption.Name);
        }

        [Fact]
        public void OpenNote_LoadsAttachmentsOfSelectedNote()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var vm = new NoteViewModel(db.Service, schedule);
            var note = db.Service.GetNotes().Single(item => item.Title == "Расписание звонков");
            var file = Path.Combine(Path.GetTempPath(), $"mindpalace_note_{Guid.NewGuid():N}.txt");

            try
            {
                File.WriteAllText(file, "12345");
                db.Service.AddAttachment(note.Id, file);

                vm.OpenNote(note.Id);

                var attachment = Assert.Single(vm.Attachments);
                Assert.Equal(Path.GetFileName(file), attachment.FileName);
                Assert.Equal("5 Б", attachment.SizeText);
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
        public void LoadSubjects_PicksUpNewSubject()
        {
            using var db = new TestDatabase();
            var schedule = new ScheduleViewModel(db.Service);
            var vm = new NoteViewModel(db.Service, schedule);
            db.Service.AddSubject("Алгебра");

            vm.LoadSubjects();

            Assert.Contains(vm.Subjects, subject => subject.Name == "Алгебра");
        }
    }
}
