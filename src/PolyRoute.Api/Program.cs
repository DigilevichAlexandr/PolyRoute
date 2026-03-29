using Microsoft.EntityFrameworkCore;
using PolyRoute.Api.Background;
using PolyRoute.Api.Options;
using PolyRoute.Application.Abstractions;
using PolyRoute.Application.Models;
using PolyRoute.Domain.Enums;
using PolyRoute.Domain.Entities;
using PolyRoute.Infrastructure;
using PolyRoute.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var dataDir = Path.Combine(builder.Environment.ContentRootPath, "Data");
Directory.CreateDirectory(dataDir);

builder.Services.Configure<WorkerOptions>(builder.Configuration.GetSection(WorkerOptions.SectionName));
builder.Services.AddPolyRouteInfrastructure(builder.Configuration);
builder.Services.AddHostedService<MessageProcessingBackgroundService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapGet("/health", () => Results.Ok(new { status = "ok", utc = DateTime.UtcNow }))
    .WithName("Health");

app.MapPost("/api/chat/messages", async (EnqueueChatRequest body, IIncomingMessageIngestService ingest, CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(body.Text))
        return Results.BadRequest(new { error = "Текст сообщения обязателен." });

    var id = await ingest.EnqueueAsync(new EnqueueMessageRequest
    {
        Channel = MessageChannel.WebChat,
        ExternalId = body.CorrelationId,
        SenderId = string.IsNullOrWhiteSpace(body.SenderId) ? "web-anonymous" : body.SenderId!,
        SenderName = body.SenderName,
        Text = body.Text.Trim()
    }, ct);

    return Results.Accepted($"/api/chat/messages/{id}", new EnqueueChatResponse(id));
})
.WithName("EnqueueWebChatMessage");

app.MapGet("/api/chat/messages/{id:guid}", async (Guid id, IIncomingMessageRepository repo, CancellationToken ct) =>
{
    var msg = await repo.GetByIdAsync(id, ct);
    return msg is null ? Results.NotFound() : Results.Ok(MessageDetails.FromEntity(msg));
})
.WithName("GetMessageById");

await app.RunAsync();

internal sealed record EnqueueChatRequest(string? Text, string? SenderId, string? SenderName, string? CorrelationId);

internal sealed record EnqueueChatResponse(Guid Id);

internal sealed record MessageDetails(
    Guid Id,
    string Channel,
    string State,
    string? Category,
    string? Urgency,
    string? AssignedManager,
    int? BitrixLeadId,
    string? LastError,
    DateTime ReceivedAtUtc)
{
    public static MessageDetails FromEntity(IncomingMessage m) =>
        new(
            m.Id,
            m.Channel.ToString(),
            m.State.ToString(),
            m.Category,
            m.Urgency,
            m.AssignedManagerKey,
            m.BitrixLeadId,
            m.LastError,
            m.ReceivedAtUtc);
}
