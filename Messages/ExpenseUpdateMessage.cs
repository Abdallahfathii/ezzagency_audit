using CommunityToolkit.Mvvm.Messaging.Messages;

namespace EzzAgencyPOS.Messages;

public class ExpenseUpdateMessage : ValueChangedMessage<bool>
{
    public ExpenseUpdateMessage() : base(true)
    {
    }
}