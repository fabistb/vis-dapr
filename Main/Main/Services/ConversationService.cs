using Dapr.AI.Conversation;
using Dapr.AI.Conversation.ConversationRoles;
using Dapr.Client;
using Main.Models;

namespace Main.Services;

public class ConversationService : IConversationService
{
    internal const string ComponentName = "conversation";

    private readonly DaprConversationClient _conversationClient;

    public ConversationService(DaprConversationClient conversationClient)
    {
        _conversationClient = conversationClient;
    }
    
    public async Task<string> Conversation(ConversationDto conversation)
    {
        var response = await _conversationClient.ConverseAsync(
            [new ConversationInput([new UserMessage { Content = [new MessageContent(conversation.Prompt)] }])],
            new ConversationOptions(ComponentName));

        var output = string.Concat(response.Outputs.SelectMany(o => o.Choices).Select(c => c.Message.Content));
        return output;
    }
}