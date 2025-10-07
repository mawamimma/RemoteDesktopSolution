using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSignalR();

var app = builder.Build();
app.UseHttpsRedirection();
app.MapGet("/", () => "RemoteDesktop Server - SignalR Hub");
app.MapHub<RemoteHub>("/remoteHub");

app.Run();

public class RemoteHub : Microsoft.AspNetCore.SignalR.Hub
{
    public async System.Threading.Tasks.Task RegisterHost(string sessionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, sessionId);
        await Clients.Group(sessionId).SendAsync("HostReady");
    }

    public async System.Threading.Tasks.Task JoinSession(string sessionId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, sessionId);
        await Clients.GroupExcept(sessionId, Context.ConnectionId).SendAsync("ControllerJoined", Context.ConnectionId);
    }

    public async System.Threading.Tasks.Task SendFrame(string sessionId, byte[] jpegFrame)
    {
        await Clients.Group(sessionId).SendAsync("ReceiveFrame", jpegFrame);
    }

    public async System.Threading.Tasks.Task SendInput(string sessionId, InputEventDto input)
    {
        await Clients.Group(sessionId).SendAsync("ReceiveInput", input);
    }
}

public record InputEventDto(string Type, int X, int Y, int Button, string? Keys);
