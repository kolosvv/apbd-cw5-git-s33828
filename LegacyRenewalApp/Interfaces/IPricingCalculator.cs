namespace LegacyRenewalApp
{
    public interface IPricingCalculator
    {
        PricingResult Calculate(Customer customer, SubscriptionPlan plan, int seatCount, string paymentMethod, bool includePremiumSupport, bool useLoyaltyPoints);
    }
}