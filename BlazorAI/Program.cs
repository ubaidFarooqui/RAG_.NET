using Anthropic;
using BlazorAI;
using BlazorAI.Components;
using BlazorAI.Data;
using BlazorAI.Services;
using BlazorAI.Services.Chatbots;
using BlazorAI.Services.RAG;
using ChatbotSimple.Services;
using CommunityToolkit.VectorData.InMemory;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using OpenAI.Embeddings;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);


// Register Cookie Authentication & require login everywhere by default
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = options.DefaultPolicy;
});

builder.Services.AddCascadingAuthenticationState();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlite("Data Source=mydb.db"));


builder.Services.AddScoped<IPersonService, PersonService>();

builder.Services.AddKeyedScoped<IChatbot, RealChatbot>("chat");
builder.Services.AddKeyedScoped<IChatbot, ChatbotRAG>("chat-rag");

builder.Services.AddSingleton<DocumentsFromMemoryService>();
builder.Services.AddSingleton<IRAGService, AzureSearchRAGService>();
builder.Services.AddSingleton<InMemoryVectorStore>();

builder.Services.AddTransient<IMarkdownRepository, MarkdownRepository>();

builder.Services.AddSingleton<IEmbeddingGenerator<string, Embedding<float>>>(sp =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var apiKey = configuration["OPENAI_API_KEY"]!;
    var embeddingModel = configuration["Embedding_Model"]!;

    var client = new EmbeddingClient(embeddingModel, apiKey);
    return client.AsIEmbeddingGenerator();
});

builder.Services.AddTransient<FakeGetEmailService>();
builder.Services.AddTransient<FakeSendEmailService>();
builder.Services.AddTransient<EvaluateWeatherConditions>();

builder.Services.AddTransient<IndexConfigurationAzureSearchService>();
builder.Services.AddTransient<IVectorStore, VectorStoreAzureSearch>();

builder.Services.AddTransient<IWeatherService, WeatherAPIService>();
builder.Services.AddHttpClient();

builder.Services.AddTransient<IChatClientFactory, ChatClientFactory>();

builder.Services.AddTransient<ChatOptions>(sp => new ChatOptions
{
    Tools = [.. Tools.GetTools(sp)],
    Temperature = 0.7f,
    MaxOutputTokens = 2000
});

var app = builder.Build();

// Simple HTML Login page (AllowAnonymous so anyone can see the login form) 

app.MapGet("/login", (HttpContext context) =>
{
    var hasError = context.Request.Query.ContainsKey("error");
    var errorHtml = hasError
        ? "<p style='color:#dc2626;margin-bottom:12px;'>Invalid username or password.</p>"
        : "";

    var html = $$"""
        <!DOCTYPE html>
        <html>
        <head>
            <meta charset="utf-8" />
            <title>Login - BlazorAI</title>
            <meta name="viewport" content="width=device-width, initial-scale=1" />
        </head>
        <body style="font-family:system-ui,sans-serif;display:flex;justify-content:center;align-items:center;height:100vh;margin:0;background:#f3f4f6;">
            <form method="post" action="/login" style="background:#fff;padding:32px;border-radius:10px;box-shadow:0 4px 16px rgba(0,0,0,.08);width:320px;">
                <h2 style="margin-top:0;margin-bottom:16px;">Sign In</h2>
                {{errorHtml}}
                <label style="display:block;font-size:14px;margin-bottom:4px;">Username</label>
                <input name="username" type="text" required style="width:100%;padding:8px;margin-bottom:12px;border:1px solid #d1d5db;border-radius:6px;box-sizing:border-box;" />
                <label style="display:block;font-size:14px;margin-bottom:4px;">Password</label>
                <input name="password" type="password" required style="width:100%;padding:8px;margin-bottom:20px;border:1px solid #d1d5db;border-radius:6px;box-sizing:border-box;" />
                <button type="submit" style="width:100%;padding:10px;background:#2563eb;color:#fff;border:none;border-radius:6px;font-weight:600;cursor:pointer;">Login</button>
            </form>
        </body>
        </html>
        """;
    return Results.Content(html, "text/html");
}).AllowAnonymous();

// 3. Handle Login POST using Render environment variables
app.MapPost("/login", async (HttpContext context, IConfiguration config) =>
{
    var form = await context.Request.ReadFormAsync();
    var username = form["username"].ToString();
    var password = form["password"].ToString();

    var expectedUser = config["ADMIN_USERNAME"] ?? "admin";
    var expectedPass = config["ADMIN_PASSWORD"];

    if (string.IsNullOrEmpty(expectedPass) || username != expectedUser || password != expectedPass)
    {
        return Results.Redirect("/login?error=1");
    }

    var claims = new List<Claim> { new(ClaimTypes.Name, username) };
    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
    await context.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(identity));

    return Results.Redirect("/");
}).AllowAnonymous().DisableAntiforgery();

// 4. Logout endpoint
app.MapGet("/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/login");
});


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
