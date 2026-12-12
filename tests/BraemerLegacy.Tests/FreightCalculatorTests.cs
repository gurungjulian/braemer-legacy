using BraemerLegacy.Common;

namespace BraemerLegacy.Tests
{
    // The only unit tests in the solution. Written in 2016 for an audit; rarely run.
    [TestClass]
    public class FreightCalculatorTests
    {
        [TestMethod]
        public void Voyage_PerMetricTonne()
        {
            Assert.AreEqual(1997500m, FreightCalculator.CalculateGrossFreight("VOY", "PMT", 11.75m, 170000, null, 20m));
        }

        [TestMethod]
        public void TimeCharter_UsesDuration()
        {
            Assert.AreEqual(1350000m, FreightCalculator.CalculateGrossFreight("TC", "PDPR", 15000m, null, 90, 20m));
        }

        [TestMethod]
        public void Worldscale_UsesFlatRate()
        {
            // WS 50 * $20 flat * 270,000 mt
            Assert.AreEqual(2700000m, FreightCalculator.CalculateGrossFreight("VOY", "WS", 50m, 270000, null, 20m));
        }

        [TestMethod]
        public void Lumpsum_IsRate()
        {
            Assert.AreEqual(850000m, FreightCalculator.CalculateGrossFreight("VOY", "LUMPSUM", 850000m, 50000, null, 20m));
        }

        [TestMethod]
        public void Commission_IsBrokeragePct()
        {
            Assert.AreEqual(24968.75m, FreightCalculator.CalculateCommission(1997500m, 1.25m));
        }

        [TestMethod]
        public void NetFreight_DeductsAllCommissions()
        {
            Assert.AreEqual(950000m, FreightCalculator.CalculateNetFreight(1000000m, 3.75m, 1.25m));
        }

        [TestMethod]
        public void Demurrage_ProRata()
        {
            Assert.AreEqual(15000m, FreightCalculator.CalculateDemurrage(72m, 84m, 30000m));
            Assert.AreEqual(0m, FreightCalculator.CalculateDemurrage(72m, 60m, 30000m));
        }
    }
}
