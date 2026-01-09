using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;

namespace GFits.StylistAgent.Web;

/// <summary>
/// SignalR hub used to broadcast styling agent tick results to connected clients.
/// </summary>
public sealed class StylingHub : Hub
{
    // No additional logic; messages are sent from the background worker.
}


