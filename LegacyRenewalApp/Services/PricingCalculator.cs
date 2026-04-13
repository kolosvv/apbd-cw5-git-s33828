using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace LegacyRenewalApp
{
    public class PricingCalculator : IPricingCalculator
    {
        private readonly ITaxStrategy _taxStrategy;
        private readonly IEnumerable<IPaymentFeeStrategy> _paymentStrategies;

        public PricingCalculator(ITaxStrategy taxStrategy, IEnumerable<IPaymentFeeStrategy> paymentStrategies)
        {
            _taxStrategy = taxStrategy;
            _paymentStrategies = paymentStrategies;
        }

        public PricingResult Calculate(Customer customer, SubscriptionPlan plan, int seatCount, string paymentMethod, bool includePremiumSupport, bool useLoyaltyPoints)
        {
            var notes = new StringBuilder();
            
            decimal baseAmount = (plan.MonthlyPricePerSeat * seatCount * 12m) + plan.SetupFee;
            decimal discountAmount = CalculateDiscounts(customer, plan, baseAmount, seatCount, useLoyaltyPoints, notes);

            decimal subtotalAfterDiscount = baseAmount - discountAmount;
            if (subtotalAfterDiscount < 300m)
            {
                subtotalAfterDiscount = 300m;
                notes.Append("minimum discounted subtotal applied; ");
            }

            decimal supportFee = CalculateSupportFee(plan.Code, includePremiumSupport, notes);

            decimal amountForPaymentFee = subtotalAfterDiscount + supportFee;
            var paymentStrategy = _paymentStrategies.FirstOrDefault(s => s.AppliesTo(paymentMethod)) 
                ?? throw new ArgumentException("Unsupported payment method");
            
            decimal paymentFee = paymentStrategy.CalculateFee(amountForPaymentFee);
            notes.Append(paymentStrategy.FeeNote);

            decimal taxRate = _taxStrategy.GetTaxRate(customer.Country);
            decimal taxBase = subtotalAfterDiscount + supportFee + paymentFee;
            decimal taxAmount = taxBase * taxRate;
            decimal finalAmount = taxBase + taxAmount;

            if (finalAmount < 500m)
            {
                finalAmount = 500m;
                notes.Append("minimum invoice amount applied; ");
            }

            return new PricingResult
            {
                BaseAmount = Math.Round(baseAmount, 2, MidpointRounding.AwayFromZero),
                DiscountAmount = Math.Round(discountAmount, 2, MidpointRounding.AwayFromZero),
                SupportFee = Math.Round(supportFee, 2, MidpointRounding.AwayFromZero),
                PaymentFee = Math.Round(paymentFee, 2, MidpointRounding.AwayFromZero),
                TaxAmount = Math.Round(taxAmount, 2, MidpointRounding.AwayFromZero),
                FinalAmount = Math.Round(finalAmount, 2, MidpointRounding.AwayFromZero),
                Notes = notes.ToString().Trim()
            };
        }

        private decimal CalculateDiscounts(Customer customer, SubscriptionPlan plan, decimal baseAmount, int seatCount, bool useLoyaltyPoints, StringBuilder notes)
        {
            decimal discount = 0m;

            switch (customer.Segment)
            {
                case "Silver": discount += baseAmount * 0.05m; notes.Append("silver discount; "); break;
                case "Gold": discount += baseAmount * 0.10m; notes.Append("gold discount; "); break;
                case "Platinum": discount += baseAmount * 0.15m; notes.Append("platinum discount; "); break;
                case "Education" when plan.IsEducationEligible: discount += baseAmount * 0.20m; notes.Append("education discount; "); break;
            }

            if (customer.YearsWithCompany >= 5) { discount += baseAmount * 0.07m; notes.Append("long-term loyalty discount; "); }
            else if (customer.YearsWithCompany >= 2) { discount += baseAmount * 0.03m; notes.Append("basic loyalty discount; "); }

            if (seatCount >= 50) { discount += baseAmount * 0.12m; notes.Append("large team discount; "); }
            else if (seatCount >= 20) { discount += baseAmount * 0.08m; notes.Append("medium team discount; "); }
            else if (seatCount >= 10) { discount += baseAmount * 0.04m; notes.Append("small team discount; "); }

            if (useLoyaltyPoints && customer.LoyaltyPoints > 0)
            {
                int pointsToUse = Math.Min(customer.LoyaltyPoints, 200);
                discount += pointsToUse;
                notes.Append($"loyalty points used: {pointsToUse}; ");
            }

            return discount;
        }

        private decimal CalculateSupportFee(string planCode, bool includePremiumSupport, StringBuilder notes)
        {
            if (!includePremiumSupport) return 0m;

            notes.Append("premium support included; ");
            return planCode switch
            {
                "START" => 250m,
                "PRO" => 400m,
                "ENTERPRISE" => 700m,
                _ => 0m
            };
        }
    }
}