using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;

namespace DataGridEx;

/// <summary>Элемент списка значений фильтра: значение + галочка (UI-only).</summary>
public sealed class FilterValueItem : INotifyPropertyChanged
{
    private bool _isChecked = true;

    public FilterValueItem(object? value, string? display = null)
    {
        Value = value;
        Display = display ?? value?.ToString() ?? string.Empty;
    }

    public object? Value { get; }
    public string Display { get; }

    public bool IsChecked
    {
        get => _isChecked;
        set
        {
            if (_isChecked != value)
            {
                _isChecked = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked)));
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>
/// UI-состояние фильтра колонки: введённые пользователем значения и команды.
/// Логику фильтрации НЕ содержит (пока только UI).
/// </summary>
public sealed class ColumnFilterState : INotifyPropertyChanged
{
    private string _searchText = string.Empty;
    private object? _rangeFrom;
    private object? _rangeTo;
    private DateTime? _dateFrom;
    private DateTime? _dateTo;
    private bool? _isAllSelected = true;
    private bool _isActive;

    public ColumnFilterState()
    {
        Values = new ObservableCollection<FilterValueItem>();
        Values.CollectionChanged += OnValuesChanged;
        SelectAllCommand = new RelayCommand(_ => SetAll(true));
        ClearAllCommand = new RelayCommand(_ => SetAll(false));
        ClearFilterCommand = new RelayCommand(_ => ClearFilter());
        SetAllCommand = new RelayCommand(p => SetAll(p is bool b ? b : true));
        ToggleAllCommand = new RelayCommand(_ => SetAll(IsAllSelected != true));
    }

    /// <summary>Строка поиска (String/Simple/Number).</summary>
    public string SearchText
    {
        get => _searchText;
        set { _searchText = value; Raise(nameof(SearchText)); Refresh(); }
    }

    /// <summary>Нижняя граница диапазона (Date/Number); null = открытая.</summary>
    public object? RangeFrom
    {
        get => _rangeFrom;
        set { _rangeFrom = value; Raise(nameof(RangeFrom)); Refresh(); }
    }

    /// <summary>Верхняя граница диапазона (Date/Number); null = открытая.</summary>
    public object? RangeTo
    {
        get => _rangeTo;
        set { _rangeTo = value; Raise(nameof(RangeTo)); Refresh(); }
    }

    /// <summary>Нижняя граница диапазона дат (пикер); null = открытая.</summary>
    public DateTime? DateFrom
    {
        get => _dateFrom;
        set { _dateFrom = value; Raise(nameof(DateFrom)); Refresh(); }
    }

    /// <summary>Верхняя граница диапазона дат (пикер); null = открытая.</summary>
    public DateTime? DateTo
    {
        get => _dateTo;
        set { _dateTo = value; Raise(nameof(DateTo)); Refresh(); }
    }

    /// <summary>Список имеющихся значений с галочками.</summary>
    public ObservableCollection<FilterValueItem> Values { get; }

    /// <summary>true — все, false — ни одного, null — частично.</summary>
    public bool? IsAllSelected
    {
        get => _isAllSelected;
        private set { _isAllSelected = value; Raise(nameof(IsAllSelected)); }
    }

    /// <summary>Задан ли фильтр (UI-признак для индикации).</summary>
    public bool IsActive
    {
        get => _isActive;
        private set { _isActive = value; Raise(nameof(IsActive)); }
    }

    public ICommand SelectAllCommand { get; }
    public ICommand ClearAllCommand { get; }
    public ICommand ClearFilterCommand { get; }
    /// <summary>Выбрать все (true) / очистить все (false) — для tri-state галочки.</summary>
    public ICommand SetAllCommand { get; }
    /// <summary>Клик галочки «Выбрать все»: если все выбраны — очистить, иначе — выбрать все.</summary>
    public ICommand ToggleAllCommand { get; }

    private void SetAll(bool check)
    {
        foreach (var item in Values) item.IsChecked = check;
        Refresh();
    }

    private void ClearFilter()
    {
        _searchText = string.Empty; Raise(nameof(SearchText));
        _rangeFrom = null; Raise(nameof(RangeFrom));
        _rangeTo = null; Raise(nameof(RangeTo));
        _dateFrom = null; Raise(nameof(DateFrom));
        _dateTo = null; Raise(nameof(DateTo));
        foreach (var item in Values) item.IsChecked = true;
        Refresh();
    }

    private void OnValuesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null)
            foreach (FilterValueItem i in e.OldItems) i.PropertyChanged -= OnItemChanged;
        if (e.NewItems != null)
            foreach (FilterValueItem i in e.NewItems) i.PropertyChanged += OnItemChanged;
        Refresh();
    }

    private void OnItemChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FilterValueItem.IsChecked)) Refresh();
    }

    private void Refresh()
    {
        int checkedCount = 0;
        foreach (var item in Values) if (item.IsChecked) checkedCount++;
        IsAllSelected = Values.Count == 0 ? true
            : checkedCount == Values.Count ? true
            : checkedCount == 0 ? false
            : (bool?)null;
        IsActive = !string.IsNullOrEmpty(SearchText) || RangeFrom != null || RangeTo != null
            || DateFrom != null || DateTo != null
            || (Values.Count > 0 && checkedCount < Values.Count);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    private sealed class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute;
        public RelayCommand(Action<object?> execute) => _execute = execute;
        public event EventHandler? CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object? parameter) => true;
        public void Execute(object? parameter) => _execute(parameter);
    }
}