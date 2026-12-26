using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

public sealed class SecretObjectiveClient : EntityClient<SecretObjective, SecretObjective, Post.SecretObjective>
{
    public SecretObjectiveClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider,
        "secret-objectives")
    {
    }
}
