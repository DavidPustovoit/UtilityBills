using System;
using System.IO;
using System.Text;
using Var14.Application.Abstractions;
using Var14.Application.Pricing;
using Var14.Application.Services;
using Var14.Infrastructure.Logging;
using Var14.Infrastructure.Storage;
using Var14.Infrastructure.Time;

namespace Var14.App;

internal static class Program
{
    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        string dataDir = ResolveDataDirectory();
        IClock clock = new SystemClock();
        IAppLogger logger = new FileAppLogger(Path.Combine(dataDir, "app.log"), clock);
        IUtilityBillRepository billRepo = new JsonUtilityBillRepository(
            Path.Combine(dataDir, "bills.json"),
            logger);
        ISubscriberRepository subscriberRepo = new JsonSubscriberRepository(
            Path.Combine(dataDir, "subscribers.json"));
        ITariffCatalog tariffCatalog = new JsonTariffCatalog(
            Path.Combine(dataDir, "tariffs.json"));
        IPricingPolicy pricing = new TieredPrivilegePricingPolicy();

        var billService = new UtilityBillService(
            billRepo,
            subscriberRepo,
            tariffCatalog,
            pricing,
            clock,
            logger);
        var reportService = new BuildingReportService(billRepo, subscriberRepo, logger);

        var menu = new ConsoleMenu(
            billService,
            reportService,
            subscriberRepo,
            tariffCatalog,
            clock);
        menu.Run();
    }

    private static string ResolveDataDirectory()
    {
        string currentCandidate = Path.Combine(Directory.GetCurrentDirectory(), "data");
        if (Directory.Exists(currentCandidate))
        {
            return currentCandidate;
        }

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "data");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return currentCandidate;
    }
}
