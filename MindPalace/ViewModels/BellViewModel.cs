using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPalace.Data;
using MindPalace.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MindPalace.ViewModels
{
    public partial class BellViewModel : ObservableObject
    {
        private readonly DatabaseService _database;
        public ObservableCollection<BellSchedule> Bells { get; } = new();



        [ObservableProperty]
        private BellSchedule? _selectedBell;
        [ObservableProperty]
        private string _pairNumberText = string.Empty;
        [ObservableProperty]
        private string _startTimeText = string.Empty;

        [ObservableProperty]
        private string _endTimeText = string.Empty;

        [ObservableProperty]
        private string _message = string.Empty;

        public event Action? Changed;

        public BellViewModel() : this(DatabaseService.CreateInitialized())
        {
        }

        public BellViewModel(DatabaseService database)
        {
            _database = database;
            LoadBells();
        }


        private void LoadBells()
        {
            Bells.Clear();

            foreach (var bell in _database.GetBells())
                Bells.Add(bell);
            Changed?.Invoke();
        }

        partial void OnSelectedBellChanged(BellSchedule? value)
        {
            if (value is null)
                return;
            PairNumberText = value.PairNumber.ToString();
            StartTimeText = value.StartText;
            EndTimeText = value.EndText;
            Message = string.Empty;
        }

        [RelayCommand]
        private void Add()
        {
            if (!CheckFields(out int pairNumber, out TimeSpan start, out TimeSpan end))
                return;
            _database.AddBell(pairNumber, start, end);
            LoadBells();
            Clear();
            Message = "Звонок добавлен";
        }

        [RelayCommand]
        private void Save()
        {
            if (SelectedBell == null)
            {
                Message = "Выберите звонок в таблице";
                return;
            }
            if (!CheckFields(out int pairNumber, out TimeSpan start, out TimeSpan end))
                return;

                int id = SelectedBell.Id;

            _database.UpdateBell(id, pairNumber, start, end);
            LoadBells();

            SelectedBell = Bells.FirstOrDefault(bell => bell.Id == id);
            Message = "Изменения сохранены";
        }

        [RelayCommand]
        private void Delete()
        {
            if (SelectedBell is null)
            {
                Message = "Выберите звонок в таблице";
                return;
            }

            _database.DeleteBell(SelectedBell.Id);
            LoadBells();
            Clear();
            Message = "Звонок удален";
        }

        [RelayCommand]
        private void Clear()
        {
            SelectedBell = null;
            PairNumberText = string.Empty;
            StartTimeText = string.Empty;
            EndTimeText = string.Empty;
            Message = string.Empty;
        }

        private bool CheckFields(out int pairNumber, out TimeSpan start, out TimeSpan end)
        {
            pairNumber = 0;
            start = TimeSpan.Zero;
            end = TimeSpan.Zero;

            if (!int.TryParse(PairNumberText, out pairNumber) || pairNumber <= 0)
            {
                Message = "Номер пары должен быть числом и больше нуля";
                return false;
            }

            if (!TimeSpan.TryParse(StartTimeText, out start))
            {
                Message = "Время начала введите в формате 08:30";
                return false;
            }

            if (!TimeSpan.TryParse(EndTimeText, out end))
            {
                Message = "Время конца введите в формате 10:00";
                return false;
            }

            if (end <= start)
            {
                Message = "Конец пары должен быть позже начала";
                return false;
            }

            return true;
        }
    }
}
