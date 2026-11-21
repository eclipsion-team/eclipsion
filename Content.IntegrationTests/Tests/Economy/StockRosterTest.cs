using Content.Server.Cargo.Systems;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests.Economy;

[TestFixture]
public sealed class StockRosterTest
{
    [Test]
    public async Task DelistingDoesNotMoveOtherPrices()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var stocks = server.ResolveDependency<IEntitySystemManager>().GetEntitySystem<StockCompanySystem>();

        await server.WaitAssertion(() =>
        {
            stocks.ResetMarket();
            foreach (var company in stocks.GetCompanies())
                stocks.SetActive(company.Id, true);

            // shi crashes, then its faction is not in the next mode
            stocks.SetPrice("stock-company-shi", 150);
            stocks.SetActive("stock-company-shi", false);

            var dsm = stocks.GetCompany("stock-company-dsm")!;
            var tccc = stocks.GetCompany("stock-company-tccc")!;
            var dsmBefore = dsm.CurrentPrice;
            var tcccBefore = tccc.CurrentPrice;

            stocks.AddInstantShift("stock-company-fmn", 0.001f, "");

            Assert.That(dsm.CurrentPrice, Is.EqualTo(dsmBefore).Within(dsmBefore * 0.002f));
            Assert.That(tccc.CurrentPrice, Is.EqualTo(tcccBefore).Within(tcccBefore * 0.002f));

            stocks.SetActive("stock-company-shi", true);
            stocks.AddInstantShift("stock-company-fmn", 0.001f, "");

            Assert.That(dsm.CurrentPrice, Is.EqualTo(dsmBefore).Within(dsmBefore * 0.004f));
            Assert.That(stocks.GetCompany("stock-company-shi")!.CurrentPrice, Is.EqualTo(150f).Within(1f));

            stocks.ResetMarket();
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task AbsentFactionPriceStaysPut()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var stocks = server.ResolveDependency<IEntitySystemManager>().GetEntitySystem<StockCompanySystem>();

        await server.WaitAssertion(() =>
        {
            stocks.ResetMarket();
            foreach (var company in stocks.GetCompanies())
            {
                stocks.SetActive(company.Id, true);
                stocks.SetFrozen(company.Id, false);
            }

            // dsm sits this round out while ncwl takes a beating
            stocks.SetFrozen("stock-company-dsm", true);
            var dsm = stocks.GetCompany("stock-company-dsm")!;
            var dsmBefore = dsm.CurrentPrice;

            stocks.AddInstantShift("stock-company-ncwl", -0.3f, "");
            Assert.That(dsm.CurrentPrice, Is.EqualTo(dsmBefore).Within(0.01f), "An absent faction soaked up the losses.");
            Assert.That(stocks.AddPressure("stock-company-dsm", 0.2f, 5, ""), Is.False);

            stocks.SetFrozen("stock-company-dsm", false);
            stocks.AddInstantShift("stock-company-ncwl", -0.3f, "");
            Assert.That(dsm.CurrentPrice, Is.GreaterThan(dsmBefore), "A fielded faction stopped taking part.");

            stocks.ResetMarket();
        });

        await pair.CleanReturnAsync();
    }
}
