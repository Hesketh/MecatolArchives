using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

public sealed class GalacticEventClient : EntityClient<GalacticEvent, GalacticEvent, Post.GalacticEvent>
{
    public GalacticEventClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider,
        "galactic-events")
    {
    }
}
