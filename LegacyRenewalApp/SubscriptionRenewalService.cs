using System;
using System.Collections.Generic;

namespace LegacyRenewalApp
{
    public class SubscriptionRenewalService
    {
        private readonly ICustomerRepository _customerRepository;
        private readonly ISubscriptionPlanRepository _planRepository;
        private readonly IPricingCalculator _pricingCalculator;
        private readonly IInvoiceStorage _invoiceStorage;
        private readonly INotificationService _notificationService;

        public SubscriptionRenewalService() : this(
            new CustomerRepository(),
            new SubscriptionPlanRepository(),
            new PricingCalculator(
                new TaxStrategy(),
                new List<IPaymentFeeStrategy>
                {
                    new CardPaymentStrategy(),
                    new BankTransferPaymentStrategy(),
                    new PayPalPaymentStrategy(),
                    new InvoicePaymentStrategy()
                }),
            new BillingGatewayAdapter(),
            new BillingGatewayAdapter())
        {
        }

        public SubscriptionRenewalService(
            ICustomerRepository customerRepository,
            ISubscriptionPlanRepository planRepository,
            IPricingCalculator pricingCalculator,
            IInvoiceStorage invoiceStorage,
            INotificationService notificationService)
        {
            _customerRepository = customerRepository;
            _planRepository = planRepository;
            _pricingCalculator = pricingCalculator;
            _invoiceStorage = invoiceStorage;
            _notificationService = notificationService;
        }

        public RenewalInvoice CreateRenewalInvoice(
            int customerId,
            string planCode,
            int seatCount,
            string paymentMethod,
            bool includePremiumSupport,
            bool useLoyaltyPoints)
        {
            ValidateInputs(customerId, planCode, seatCount, paymentMethod);

            string normalizedPlanCode = planCode.Trim().ToUpperInvariant();
            string normalizedPaymentMethod = paymentMethod.Trim().ToUpperInvariant();

            var customer = _customerRepository.GetById(customerId);
            var plan = _planRepository.GetByCode(normalizedPlanCode);

            if (!customer.IsActive)
            {
                throw new InvalidOperationException("Inactive customers cannot renew subscriptions");
            }

            var pricingResult = _pricingCalculator.Calculate(
                customer, plan, seatCount, normalizedPaymentMethod, includePremiumSupport, useLoyaltyPoints);

            var invoice = CreateInvoiceModel(customerId, normalizedPlanCode, normalizedPaymentMethod, seatCount, customer.FullName, pricingResult);

            _invoiceStorage.SaveInvoice(invoice);
            NotifyCustomer(customer, normalizedPlanCode, invoice.FinalAmount);

            return invoice;
        }

        private static void ValidateInputs(int customerId, string planCode, int seatCount, string paymentMethod)
        {
            if (customerId <= 0) throw new ArgumentException("Customer id must be positive");
            if (string.IsNullOrWhiteSpace(planCode)) throw new ArgumentException("Plan code is required");
            if (seatCount <= 0) throw new ArgumentException("Seat count must be positive");
            if (string.IsNullOrWhiteSpace(paymentMethod)) throw new ArgumentException("Payment method is required");
        }

        private RenewalInvoice CreateInvoiceModel(int customerId, string planCode, string paymentMethod, int seatCount, string customerName, PricingResult pricing)
        {
            return new RenewalInvoice
            {
                InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{customerId}-{planCode}",
                CustomerName = customerName,
                PlanCode = planCode,
                PaymentMethod = paymentMethod,
                SeatCount = seatCount,
                BaseAmount = pricing.BaseAmount,
                DiscountAmount = pricing.DiscountAmount,
                SupportFee = pricing.SupportFee,
                PaymentFee = pricing.PaymentFee,
                TaxAmount = pricing.TaxAmount,
                FinalAmount = pricing.FinalAmount,
                Notes = pricing.Notes,
                GeneratedAt = DateTime.UtcNow
            };
        }

        private void NotifyCustomer(Customer customer, string planCode, decimal finalAmount)
        {
            if (string.IsNullOrWhiteSpace(customer.Email)) return;

            string subject = "Subscription renewal invoice";
            string body = $"Hello {customer.FullName}, your renewal for plan {planCode} " +
                          $"has been prepared. Final amount: {finalAmount:F2}.";

            _notificationService.SendEmail(customer.Email, subject, body);
        }
    }
}