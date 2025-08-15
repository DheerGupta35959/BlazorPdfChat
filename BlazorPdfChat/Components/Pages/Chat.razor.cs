using BlazorPdfChat.Services;
using Microsoft.AspNetCore.Components;

namespace BlazorPdfChat.Components.Pages
{
    public partial class Chat : ComponentBase
    {
        [Inject] private RetrievalService Retriever { get; set; } = default!;
        private string question = string.Empty;
        private string answer = string.Empty;
        private bool asking = false;
        private CancellationTokenSource? cts;

        private async Task Ask()
        {
            if (string.IsNullOrWhiteSpace(question)) return;
            asking = true; answer = string.Empty; StateHasChanged();
            cts?.Cancel();
            cts = new CancellationTokenSource();
            try
            {
                await foreach (var token in Retriever.AskAsync(question, 6, cts.Token))
                {
                    answer += token;
                    await InvokeAsync(StateHasChanged);
                }
            }
            finally { asking = false; await InvokeAsync(StateHasChanged); }
        }
    }
}
