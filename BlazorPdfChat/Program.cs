using BlazorPdfChat.Components;
using BlazorPdfChat.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Configure file upload limits
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 100 * 1024 * 1024; // 100MB limit
});

// Add services with error handling
try
{
    builder.Services.AddSingleton<OllamaClient>();
    builder.Services.AddSingleton<TextChunker>();
    builder.Services.AddSingleton<PdfService>();
    builder.Services.AddSingleton<VectorStoreService>();
    builder.Services.AddSingleton<RetrievalService>();
}
catch (Exception ex)
{
    Console.WriteLine($"Warning: Some services failed to initialize: {ex.Message}");
    // Continue with basic services
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
