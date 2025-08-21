using MovieScheduler.Commands;
using MovieScheduler.Models;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Data;
using System.Windows.Input;
using static System.Runtime.InteropServices.JavaScript.JSType;


namespace MovieScheduler.ViewModels
{
    public class MainViewModel : BaseViewModel, IDataErrorInfo
    {
        public ObservableCollection<ScheduleEntry> Schedule { get; } = new();
        public ObservableCollection<Theater> Theaters { get; } = new();
        private Theater? _selectedTheater;
        public Theater? SelectedTheater { get => _selectedTheater; set { _selectedTheater = value; Raise(); Raise(nameof(AvailableHalls)); } }
        public ObservableCollection<string> AvailableHalls => new(SelectedTheater?.Halls ?? new());


        private ScheduleEntry? _selected;
        public ScheduleEntry? SelectedEntry { get => _selected; set { _selected = value; Raise(); _removeCommand?.RaiseCanExecuteChanged(); } }


        // Input fields (kept separate to avoid complex converters):
        private string _movieName = string.Empty; public string MovieName { get => _movieName; set { _movieName = value; Raise(); _addCommand?.RaiseCanExecuteChanged(); } }
        private DateTime _date = DateTime.Today; public DateTime Date { get => _date; set { _date = value.Date; Raise(); } }
        private string _startText = "19:00"; public string StartText { get => _startText; set { _startText = value; Raise(); _addCommand?.RaiseCanExecuteChanged(); } }
        private string _durationText = "120"; public string DurationText { get => _durationText; set { _durationText = value; Raise(); _addCommand?.RaiseCanExecuteChanged(); } }
        private string _hall = string.Empty; public string Hall { get => _hall; set { _hall = value; Raise(); _addCommand?.RaiseCanExecuteChanged(); } }


        private readonly CollectionViewSource _scheduleViewSource;
        public ICollectionView ScheduleView => _scheduleViewSource.View;


        private readonly RelayCommand _addCommand;
        public ICommand AddCommand => _addCommand;
        private readonly RelayCommand _removeCommand;
        public ICommand RemoveCommand => _removeCommand;
        private readonly RelayCommand _clearCommand;
        public ICommand ClearCommand => _clearCommand;


        public MainViewModel()
        {
            // Seed some theaters & halls
            Theaters.Add(new Theater { Name = "Downtown Cinema", Halls = { "Hall 1", "Hall 2", "Hall 3" } });
            Theaters.Add(new Theater { Name = "Riverside Multiplex", Halls = { "A", "B", "C", "D" } });
            Theaters.Add(new Theater { Name = "Grand Palace", Halls = { "Main", "Blue", "Red" } });
            SelectedTheater = Theaters.FirstOrDefault();
            Hall = AvailableHalls.FirstOrDefault() ?? string.Empty;


            _scheduleViewSource = new CollectionViewSource { Source = Schedule };
            _scheduleViewSource.SortDescriptions.Add(new SortDescription(nameof(ScheduleEntry.Date), ListSortDirection.Ascending));
            _scheduleViewSource.SortDescriptions.Add(new SortDescription(nameof(ScheduleEntry.StartDateTime), ListSortDirection.Ascending));
            _scheduleViewSource.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ScheduleEntry.Theater)));
            _scheduleViewSource.GroupDescriptions.Add(new PropertyGroupDescription(nameof(ScheduleEntry.Hall)));


            _addCommand = new RelayCommand(Add, CanAdd);
            _removeCommand = new RelayCommand(Remove, () => SelectedEntry != null);
            _clearCommand = new RelayCommand(() => Schedule.Clear());
        }

        private bool CanAdd()
        {
            // Basic checks without parsing exceptions
            if (string.IsNullOrWhiteSpace(MovieName)) return false;
            if (SelectedTheater == null) return false;
            if (string.IsNullOrWhiteSpace(Hall)) return false;
            if (!TryParseTime(StartText, out _)) return false;
            if (!int.TryParse(DurationText, out var mins) || mins <= 0) return false;
            return true;
        }


        private void Add()
        {
            if (!TryParseTime(StartText, out var startTs)) return; // guard
            if (!int.TryParse(DurationText, out var mins) || mins <= 0) return;
            var entry = new ScheduleEntry
            {
                MovieName = MovieName.Trim(),
                Theater = SelectedTheater!.Name,
                Hall = Hall,
                Date = Date.Date,
                StartTime = startTs,
                Duration = TimeSpan.FromMinutes(mins)
            };


            if (ConflictsWithExisting(entry, out var conflict))
            {
                // Surface conflict via validation layer (Error property)
                _lastError = $"Time conflict with '{conflict!.MovieName}' in {conflict.Theater} / {conflict.Hall} from {conflict.StartDateTime:t} to {conflict.EndDateTime:t}.";
                Raise(nameof(Error));
                return;
            }


            Schedule.Add(entry);
            // reset friendly fields for quick entry
            MovieName = string.Empty;
            StartText = "";
            DurationText = "";
        }


        private void Remove()
        {
            if (SelectedEntry != null)
            {
                Schedule.Remove(SelectedEntry);
                SelectedEntry = null;
            }
        }


        private static bool TryParseTime(string text, out TimeSpan ts)
        {
            // Accept HH:mm or H:mm
            if (TimeSpan.TryParse(text, out ts))
                return true;
            ts = default;
            return false;
        }


        private bool ConflictsWithExisting(ScheduleEntry candidate, out ScheduleEntry? conflict)
        {
            foreach (var e in Schedule)
            {
                if (e.Theater != candidate.Theater) continue;
                if (e.Hall != candidate.Hall) continue;
                if (e.Date.Date != candidate.Date.Date) continue;
                var noOverlap = candidate.EndDateTime <= e.StartDateTime || e.EndDateTime <= candidate.StartDateTime;
                if (!noOverlap) { conflict = e; return true; }
            }
            conflict = null; return false;
        }

        // IDataErrorInfo implementation for simple UI feedback
        private string _lastError = string.Empty;
        public string Error => _lastError ?? string.Empty;
        public string this[string columnName]
        {
            get
            {
                _lastError = columnName switch
                {
                    nameof(MovieName) => string.IsNullOrWhiteSpace(MovieName) ? "Movie name is required." : string.Empty,
                    nameof(StartText) => TryParseTime(StartText, out _) ? string.Empty : "Start time must be HH:mm",
                    nameof(DurationText) => int.TryParse(DurationText, out var m) && m > 0 ? string.Empty : "Duration must be a positive number of minutes",
                    nameof(Hall) => string.IsNullOrWhiteSpace(Hall) ? "Choose a hall" : string.Empty,
                    _ => string.Empty
                };
                return _lastError;
            }
        }
    }
}