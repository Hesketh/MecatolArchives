using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

public sealed class PublicObjectiveClient : EntityClient<PublicObjective, PublicObjective, Post.PublicObjective>
{
    public PublicObjectiveClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider,
        "public-objectives")
    {
    }
}
