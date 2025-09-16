using AdLocator.Application.Interfaces;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AdLocator.Application.Services;

/// <summary>
/// Фасад приложения: координирует загрузку данных и поиск площадок.
/// </summary>
public class AdvertisingService
{
    private readonly IAdvertisingStore _store;
    private readonly IFileLoader _loader;

    /// <summary>
    /// Создаёт сервис с внедрёнными хранилищем и парсером.
    /// </summary>
    public AdvertisingService(IAdvertisingStore store, IFileLoader loader)
    {
        _store = store;
        _loader = loader;
    }

    /// <summary>
    /// Выполняет «чистую загрузку»: парсит поток и атомарно заменяет данные в хранилище.
    /// </summary>
    public void LoadFromStream(Stream fileStream)
    {
        var map = _loader.Parse(fileStream);
        _store.ReplaceAll(map);
    }

    /// <summary>
    /// Находит площадки для локации с учётом вложенности путей.
    /// </summary>
    public IEnumerable<string> GetAds(string location)
    {
        if (string.IsNullOrWhiteSpace(location)) return Enumerable.Empty<string>();
        return _store.FindAdsForLocation(location);
    }

    /// <summary>
    /// Возвращает снимок текущей карты «площадка → локации».
    /// </summary>
    public IDictionary<string, IEnumerable<string>> GetAll()
    {
        return _store.GetAll();
    }
}
