using System;
using System.Collections.Generic;

namespace LegacyRenewalApp
{
    public interface ITaxStrategy
    {
        decimal GetTaxRate(string country);
    }

    public class TaxStrategy : ITaxStrategy
    {
        private readonly Dictionary<string, decimal> _countryTaxRates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            { "Poland", 0.23m },
            { "Germany", 0.19m },
            { "Czech Republic", 0.21m },
            { "Norway", 0.25m }
        };

        public decimal GetTaxRate(string country)
        {
            return _countryTaxRates.TryGetValue(country, out var rate) ? rate : 0.20m;
        }
    }
}