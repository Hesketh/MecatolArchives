using Hesketh.MecatolArchives.API.Client.Auth;
using Hesketh.MecatolArchives.API.Client.Extensions;
using Hesketh.MecatolArchives.API.Data;

namespace Hesketh.MecatolArchives.API.Client.Clients
{
    public sealed class PlayClient : EntityClient<Play, Put.Play, Post.Play>
    {
        private const string Endpoint = "plays";
        
        public PlayClient(HttpClient client, IAuthHeaderProvider authHeaderProvider) : base(client, authHeaderProvider, Endpoint)
        {
        }
        
        public async Task<ICollection<Play>> GetAsync(PlayFilter filter)
        {
            return await GetAsync<ICollection<Play>>($"{Endpoint}?{filter.ToQuery()}");
        }
        
        public async Task<ICollection<Play>> GetPersonsPlaysAsync(Guid personIdentifier)
        {
            return await GetAsync<ICollection<Play>>($"{Endpoint}/person={personIdentifier}");
        }
        
        public async Task<ICollection<Play>> GetFactionsPlaysAsync(Guid factionIdentifier)
        {
            return await GetAsync<ICollection<Play>>($"{Endpoint}/faction={factionIdentifier}");
        }

        /// <summary>
        /// Records who won a game that is in progress
        /// </summary>
        public Task FinishAsync(Guid identifier, IEnumerable<Guid> winners)
        {
            return PostAsync($"{Endpoint}/{identifier}/finish", new Post.FinishPlay { WinnerIdentifiers = winners.ToList() });
        }

        /// <summary>
        /// Stops a game that is in progress without a result
        /// </summary>
        public Task AbandonAsync(Guid identifier)
        {
            return PostAsync($"{Endpoint}/{identifier}/abandon", new { });
        }

        /// <summary>
        /// Carries on with a game that was finished or abandoned by mistake
        /// </summary>
        public Task ReopenAsync(Guid identifier)
        {
            return PostAsync($"{Endpoint}/{identifier}/reopen", new { });
        }
    }
}
