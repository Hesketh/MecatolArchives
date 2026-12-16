using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients;

public sealed class DraftPlanClient : EntityClient<DraftPlan, DraftPlan, Post.DraftPlan>
{
    public DraftPlanClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider,
        "draft-plans")
    {
    }
}