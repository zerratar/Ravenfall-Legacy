using System.Threading.Tasks;
using RavenNest.Models;

namespace RavenNest.SDK.Endpoints
{
    /// <summary>
    /// Patreon on the server (api/patreon): the thank-you list of everyone who supports or has supported Ravenfall, by
    /// the Twitch name of their Ravenfall account, for the tavern's board and the Founders' Wall (<see cref="PatronThanks"/>).
    /// </summary>
    public class PatreonApi
    {
        private readonly IApiRequestBuilderProvider request;

        public PatreonApi(IApiRequestBuilderProvider request)
        {
            this.request = request;
        }

        /// <summary>The thank-you list, highest tier first; never amounts, never Patreon names.</summary>
        public Task<PatreonThanks[]> ThanksAsync()
        {
            return request.Create().Identifier("thanks").Build().SendAsync<PatreonThanks[]>(ApiRequestTarget.Patreon, ApiRequestType.Get);
        }
    }
}
