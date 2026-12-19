# Kick, linked accounts, active characters and deleting characters (design draft, 2026-12-19)

Players have asked to play on Kick for a long time. Kick is not just another sign-in button: a person who already plays on
Twitch must be able to keep playing the same characters from Kick, and a streamer may stream on Twitch and Kick at the same
time from one game. This doc is the plan for that. Nothing here is built yet.

## Owner's calls so far (2026-12-19)

- A Ravenfall account is its own thing. Twitch, Kick and Discord are logins linked to it.
- Linking two accounts that both have characters merges them. Every character is kept: 3 are active, the rest are stored,
  shown on the website and can be swapped in at any time (a short cooldown is fine).
- Patrons get extra active slots, as a general perk for every patron. It is never tied to merging, and progress is never
  locked behind Patreon.
- A player can delete a character. Everything it carries goes to the stash. Long asked for, and merges will make it asked for
  more.
- An unknown Kick viewer plays right away. The bot tells them about linking, and a Kick name that matches a Twitch player only
  hints at it, never links. The website tells Twitch players too.
- One game must take Twitch and Kick chat at the same time. The platform shows on the name tag and/or in the player list, and
  bot messages about a Kick player go to Kick, a Twitch player's to Twitch.

Still open: see the end of the doc.

## Today

Most of the account side is already there. What is missing is the way to link, the merge, and Kick chat.

- **Accounts.** RavenNest `User` is the account. `UserAccess` rows are its logins (`userId`, `platform`, `platformId`,
  `platformUsername`, tokens). `GameData.GetUser(platformId, platform)` finds the account through a login, so an account can
  already have a Twitch, a Kick and a Discord row. Characters, the stash (`UserBankItem`), coins, Patreon and loyalty all hang
  off the account, not the login.
- **Kick sign-in on the server** works: `AuthService.KickLoginAsync`, the `/login/kick/{redirect}` route and the token
  exchange in `Login.razor`. Only the button was removed (2026-08-16). It calls
  `playerManager.CreatePlayerIfNotExists(kickId, "kick", ...)`, so signing in with Kick makes a brand new account and character
  every time. Linking has to change that.
- **Character cap.** `PlayerManager.MaxCharacterCount = 3`, checked when a character is created (`CreatePlayer`, and the
  "Maximum character count of 3 exceeded." reply on join).
- **Old merge code.** `GameData.MergeUser` (its caller `MergeAccounts()` is commented out) merged accounts with the same user
  name: characters, stash items and Patreon move to the account with the most stuff, the other's logins and properties are
  removed. Good starting point; it does not handle coins, loyalty, clans, villages, quests or achievements.
- **Deleting a character.** Admins can already (`PlayerManagement.razor` -> `PlayerManager.DeletePlayer` ->
  `GameData.RemoveCharacter`). `RemoveCharacter` sends the inventory to the stash first, then the cascade removes skills,
  statistics, skill records, clan membership and invites. It also removes the character's **marketplace listings**, and those
  items are lost: that has to send them to the stash too before players can use it.
- **The game** already carries the platform per message: the `User` packet has `Platform` and `PlatformId` next to
  `Username`, `DisplayName` and the broadcaster/mod/sub/vip flags. Player-side code mostly does not care which platform it is.
- **The bots.** `UserSettings` has `kick_id` / `kick_name` and `UserProvider` resolves a `kick` platform id, but there is no Kick
  chat client. ROBot (hosted) and the local RavenBot only talk to Twitch (TwitchLib), with `ChatPacer` keeping under Twitch's
  limits.
- **Kick's API.** Kick has an official public API (`api.kick.com/public/v1`) with OAuth apps. Sending chat needs a token with
  the `chat:write` scope. Chat comes in as webhook events (`chat.message.sent`), signed with Kick's RSA key
  (`GET /public/v1/public-key`), and Kick drops an app's subscription after about a day of failed deliveries. Third-party
  clients also use an internal v2 API; we should not build on that. To confirm against the official docs
  (github.com/KickEngineering/KickDevDocs) before building: event names, scopes, rate limits, how subs and tips arrive, and
  whether a bot account or the streamer's own token sends the messages.

## 1. Linking logins (website)

A **Connected accounts** section on the account page: Twitch, Kick, Discord (and Patreon, which already has its own page).

- **Connect** runs that platform's OAuth while you are signed in. If the login has no account yet, a `UserAccess` row is added
  to yours. Done.
- If the login already belongs to **another account**, you are shown what that account has (characters with levels, coins,
  stash size, clan, village) and asked to **merge** it into yours (section 2). Signing in with OAuth proves you own both.
- **Never link by name.** The same name on Twitch and Kick can be two different people.
- **Disconnect** removes a login, never the last one. It does not split a merged account: the characters stay. Signing in later
  with a disconnected Kick login makes a new account, like any new person.
- **Signing in with Kick** comes back once this works. If you are already signed in, Kick sign-in links instead of creating a
  new account (the `CreatePlayerIfNotExists` call in `KickLoginAsync` goes).
- A dashboard note for players with only Twitch: "Play on Kick too? Connect Kick here", so most people link before they ever
  type `!join` on Kick.

## 2. Merging two accounts

Done once, by server code, written to a merge log (both account ids, what moved where) so a mistake can be traced and put
right. The account you are signed in with is the one that stays.

| What | Rule |
| --- | --- |
| Characters | All move over. 3 are active (the ones you pick, section 3); the rest are stored. |
| Stash | Moves over. |
| Coins | Added up. |
| Loyalty (per streamer) | Added up per streamer. Loyalty points stay one pot. |
| Patreon | The higher tier stays (`MergeUserPatreonData` already does this). |
| Clan owned | Own two clans: you pick which stays yours. The other passes to its best ranked member, or is closed if it has none. |
| Village (streamers) | Own two: you pick which stays; the other is kept but not used, it can be swapped back later. |
| Quests, achievements, titles | Kept on the characters they belong to. Account-level ones: the better of the two. |
| Logins and settings | The other account's logins move over. Its settings and tokens are dropped and come back on the next sign-in. |
| Running game sessions | Characters of the other account in a session are taken out of it first (like a kick), then merged. |

The merge is refused while the other account owns a running game session (a streamer live on it), so nothing changes under a
live game.

## 3. Active and stored characters

- An account has **active** characters (3, more for patrons) and **stored** ones (no limit).
- Only active characters can join a stream. `!join` with a stored character's alias answers "that character is stored, swap it
  in on the website".
- The website's character page shows both, with **Make active** / **Store**. Swapping has a short cooldown (5 minutes?) and a
  character in a running session cannot be stored until it leaves.
- New characters are created active. If the active slots are full, `!join` answers as today ("store or delete one on the
  website").
- Patron slots: Mithril +1, Rune +2, Dragon and up +3 (to be decided). If a patron's tier drops, nothing is stored by force:
  the extra characters stay active until the player stores one, they just cannot make new ones past the new limit.
  (Or: the newest ones get stored. To decide.)
- Data: an `Active` flag (or `Stored` date) on `Character`. `MaxCharacterCount` becomes "active slots", from the account's
  tier.

## 4. Deleting a character

- From the character page: **Delete character**. You confirm by typing the character's name.
- Everything it carries goes to the **stash**: inventory, equipped gear, battle pets, gems in its gear, and its marketplace
  listings (taken off the market first). Coins are per account and not touched.
- It is **held for 7 days** and can be restored in that time (from the same page). After 7 days the server removes it for good.
  The slot is free at once.
- If it is in a running session it is taken out first. If it leads a clan, leadership passes to the next in rank, or you pick
  who, before you can delete it.
- Kept after deletion: its tower kill records and rush records (with its name), clan history lines. Its hiscores entries go.
- Server: a `Deleted` date on `Character`; every place that lists or loads characters skips deleted ones; a daily job removes
  ones past 7 days through `RemoveCharacter` (with the marketplace fix).

## 5. Kick chat in the bot

- **Hosted bot (ROBot)** gets a Kick chat client next to the Twitch one: receives `chat.message.sent` (webhook), sends replies
  through the public API, with its own pacer. Webhooks need a public HTTPS endpoint: RavenNest can receive them and pass them to
  ROBot over the connection they already have, or ROBot gets its own endpoint (to decide).
- A **streamer connects their Kick channel** on the website (Connected accounts, plus "Use Kick chat for my stream"). When their
  game starts, the bot subscribes to their Kick chat as it joins their Twitch chat.
- Moderators, VIPs, subscribers and the broadcaster come from Kick's own roles into the same flags the game already uses.
- The **local bot** (RavenBot) gets the same later. The hosted bot first.
- An **unknown Kick viewer** typing `!join` gets an account and character like any new player, plus one line (once per account):
  "Welcome! Already play on Twitch? Link your accounts at ravenfall.stream/link to keep your characters." If their Kick name
  matches a Twitch player's name the line says "Do you play on Twitch too?". It never names the account or links anything.

## 6. Twitch and Kick in one game

- One game session, both chats. Every command is tagged with the chat it came from (the `User` packet's `Platform`).
- **Where messages go:**
  - A reply to a command goes to the chat the command came from.
  - Messages about one player (level up, drop, "you joined the raid") go to the chat that player last typed in.
  - Messages for everyone (a raid started, a boss rush ended, a gate opened) go to both chats.
- A linked player in both chats is **one character** in the game. Commands from either chat control it; its messages follow
  the chat it last used.
- **Name tag:** the name from the platform they play from, with a small Twitch or Kick mark. The player list (and the
  `!players`-style lists) shows the same mark. Hidden in potato mode if it costs anything.
- The game needs: the platform kept per player (last chat used), message routing by platform in `RavenBot.cs`, the mark on the
  tag and list. Both chats count for `AutoWaitsForChat` and other "somebody typed" checks.

## 7. Kick subs and tips

Later. Kick subs and gifted subs, and Kick's tips, into the same loyalty points as Twitch bits and subs (one pot, the streamer
does not print points). Which events Kick sends for these is to be checked against their docs.

## Order

1. Connected accounts and linking (section 1), including the Kick sign-in fix. No Kick chat yet, so people can link first.
2. Merging (2) together with active/stored characters (3), since a merge needs somewhere to put the 4th character.
3. Deleting characters (4). Helps everyone today, can go before 2 and 3.
4. Kick chat in the hosted bot (5) and streamers connecting their Kick channel.
5. Both chats in one game (6): routing, the platform mark.
6. Kick subs and tips (7). The local bot.

Each step needs a server deploy; 5 and 6 need a game version and a ROBot deploy.

## Open questions for the owner

1. Name tag name: the platform's name with a mark (proposed), or always the account's main name?
2. Patron active slots: how many per tier? And when a tier drops: keep extra characters active until stored (proposed), or
   store the newest?
3. Swap cooldown: 5 minutes? None?
4. Merging two clans or two villages one person owns: pick one (proposed), or refuse the merge until they sort it out?
5. Deleted characters: 7 days to restore (proposed)? Do their hiscores go at once or after the 7 days?
6. Kick webhooks: received by RavenNest and passed to ROBot (proposed, RavenNest is already public), or ROBot's own endpoint?
7. Does Discord get the same "play from here" later (the community bot as a chat), or is Discord a login only for now?
