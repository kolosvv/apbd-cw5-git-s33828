namespace LegacyRenewalApp
{
    public interface IPaymentFeeStrategy
    {
        bool AppliesTo(string paymentMethod);
        decimal CalculateFee(decimal subtotal);
        string FeeNote { get; }
    }

    public class CardPaymentStrategy : IPaymentFeeStrategy
    {
        public bool AppliesTo(string method) => method == "CARD";
        public decimal CalculateFee(decimal subtotal) => subtotal * 0.02m;
        public string FeeNote => "card payment fee; ";
    }

    public class BankTransferPaymentStrategy : IPaymentFeeStrategy
    {
        public bool AppliesTo(string method) => method == "BANK_TRANSFER";
        public decimal CalculateFee(decimal subtotal) => subtotal * 0.01m;
        public string FeeNote => "bank transfer fee; ";
    }

    public class PayPalPaymentStrategy : IPaymentFeeStrategy
    {
        public bool AppliesTo(string method) => method == "PAYPAL";
        public decimal CalculateFee(decimal subtotal) => subtotal * 0.035m;
        public string FeeNote => "paypal fee; ";
    }

    public class InvoicePaymentStrategy : IPaymentFeeStrategy
    {
        public bool AppliesTo(string method) => method == "INVOICE";
        public decimal CalculateFee(decimal subtotal) => 0m;
        public string FeeNote => "invoice payment; ";
    }
}