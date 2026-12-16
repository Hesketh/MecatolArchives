using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

public sealed class HouseRuleClient : EntityClient<HouseRule, HouseRule, Post.HouseRule>
{
    public HouseRuleClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider,
        "house-rules")
    {
    }
}