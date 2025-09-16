using AdLocator.Application.Interfaces;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AdLocator.Infrastructure;

public class TextFileLoader : IFileLoader
{
    public IDictionary<string, IEnumerable<string>> Parse(Stream fileStream)
    {
        var dict = new Dictionary<string, IEnumerable<string>>(StringComparer.OrdinalIgnoreCase);
        using var reader = new StreamReader(fileStream);
        string? line;

        while ((line = reader.ReadLine()) != null)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            var parts = line.Split(':', 2);
            if (parts.Length == 0) continue;
            var name = parts[0].Trim();
            if (string.IsNullOrEmpty(name)) continue;

            IEnumerable<string> locations = Array.Empty<string>();
            if (parts.Length == 2)
            {
                locations = parts[1]
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Select(Normalize);
            }

            dict[name] = locations;
        }
        return dict;
    }

    private string Normalize(string s) => s.StartsWith("/") ? s : "/" + s;
}
