namespace DataGridEx;

/// <summary>Тип фильтра колонки (пока только UI).</summary>
public enum FilterKind
{
    /// <summary>Без фильтра.</summary>
    None,
    /// <summary>Строковый: поиск + список значений с галочками.</summary>
    String,
    /// <summary>Числовой: поле ввода + список чисел.</summary>
    Number,
    /// <summary>Даты: диапазоны (в т.ч. открытые) + список дат.</summary>
    Date,
    /// <summary>Простой: строка ввода под заголовком.</summary>
    Simple,
}