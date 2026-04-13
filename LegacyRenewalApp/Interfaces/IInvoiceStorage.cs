namespace LegacyRenewalApp
{
    public interface IInvoiceStorage
    {
        void SaveInvoice(RenewalInvoice invoice);
    }
}