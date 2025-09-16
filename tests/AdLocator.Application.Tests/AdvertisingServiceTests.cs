using AdLocator.Application.Services;
using AdLocator.Infrastructure;
using System.IO;
using System.Linq;
using Xunit;

namespace AdLocator.Application.Tests;

public class AdvertisingServiceTests
{
    [Fact]
    public void LoadAndQuery_BasicScenarios()
    {
        var loader = new TextFileLoader();
        var store = new InMemoryAdvertisingStore();
        var svc = new AdvertisingService(store, loader);

        var text = @"Яндекс.Директ:/ru
        Ревдинский рабочий:/ru/svrd/revda,/ru/svrd/pervik
        Крутая реклама:/ru/svrd
        Газета уральских москвичей:/ru/msk,/ru/permobl,/ru/chelobl";

        using var ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(text));
        svc.LoadFromStream(ms);

        var ads = svc.GetAds("/ru/svrd/revda").ToList();
        Assert.Contains("Яндекс.Директ", ads);
        Assert.Contains("Ревдинский рабочий", ads);
        Assert.Contains("Крутая реклама", ads);
    }
}
