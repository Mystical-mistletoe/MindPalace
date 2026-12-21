using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using MindPalace.Data;
using MindPalace.Models;
using MindPalace.Services;

namespace MindPalace.ViewModels
{
    /// <summary>
    /// модель вкладки «Заметки»: поиск, список с группировкой по парам,
    /// редактор заметки, привязка к паре и прикрепленные файлы
    /// </summary>
    public partial class NoteViewModel : ViewModelBase
    {
        private readonly DatabaseService _database;
        private readonly ScheduleViewModel _schedule;

        /// <summary>
        /// строка поиска заметок. Список обновляется сразу при вводе
        /// </summary>
        [ObservableProperty]
        private string _noteSearch = string.Empty;

        /// <summary>
        /// выбранная заметка в общем списке
        /// </summary>
        [ObservableProperty]
        private NoteListItem? _selectedNoteItem;

        /// <summary>
        /// выбранная заметка — ее поля показываются в редакторе
        /// </summary>
        [ObservableProperty]
        private Note? _selectedNote;

        /// <summary>
        /// представление списка заметок с группировкой Без пары / по парам
        /// </summary>
        [ObservableProperty]
        private ICollectionView? _noteView;

        private bool _suppressNotePairChange;

        /// <summary>
        /// показывать ли удаленные заметки из корзины
        /// </summary>
        [ObservableProperty]
        private bool _showDeleted;

        [ObservableProperty]
        private int _activeNoteCount;

        public NoteViewModel(DatabaseService database, ScheduleViewModel schedule)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            _schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));

            _schedule.WeekChanged += ReloadPairOptions;

            LoadSubjects();
            LoadNotes();
            ReloadPairOptions();
        }

        /// <summary>
        /// заметки в общем списке с разбивкой на группы
        /// </summary>
        public ObservableCollection<NoteListItem> NoteItems { get; } = new();

        /// <summary>
        /// предметы для редактора заметки
        /// </summary>
        public ObservableCollection<Subject> Subjects { get; } = new();

        /// <summary>
        /// файлы выбранной заметки
        /// </summary>
        public ObservableCollection<FileAttachment> Attachments { get; } = new();

        public ObservableCollection<PairOption> NotePairOptions { get; } = new();

        public event Action? Changed;

        public event Action? OpenNotesRequested;

        /// <summary>
        /// включает редактор справа
        /// </summary>
        public bool IsNoteSelected => SelectedNote is not null;

        /// <summary>
        /// заметка находится в корзине
        /// </summary>
        public bool IsSelectedNoteDeleted => SelectedNote?.IsDeleted == true;

        /// <summary>
        /// можно ли изменять поля выбранной заметки (удаленную заметку сначала нужно восстановить)
        /// </summary>
        public bool CanEditSelectedNote => SelectedNote is not null && !SelectedNote.IsDeleted;

        /// <summary>
        /// пара выбранной заметки в выпадающем списке
        /// показываются пары выбранной недели, а пара другой недели — отдельным пунктом
        /// </summary>
        public PairOption? SelectedNotePairOption
        {
            get => NotePairOptions.FirstOrDefault(option => option.Id == SelectedNote?.ScheduleItemId)
                ?? NotePairOptions.FirstOrDefault();
            set
            {
                if (_suppressNotePairChange || SelectedNote is null)
                    return;

                if (SelectedNote.ScheduleItemId == value?.Id)
                    return;

                SelectedNote.ScheduleItemId = value?.Id;
                OnPropertyChanged();
            }
        }
        partial void OnNoteSearchChanged(string value)
        {
            LoadNotes(SelectedNote?.Id);
        }

        /// <summary>
        /// синхронизирует выбранную заметку с выбранной строкой списка
        /// </summary>
        partial void OnSelectedNoteItemChanged(NoteListItem? value)
        {
            SelectedNote = value?.Note;
        }
        partial void OnSelectedNoteChanged(Note? value)
        {
            OnPropertyChanged(nameof(IsNoteSelected));
            OnPropertyChanged(nameof(IsSelectedNoteDeleted));
            OnPropertyChanged(nameof(CanEditSelectedNote));
            LoadAttachments();
            ReloadPairOptions();
        }

        /// <summary>
        /// перезагружает список заметок при переключении корзины
        /// </summary>
        partial void OnShowDeletedChanged(bool value)
        {
            LoadNotes(SelectedNote?.Id);
        }

        /// <summary>
        /// перезагружает список предметов для редактора
        /// </summary>
        public void LoadSubjects()
        {
            ReplaceItems(Subjects, _database.GetSubjects());
        }

        /// <summary>
        /// открывает заметку по идентификатору и выходит из корзины, если она была включена
        /// </summary>
        public void OpenNote(int noteId)
        {
            ShowDeleted = false;
            LoadNotes(noteId);
        }

        /// <summary>
        /// перезагружает заметки и выбирает нужную
        /// </summary>
        public void LoadNotes(int? selectId = null)
        {
            var notes = ShowDeleted
                ? _database.GetDeletedNotes(NoteSearch)
                : _database.GetNotes(NoteSearch);

            ActiveNoteCount = !ShowDeleted && string.IsNullOrWhiteSpace(NoteSearch)
                ? notes.Count
                : _database.GetNotes().Count;

            ReplaceItems(NoteItems, notes.Select(CreateNoteItem));

            var view = new ListCollectionView(NoteItems);
            view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(NoteListItem.GroupName)));
            view.SortDescriptions.Add(new SortDescription(
                nameof(NoteListItem.GroupOrder), ListSortDirection.Ascending));
            view.SortDescriptions.Add(new SortDescription(
                nameof(NoteListItem.CreatedAt), ListSortDirection.Descending));
            NoteView = view;

            SelectedNoteItem = selectId is null
                ? NoteItems.FirstOrDefault()
                : NoteItems.FirstOrDefault(item => item.Note.Id == selectId) ?? NoteItems.FirstOrDefault();
        }

        /// <summary>
        /// создает строку общего списка заметок и определяет ее группу
        /// </summary>
        private static NoteListItem CreateNoteItem(Note note)
        {
            var pair = note.ScheduleItem;

            if (note.ScheduleItemId is null || pair is null)
            {
                return new NoteListItem
                {
                    Note = note,
                    GroupName = NoteListItem.NoPairGroup,
                    GroupOrder = 0
                };
            }

            var date = pair.Week is null ? string.Empty : $" {pair.GetDate():dd.MM}";
            var subject = pair.Subject?.Name ?? "без предмета";

            return new NoteListItem
            {
                Note = note,
                GroupName = $"{DayNames.Short(pair.DayOfWeek)}{date} · {pair.PairText} пара · {subject}",
                GroupOrder = (pair.Week?.Number ?? 0) * 1000000
                    + DayNames.Index(pair.DayOfWeek) * 100000
                    + (int)Math.Round(pair.PairNumber * 100)
            };
        }

        /// <summary>
        /// перезагружает варианты пар для привязки заметки
        /// показываются только пары выбранной недели
        /// </summary>
        public void ReloadPairOptions()
        {
            _suppressNotePairChange = true;
            try
            {
                NotePairOptions.Clear();
                NotePairOptions.Add(new PairOption { Id = null, Name = "(без пары)" });

                if (_schedule.SelectedWeek is not null)
                {
                    foreach (var item in _database.GetScheduleItems(_schedule.SelectedWeek.Id))
                    {
                        NotePairOptions.Add(new PairOption
                        {
                            Id = item.Id,
                            Name = $"{DayNames.Get(item.DayOfWeek)}, {item.PairText} пара * {item.Subject?.Name}"
                        });
                    }
                }

                // заметка может быть привязана к паре другой недели
                var selectedPairId = SelectedNote?.ScheduleItemId;
                if (selectedPairId is not null
                    && NotePairOptions.All(option => option.Id != selectedPairId))
                {
                    var other = _database.GetAllScheduleItems()
                        .FirstOrDefault(item => item.Id == selectedPairId.Value);

                    if (other is not null)
                    {
                        NotePairOptions.Add(new PairOption
                        {
                            Id = other.Id,
                            Name = $"Неделя {other.Week?.Number}: {DayNames.Get(other.DayOfWeek)}, {other.PairText} пара * {other.Subject?.Name}"
                        });
                    }
                }
            }
            finally
            {
                _suppressNotePairChange = false;
            }

            OnPropertyChanged(nameof(SelectedNotePairOption));
        }

        /// <summary>
        /// перезагружает файлы выбранной заметки
        /// </summary>
        private void LoadAttachments()
        {
            IEnumerable<FileAttachment> attachments = SelectedNote is null
                ? Enumerable.Empty<FileAttachment>()
                : _database.GetAttachments(SelectedNote.Id);
            ReplaceItems(Attachments, attachments);
        }

        /// <summary>
        /// создает заметку без пары и сразу открывает ее в редакторе
        /// </summary>
        [RelayCommand]
        private void Add() => Run(() =>
        {
            ShowDeleted = false;

            var note = _database.AddNote("Новая заметка", string.Empty, null, null);
            LoadNotes(note.Id);
            Changed?.Invoke();
            OpenNotesRequested?.Invoke();
            SetStatus("Заметка создана. Введите текст и нажмите «Сохранить»");
        });

        /// <summary>
        /// сохраняет изменения выбранной заметки
        /// </summary>
        [RelayCommand]
        private void Save() => Run(() =>
        {
            if (SelectedNote is null)
            {
                SetStatus("Заметка не выбрана");
                return;
            }

            if (SelectedNote.IsDeleted)
            {
                SetStatus("Заметка находится в корзине. Сначала восстановите ее");
                return;
            }

            _database.UpdateNote(
                SelectedNote.Id,
                SelectedNote.Title,
                SelectedNote.Content,
                SelectedNote.SubjectId,
                SelectedNote.ScheduleItemId);

            LoadNotes(SelectedNote.Id);
            Changed?.Invoke();
            SetStatus("Заметка сохранена");
        });

        /// <summary>
        /// помещает выбранную заметку в корзину
        /// </summary>
        [RelayCommand]
        private void Delete() => Run(() =>
        {
            if (SelectedNote is null)
            {
                SetStatus("Заметка не выбрана");
                return;
            }

            if (SelectedNote.IsDeleted)
            {
                SetStatus("Заметка уже находится в корзине");
                return;
            }

            _database.DeleteNote(SelectedNote.Id);
            LoadNotes();
            Changed?.Invoke();
            SetStatus("Заметка перемещена в корзину");
        });

        /// <summary>
        /// восстанавливает выбранную заметку из корзины
        /// </summary>
        [RelayCommand]
        private void RestoreNote() => Run(() =>
        {
            if (SelectedNote is null)
            {
                SetStatus("Заметка не выбрана");
                return;
            }

            if (!SelectedNote.IsDeleted)
            {
                SetStatus("Заметка не находится в корзине");
                return;
            }
            var noteId = SelectedNote.Id;
            _database.RestoreNote(noteId);
            ShowDeleted = false;
            LoadNotes(noteId);
            Changed?.Invoke();
            SetStatus("Заметка восстановлена");
        });

        /// <summary>
        /// удаляет выбранную заметку из корзины окончательно после подтверждения
        /// </summary>
        [RelayCommand]
        private void DeleteNotePermanently() => Run(() =>
        {
            if (SelectedNote is null)
            {
                SetStatus("Заметка не выбрана");
                return;
            }

            if (!SelectedNote.IsDeleted)
            {
                SetStatus("Удалить навсегда можно только заметку из корзины");
                return;
            }

            var answer = MessageBox.Show(
                $"Удалить заметку «{SelectedNote.Title}» навсегда? Восстановить ее будет нельзя",
                "Удаление заметки",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (answer != MessageBoxResult.Yes)

                return;


            _database.DeleteNotePermanently(SelectedNote.Id);
            LoadNotes();
            Changed?.Invoke();
            SetStatus("Заметка удалена навсегда");
        });

        [RelayCommand]
        private void SearchNotes() => LoadNotes(SelectedNote?.Id);

     
        [RelayCommand]
        private void AttachFile() => Run(() =>
        {
            if (SelectedNote is null)
            {
                SetStatus("Сначала выберите заметку");
                return;
            }

            if (SelectedNote.IsDeleted)
            {
                SetStatus("Заметка находится в корзине. Сначала восстановите ее");
                return;
            }

            var dialog = new OpenFileDialog
            {
                Title = "Выберите файл для прикрепления к заметке",
                CheckFileExists = true
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            _database.AddAttachment(SelectedNote.Id, dialog.FileName);
            LoadAttachments();
            Changed?.Invoke();
            SetStatus("Файл прикреплен к заметке");
        });
        [RelayCommand]
        private void OpenFile(FileAttachment? attachment) => Run(() =>
        {
            if (attachment is null)
            {
                return;
            }

            FileOpener.Open(attachment);
        });
    }
}
