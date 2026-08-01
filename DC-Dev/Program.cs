using Microsoft.Extensions.Configuration;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System;
internal class Program
{
     static async Task Main(string[] args)
    {
        //get configuration from appsettings.jso
        IConfiguration configuration = new ConfigurationBuilder()
              .SetBasePath(Directory.GetCurrentDirectory())
              .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
              .AddEnvironmentVariables()
              .AddUserSecrets<Program>()
              .Build();
        string? modelId = configuration["ModelId"];
        string? endpoint = configuration["Endpoint"];
        string? apikey = configuration["ApiKey"];

        var builder = Kernel.CreateBuilder();
        builder.AddAzureOpenAIChatCompletion(modelId, endpoint, apikey);


        Kernel kernel = builder.Build();
        var chat = kernel.GetRequiredService<IChatCompletionService>();

        // Create a chat history to maintain the context of the conversation
        var chatHistory = new ChatHistory();


        // Set up the prompt execution settings
        OpenAIPromptExecutionSettings settings = new()
        {
            ChatSystemPrompt = "You are a helpful assistant that answers in friendly manner.",
            //Temperature = 0.9,
            //MaxTokens = 800,
        };

        //Create a ChatHistoryTrunctionReducer to manage the chat history and reduce it when it exceeds a certain limit
        var chatHistoryReducer = new ChatHistoryTruncationReducer(targetCount: 2); // Set the maximum token limit to 2
          // var reducer = new ChatHistorySummarizationReducer(chat, 2, 2);

        while (true)
        {
            Console.Write("\nEnter your Prompt:");
            string userMessage = Console.ReadLine();

            if (string.IsNullOrEmpty(userMessage))
                break;
            string fullMessage = "";
            OpenAI.Chat.ChatTokenUsage usage = null;
            chatHistory.AddUserMessage(userMessage);

            await foreach (StreamingChatMessageContent responseChunk in chat.GetStreamingChatMessageContentsAsync(chatHistory, settings))
            {
                // Print response to console
                Console.Write(responseChunk.Content);
                fullMessage += responseChunk.Content;
                usage = ((OpenAI.Chat.StreamingChatCompletionUpdate)responseChunk.InnerContent).Usage;
            }
            // Add response to chat history
            chatHistory.AddAssistantMessage(fullMessage);
            //var response = await chat.GetChatMessageContentAsync(chatHistory, settings);
            //// Add chat message to the chat history
            //chatHistory.Add(response);
            //usage = ((OpenAI.Chat.ChatCompletion)response.InnerContent).Usage;
            //Console.WriteLine(response.Content);
            Console.WriteLine($"Token Usage - Input: {usage.InputTokenCount}, Output: {usage.OutputTokenCount}, Total: {usage.TotalTokenCount}");

            var reducedChatHistoryMessage = await chatHistoryReducer.ReduceAsync(chatHistory);
            if (reducedChatHistoryMessage is not null)
                chatHistory = new(reducedChatHistoryMessage);

        }
    }
}