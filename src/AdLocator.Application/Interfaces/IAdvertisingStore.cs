using System.Collections.Generic;

namespace AdLocator.Application.Interfaces;

/// <summary>
/// In-memory хранилище соответствий «площадка → локации» и быстрый поиск площадок по локации.
/// </summary>
public interface IAdvertisingStore
{
    /// <summary>
    /// Полностью заменяет содержимое хранилища новыми данными.
    /// Операция считается редкой и должна выполняться атомарно.
    /// </summary>
    void ReplaceAll(IDictionary<string, IEnumerable<string>> adToLocations);

    /// <summary>
    /// Возвращает все площадки, подходящие для указанной локации с учётом вложенности путей.
    /// </summary>
    IEnumerable<string> FindAdsForLocation(string location);

    /// <summary>
    /// Возвращает текущую карту «площадка → перечисление локаций» (копию/снимок).
    /// </summary>
    IDictionary<string, IEnumerable<string>> GetAll();
}
