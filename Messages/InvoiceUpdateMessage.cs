using CommunityToolkit.Mvvm.Messaging.Messages;

namespace EzzAgencyPOS.Messages;

public class InvoiceUpdateMessage : ValueChangedMessage<bool>
{
    public InvoiceUpdateMessage() : base(true)
    {
    }
}
