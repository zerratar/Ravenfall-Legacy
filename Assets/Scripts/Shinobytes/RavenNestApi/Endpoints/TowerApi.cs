using System;
using System.Threading.Tasks;
using RavenNest.Models;

namespace RavenNest.SDK.Endpoints
{
    /// <summary>
    /// The tower on the server (api/tower, docs/tower-design.md): the stream's part and its objectives, what happens
    /// on the part, boss attempts and clears. The server keeps the progress; the game reports what happens on the
    /// part. "floor" in the calls is the part's step: its number counted through every floor of the tower.
    /// </summary>
    public class TowerApi
    {
        private readonly IApiRequestBuilderProvider request;

        public TowerApi(IApiRequestBuilderProvider request)
        {
            this.request = request;
        }

        public Task<TowerState> GetAsync()
        {
            return request.Create().Build().SendAsync<TowerState>(ApiRequestTarget.Tower, ApiRequestType.Get);
        }

        /// <summary>The stream's best climbers, for the stone and the statue at the foot of the tower in the main world (WorldTower).</summary>
        public Task<WorldTowerClimber[]> ClimbersAsync()
        {
            return request.Create().Identifier("climbers").Build().SendAsync<WorldTowerClimber[]>(ApiRequestTarget.Tower, ApiRequestType.Get);
        }

        /// <summary>
        /// What happened on the part since the last report, in the objectives' text form: kills per kill objective, every
        /// kill and hidden things found ("defeat-hall-goblin:3;kills:5;find-boots:1").
        /// </summary>
        public Task<TowerState> ProgressAsync(int floor, string counts)
        {
            return request.Create().Identifier(floor.ToString()).Method("progress").AddParameter(Uri.EscapeDataString(counts)).Build()
                .SendAsync<TowerState>(ApiRequestTarget.Tower, ApiRequestType.Post);
        }

        /// <summary>Kills per character and kind in the tower, for the characters' own quests (the towns' chains).</summary>
        public Task<bool> KillsAsync(TowerKillReport report)
        {
            return request.Create().Identifier("kills").Build()
                .SendAsync<bool, TowerKillReport>(ApiRequestTarget.Tower, ApiRequestType.Post, report);
        }

        /// <summary>
        ///     Development only (a local server): the stream's climb put on a step, to test a floor without climbing
        ///     to it. Any other server answers nothing and changes nothing.
        /// </summary>
        public Task<TowerState> DevStepAsync(int step)
        {
            return request.Create().Identifier(step.ToString()).Method("dev-step").Build()
                .SendAsync<TowerState>(ApiRequestTarget.Tower, ApiRequestType.Post);
        }

        public Task<TowerState> BossStartedAsync(int floor)
        {
            return request.Create().Identifier(floor.ToString()).Method("boss").Build()
                .SendAsync<TowerState>(ApiRequestTarget.Tower, ApiRequestType.Post);
        }

        /// <summary>The fastest kills of the bosses the stream has beaten (step 0), or of one boss: the stream's own and the world's.</summary>
        public Task<TowerRecord[]> RecordsAsync(int floor = 0)
        {
            var builder = request.Create().Identifier("records");
            if (floor > 0) builder = builder.Method(floor.ToString());
            return builder.Build().SendAsync<TowerRecord[]>(ApiRequestTarget.Tower, ApiRequestType.Get);
        }

        /// <summary>A Tower Boss Scroll read by a character on a beaten boss's part: the boss is back at once.</summary>
        public Task<TowerScrollResult> ScrollAsync(int floor, Guid characterId)
        {
            return request.Create().Identifier(floor.ToString()).Method("scroll").AddParameter(characterId.ToString()).Build()
                .SendAsync<TowerScrollResult>(ApiRequestTarget.Tower, ApiRequestType.Post);
        }

        /// <summary>The session's characters with !auto tower on.</summary>
        public Task<Guid[]> AutoJoinersAsync()
        {
            return request.Create().Identifier("auto").Build().SendAsync<Guid[]>(ApiRequestTarget.Tower, ApiRequestType.Get);
        }

        /// <summary>!auto tower on or off for a character, kept with it on the server.</summary>
        public Task<bool> SetAutoJoinAsync(Guid characterId, bool on)
        {
            return request.Create().Identifier("auto").Method(characterId.ToString()).AddParameter(on ? "true" : "false").Build()
                .SendAsync<bool>(ApiRequestTarget.Tower, ApiRequestType.Post);
        }

        /// <summary>The session's characters with a !tower skill, and the skill of each (Skill as a number). Null from a server before 0.9.8.3.</summary>
        public Task<System.Collections.Generic.Dictionary<Guid, int>> CombatStylesAsync()
        {
            return request.Create().Identifier("skill").Build().SendAsync<System.Collections.Generic.Dictionary<Guid, int>>(ApiRequestTarget.Tower, ApiRequestType.Get);
        }

        /// <summary>!tower skill for a character, kept with it on the server; -1 clears it.</summary>
        public Task<bool> SetCombatStyleAsync(Guid characterId, int skill)
        {
            return request.Create().Identifier("skill").Method(characterId.ToString()).AddParameter(skill.ToString()).Build()
                .SendAsync<bool>(ApiRequestTarget.Tower, ApiRequestType.Post);
        }

        /// <summary>The part's guardian fell: who took part, whose blows landed last and how strong the group was.</summary>
        /// <summary>
        ///     A gate was cleared (dungeons from v0.9.8): its rank (E = 0 to S = 5), the part whose guardian guarded it,
        ///     red, the extra chest rolls its goal earned, and everyone who went in. What they found.
        /// </summary>
        public Task<EventItemReward[]> GateClearedAsync(int rank, int step, bool red, int extra, Guid[] ids)
        {
            return request.Create().Identifier("gate").Method(rank.ToString())
                .AddParameter(step.ToString()).AddParameter(red ? "true" : "false").AddParameter(extra.ToString())
                .AddParameter("values", ids)
                .Build()
                .SendAsync<EventItemReward[]>(ApiRequestTarget.Tower, ApiRequestType.Post);
        }

        /// <summary>
        ///     A break was won: paid as a cleared gate of its rank, but it counts as a won raid for quests and
        ///     achievements, not as a cleared dungeon ("Win a break" never moved, 2026-12-03). The server needs the
        ///     v0.9.8.2a deploy for this route.
        /// </summary>
        public Task<EventItemReward[]> BreakWonAsync(int rank, int step, bool red, Guid[] ids)
        {
            return request.Create().Identifier("break").Method(rank.ToString())
                .AddParameter(step.ToString()).AddParameter(red ? "true" : "false")
                .AddParameter("values", ids)
                .Build()
                .SendAsync<EventItemReward[]>(ApiRequestTarget.Tower, ApiRequestType.Post);
        }

        public Task<TowerClearResult> ClearedAsync(int floor, TowerClearReport report)
        {
            return request.Create().Identifier(floor.ToString()).Method("cleared").Build()
                .SendAsync<TowerClearResult, TowerClearReport>(ApiRequestTarget.Tower, ApiRequestType.Post, report);
        }
    }
}
