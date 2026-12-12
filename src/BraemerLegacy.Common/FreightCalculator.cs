using System;

namespace BraemerLegacy.Common
{
    /// <summary>
    /// Freight and commission maths.
    /// HISTORY: copied out of Fixture.aspx.cs in 2014. A second copy of the
    /// commission formula lives in trg_tblFixture_OnFixed - keep them aligned.
    /// </summary>
    public static class FreightCalculator
    {
        /// <summary>
        /// Gross freight / hire in USD.
        ///   VOY/COA + PMT     : rate * quantity
        ///   any + PDPR or TC  : rate * duration days
        ///   LUMPSUM           : rate
        ///   WS                : WS points / 100 * flat rate * quantity
        /// TODO: use the real Worldscale flat rate per route instead of a single setting (FD-877).
        /// </summary>
        public static decimal CalculateGrossFreight(string charterType, string rateBasis, decimal rate,
                                                    int? quantity, int? durationDays, decimal worldscaleFlat)
        {
            if (rate < 0) throw new ArgumentException("Rate cannot be negative");

            if (charterType == "TC" || rateBasis == "PDPR")
            {
                return Math.Round(rate * (durationDays ?? 0), 2);
            }
            if (rateBasis == "LUMPSUM")
            {
                return rate;
            }
            if (rateBasis == "WS")
            {
                return Math.Round(rate / 100m * worldscaleFlat * (quantity ?? 0), 2);
            }
            // default PMT
            return Math.Round(rate * (quantity ?? 0), 2);
        }

        public static decimal CalculateCommission(decimal grossFreight, decimal brokeragePct)
        {
            return Math.Round(grossFreight * brokeragePct / 100m, 2);
        }

        /// <summary>Net to owners after address commission and brokerage.</summary>
        public static decimal CalculateNetFreight(decimal grossFreight, decimal addressCommPct, decimal brokeragePct)
        {
            return Math.Round(grossFreight * (100m - addressCommPct - brokeragePct) / 100m, 2);
        }

        /// <summary>Demurrage = days over laytime * rate, pro-rata.</summary>
        public static decimal CalculateDemurrage(decimal laytimeAllowedHours, decimal laytimeUsedHours, decimal ratePerDay)
        {
            decimal over = laytimeUsedHours - laytimeAllowedHours;
            if (over <= 0) return 0;
            return Math.Round(over / 24m * ratePerDay, 2);
        }
    }
}
