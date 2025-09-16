using System.Collections.Generic;
using System.IO;

namespace AdLocator.Application.Interfaces;

/// <summary>
/// Парсер входного текстового файла со списком площадок и их локаций.
/// </summary>
public interface IFileLoader
{
    /// <summary>
    /// Читает поток и возвращает карту «площадка → перечисление локаций».
    /// </summary>
    IDictionary<string, IEnumerable<string>> Parse(Stream fileStream);
}
