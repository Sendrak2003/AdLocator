using AdLocator.Application.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AdLocator.Infrastructure;

/// <summary>
/// In-memory хранилище на базе префиксного дерева (trie) для быстрого поиска площадок по локации.
/// Также поддерживает обратную карту «площадка → множество локаций» для вывода и диагностики.
/// </summary>
public class InMemoryAdvertisingStore : IAdvertisingStore
{
    private class TrieNode
    {
        /// <summary>Потомки по сегментам пути.</summary>
        public Dictionary<string, TrieNode> Children { get; } = new();
        /// <summary>Площадки, применимые на данном префиксе пути.</summary>
        public HashSet<string> Ads { get; } = new();
    }

    private readonly TrieNode _root = new();
    private readonly Dictionary<string, HashSet<string>> _adToLocations = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public void ReplaceAll(IDictionary<string, IEnumerable<string>> adToLocations)
    {
        lock (_root)
        {
            _root.Children.Clear();
            _root.Ads.Clear();
            _adToLocations.Clear();

            foreach (var kv in adToLocations)
            {
                string adName = kv.Key.Trim();
                var locSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var loc in kv.Value)
                {
                    var normalized = Normalize(loc);
                    locSet.Add(normalized);
                    var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);
                    Insert(parts, adName);
                }
                _adToLocations[adName] = locSet;
            }
        }
    }

    private void Insert(string[] parts, string adName)
    {
        var node = _root;
        foreach (var p in parts)
        {
            if (!node.Children.TryGetValue(p, out var child))
            {
                child = new TrieNode();
                node.Children[p] = child;
            }
            node = child;
        }
        node.Ads.Add(adName);
    }

    private string Normalize(string loc) => string.IsNullOrWhiteSpace(loc) ? "/" :
        (loc.StartsWith("/") ? loc : "/" + loc);

    /// <inheritdoc />
    public IEnumerable<string> FindAdsForLocation(string location)
    {
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parts = Normalize(location).Split('/', StringSplitOptions.RemoveEmptyEntries);
        var node = _root;

        foreach (var a in _root.Ads) result.Add(a);

        foreach (var p in parts)
        {
            if (!node.Children.TryGetValue(p, out node)) break;
            foreach (var a in node.Ads) result.Add(a);
        }

        return result;
    }

    /// <inheritdoc />
    public IDictionary<string, IEnumerable<string>> GetAll()
    {
        // Возвращаем копию для безопасности
        return _adToLocations.ToDictionary(
            kv => kv.Key,
            kv => kv.Value.AsEnumerable(),
            StringComparer.OrdinalIgnoreCase);
    }
}
