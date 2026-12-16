using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection.Metadata;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.ViewModels
{
    public partial class NoteViewModel : ObservableObject
    {
        private readonly DatabaseService _database;

        public ObservableCollection<Note> Notes { get; } = new();

        [ObservableProperty]
        private Note? _selectedNote;

        [ObservableProperty]
        private string _title = string.Empty;

        [ObservableProperty]
        private string _content = string.Empty;

        [ObservableProperty]
        private string _message = string.Empty;

        public event Action? Changed;

        public NoteViewModel() : this(DatabaseService.CreateInitialized())
        {
        }
>
        public NoteViewModel(DatabaseService database)
        {
            _database = database;
            LoadNotes();
        }

        /// <summary>
        /// загружает заметки из бд
        /// </summary>
        private void LoadNotes()
        {
            Notes.Clear();
            foreach (var note in _database.GetNotes())
                Notes.Add(note);
            Changed?.Invoke();
        }

        partial void OnSelectedNoteChanged(Note? value)
        {
            if (value is null)
                return;
            Title = value.Title;
            Content = value.Content;
            Message = string.Empty;
        }

        /// <summary>
        /// новая заметка
        /// </summary>
        [RelayCommand]
        private void Add()
        {
            if (string.IsNullOrWhiteSpace(Title))
            {
                Message = "Введите заголовок заметки";
                return;
            }
            _database.AddNote(Title.Trim(), Content);
            LoadNotes();
            Clear();
            Message = "Заметка добавлена";
        }

        /// <summary>
        /// сохраняет изменения выбранной заметки
        /// </summary>
        [RelayCommand]
        private void Save()
        {
            if (SelectedNote is null)
            {
                Message = "Выберите заметку в таблице";
                return;
            }

            if (string.IsNullOrWhiteSpace(Title))
            {
                Message = "Введите заголовок заметки";
                return;
            }

            int id = SelectedNote.Id;
            _database.UpdateNote(id, Title.Trim(), Content);
            LoadNotes();
            SelectedNote = Notes.FirstOrDefault(note => note.Id == id);
            Message = "Изменения сохранены";
        }

        /// <summary>
        ///удаляет заметку
        /// </summary>
        [RelayCommand]
        private void Delete()
        {
            if (SelectedNote is null)
            {
                Message = "Выберите заметку в таблице";
                return;
            }
            _database.DeleteNote(SelectedNote.Id);
            LoadNotes();
            Clear();
            Message = "Заметка удалена";
        }

        [RelayCommand]
        private void Clear()
        {
            SelectedNote = null;
            Title = string.Empty;
            Content = string.Empty;
            Message = string.Empty;
        }
    }
}
