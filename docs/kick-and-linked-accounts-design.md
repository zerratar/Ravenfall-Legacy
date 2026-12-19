# Kick, linked accounts, active characters and deleting characters (design draft, 2026-12-19)

Players have asked to play on Kick for a long time. Kick is not just another sign-in button: a person who already plays on
Twitch must be able to keep playing the same characters from Kick, and a streamer may stream on Twitch and Kick at the same
time from one game. This doc is the plan for that. Sections 1-4 and the hosted bot's Kick chat (5) are built (2026-12-19); 6-7 are not started.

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

Answers to the first open questions (2026-12-19):

- Name tag: the platform's name with a Twitch or Kick mark.
- A patron whose tier drops: the characters over the new limit are just made inactive (stored). They can swap which ones are
  active like anyone else, so nothing is lost.
- Swap cooldown: 5 minutes the first week after launch, 1 hour after that. Can be changed later on feedback.
- Two clans: hard to get (each account would need its own Patreon to own a clan), so not worth much design. Two villages: the
  player picks which to keep; the other village's resources and exp are lost, or merging would boost the main village.
- Deleted characters: 7 days to restore.
- Discord as a place to play: yes, later, not a priority. An early version worked on the Ravenfall server only (the bot was
  not verified, so it made a channel per streamer). Unsolved: most streamers would stream the game on Discord and chat there.

Still open: where Kick's chat events arrive (section 5), and the rest at the end of the doc.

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

**Built 2026-12-19 (RavenNest 526a257e), deployed 2026-12-19.** As built:
- The page is **Connected accounts** (`/connections`) in the dashboard's Account menu: Twitch, Kick and Discord rows with
  Connect and Disconnect (two steps, with a warning). Discord shows "Playing from Discord comes later" and cannot be connected.
- Kick sign-in only signs in a Kick login that is already connected. An unknown one makes no account and says: sign in with
  Twitch, then connect Kick under Connected accounts.
- The account name follows its first login (Twitch if it has one); a rename on another platform only updates that login.
- Accounts made from Kick used to get a fake Twitch login with the Kick id (the old `User.UserId` field and a startup
  migration). Fixed at the source, and the server removes those at start (2 on the dev copy).
- Not built: the "Play on Kick too?" dashboard note.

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

**Built 2026-12-19 (526a257e), deployed 2026-12-19.** Differences from the plan below:
- Nothing is deleted. What is not taken stays on the old account, which keeps no logins: the village not chosen, logins of
  a platform you already have, settings. Both accounts get a `merged_into` / `merged_from` property and one log line.
- Refused while either account has a running game session (instead of taking characters out), and when both own a clan
  (rare; "check again" after one is handed over).
- Achievements and unlocks (streamer unlocks, boat looks): both sets are kept.
- Each part runs on its own, so one that fails is logged and the rest (logins last) still happen.
- A numeric alias on a merged character is cleared, so `!join 2` keeps meaning slot 2.

Done once, by server code, written to a merge log (both account ids, what moved where) so a mistake can be traced and put
right. The account you are signed in with is the one that stays.

| What | Rule |
| --- | --- |
| Characters | All move over. 3 are active (the ones you pick, section 3); the rest are stored. |
| Stash | Moves over. |
| Coins | Added up. |
| Loyalty (per streamer) | Added up per streamer. Loyalty points stay one pot. |
| Patreon | The higher tier stays (`MergeUserPatreonData` already does this). |
| Clan owned | Rare (each account would need its own Patreon). If it happens: you pick which stays yours; the other passes to its best ranked member, or is closed if it has none. |
| Village (streamers) | Own two: you pick which stays. The other village's resources and exp are lost, so a merge cannot boost the kept one. |
| Quests, achievements, titles | Kept on the characters they belong to. Account-level ones: the better of the two. |
| Logins and settings | The other account's logins move over. Its settings and tokens are dropped and come back on the next sign-in. |
| Running game sessions | Characters of the other account in a session are taken out of it first (like a kick), then merged. |

The merge is refused while the other account owns a running game session (a streamer live on it), so nothing changes under a
live game.

## 3. Active and stored characters

**Built 2026-12-19 (526a257e), deployed 2026-12-19.** As built: a `Stored` date on `Character` (column
added on start). Store / Make active on the character page with the reason when it cannot; swap cooldown 5 minutes until
2026-12-27, then 1 hour (`character_swap` user property), only on Make active. A plain `!join` whose usual character is stored
takes the first active one. Restoring a deleted character is never refused: with no free slot it comes back stored.

- An account has **active** characters (3, more for patrons) and **stored** ones (no limit).
- Only active characters can join a stream. `!join` with a stored character's alias answers "that character is stored, swap it
  in on the website".
- The website's character page shows both, with **Make active** / **Store**. Swapping has a cooldown: 5 minutes the first week after launch, 1
  hour after that (one setting, can change on feedback). A character in a running session cannot be stored until it leaves.
- New characters are created active. If the active slots are full, `!join` answers as today ("store or delete one on the
  website").
- Patron slots (decided 2026-12-19): Mithril and Rune 4 active, Dragon and Abraxas 5, Phantom 6. Kept modest on purpose:
  every active character can be in a different stream at the same time, so each slot is more training time, not only
  convenience. Phantom's 6 holds a full 3 + 3 merge. If a patron's tier drops, the characters over
  the new limit are made inactive (stored), the least recently played first. The player swaps which are active as usual.
- Data: an `Active` flag (or `Stored` date) on `Character`. `MaxCharacterCount` becomes "active slots", from the account's
  tier.

## 4. Deleting a character

**Built 2026-12-19 (RavenNest 0ef7dd4b), tested on the local server, deployed 2026-12-19.**

- From the character page: **Delete character** at the bottom. It lists what happens (stack count, market listings, its
  stream, its clan, Legendaries) and you confirm by typing the character's name.
- Everything it carries goes to the **stash**: inventory, equipped gear (gems stay in their sockets), and its marketplace
  listings (taken off the market first; if one cannot come back the delete stops). Coins are per account and not touched.
  **Legendaries stay with the character** and are lost when it is removed for good; the page warns about them in red.
- It is **held for 7 days** and can be restored from a "Deleted characters" box on the same page, if the account has a free
  slot. It comes back with its skills and levels; what it carried stays in the stash. The slot is free at once; a new
  character takes the lowest free slot, and a restored one gets its old slot back or the lowest free one.
- If it is in a running session it is taken out first (a PlayerRemove event to the game). It leaves its clan. Clans are owned
  by the account, not a character, so deleting never touches clan ownership.
- Hiscores, search by name and every list treat it as gone at once; it shows again if restored.
- Kept after deletion: its tower kill records and rush records (with its name), clan history lines.
- Server: a `Deleted` date on `Character` (column added on start); GameData's character lookups skip deleted ones; an hourly
  job (`DeletedCharacterWatcher`) removes ones past 7 days with their items, skills, quests and effects.

## 5. Kick chat in the bot

**Built and deployed 2026-12-19 (RavenNest 4d84215f + 730c8e51, RavenBot d8ad9da), not yet tried against real Kick chat.** As built:
- RavenNest: `POST /api/kick` (KickController) checks Kick's signature (key from `/public/v1/public-key`, fetched again
  once if a check fails), drops repeated message ids, and only passes on `chat.message.sent` for a streamer who has Kick chat
  on and a running game. The streamer's token is refreshed when under 10 minutes are left; a refused refresh turns Kick chat
  off. Subscriptions use the app token (client credentials) and are checked at every game start (cached 30 minutes).
- Connected accounts: under the Kick row, **Kick chat in your stream**: "Allow on Kick" (Kick connect again, now asking for
  `chat:write`), then Turn on / Turn off (user property `kick_chat`). Turning off removes the subscription.
- ROBot: the `kickchat` packet (same TCP link as user settings) goes to `KickCommandClient`, which runs the Twitch command
  handlers and posts answers as `type: bot`, replying to the player's message; game messages for Kick players and messages
  for everyone go to Kick too. One message a second per channel, a 429 waits 5 s and tries again, a 401/403 stops posting until
  the next message brings a fresh token. Game start also sends the token so game messages reach Kick before anyone typed.
- ROBot no longer joins a Twitch channel for a streamer with only a Kick login, and a player name only matches on the same
  platform.
- Tested locally: real public key and app token, signed fake webhooks through RavenNest into a stand-in bot listener (good,
  repeated, forged, other events, chat off), the page in the browser, and 7 ROBot unit tests with Kick's API faked.
- Kick app settings (checked 2026-12-19): webhooks on with `https://www.ravenfall.stream/api/kick` (the server takes
  `/api/kick/webhook` too), scopes user:read, chat:write and events:subscribe. Sign-in asks for exactly those.
- Kick chat is on by default once the streamer has given the chat permission (property `kick_chat` is only "0" when they
  turned it off), so nobody has to find the switch (owner 2026-12-19).
- Kick sign in with the same email as one account (RavenNest a2551e79, deployed 2026-12-19): never signed in by the email
  alone. The page names the account and offers Sign in with Twitch or with its password; that sign in, from the same
  browser within 15 minutes, connects Kick. The password way is for people who lost their Twitch login (a Twitch ban).
- Not built yet: the welcome line for new Kick viewers, the local bot, a platform mark in the game (section 6).

- **Hosted bot (ROBot)** gets a Kick chat client next to the Twitch one: gets chat messages (below), sends replies through the
  public API, with its own pacer.

### How Kick chat reaches the bot

On Twitch, ROBot opens the connection itself: it connects out to Twitch chat and messages come back down that connection.
Nothing has to reach ROBot from outside, and RavenNest never sees chat. ROBot only calls RavenNest (for example
`https://localhost:5001/api/robot/twitch-cheer`, they run on the same machine).

Kick's official API works the other way round: Kick sends each chat message as a webhook, an HTTPS POST from Kick's servers to
a URL we register for our Kick app. So something must answer on a public HTTPS address, all the time (Kick drops the
subscription after about a day of failures). Choices:

- **A. RavenNest takes the webhook and hands it to ROBot.** RavenNest is already public with a certificate. It checks Kick's
  signature and passes the message to ROBot on the same machine. That hand-off is new (today only ROBot calls RavenNest), so
  either ROBot listens on a local-only port that RavenNest posts to, or ROBot keeps a connection open to RavenNest that
  messages are pushed down. RavenNest only relays; the bot logic stays in ROBot.
- **B. ROBot gets its own public HTTPS endpoint.** A port opened on SERVER, a certificate for it, and ROBot running a small web
  server. More to set up and keep alive; no RavenNest change.
- **C. Kick's own website chat connection (unofficial).** Kick's web chat uses a websocket anyone can read public chat from,
  and most Kick bots use it. It works like Twitch: ROBot connects out, no endpoint. But it is not part of the official API
  and can change or break without warning, and sending still goes through the official API.

**Checked 2026-12-19: Kick has no official websocket.** The official docs deliver chat only by webhook (docs.kick.com,
events/introduction). A websocket is a feature request on their GitHub (KickEngineering/KickDevDocs issue 20, "Websocket-based
events"), labeled planned, "on our roadmap but no timelines", moved to Backlog in November 2025. The `ws.kick.com` endpoint
people use is the unofficial one (C).

What the official API says (docs.kick.com, events/event-types, events/subscribe-to-events, events/webhook-security, apis/chat):

- Receive: subscribe to `chat.message.sent` per channel (`POST /public/v1/events/subscriptions`, method webhook). One webhook
  URL per app, public HTTPS (localhost does not work). Each delivery is signed (RSA SHA-256 over message id, timestamp and body;
  key from `/public/v1/public-key`, may rotate, never hard-code). A message id header makes repeats safe to drop. Over a day of
  failures and Kick unsubscribes that event; we must subscribe again.
- **Limit: 1,000 `chat.message.sent` subscriptions for an unverified app** (10,000 per event type otherwise). One per streamer
  channel, so past 1,000 Kick streamers we need Kick to verify the app.
- Send: `POST /public/v1/chat` with `chat:write`, max 500 characters, type `user` or `bot`. A `bot` message always goes to the
  channel the token belongs to. So (as we read it) the streamer authorizes our app on their own Kick account (`chat:write`,
  `events:subscribe`) when they connect Kick on the website, and the bot replies into their chat with their token. Not one bot
  account that joins channels like on Twitch. No numbers for send rate limits, only a 429 answer: the pacer must back off on it.

**Decided (owner, 2026-12-19): A.** One webhook address for the whole app suits RavenNest (public, has a certificate, already keeps tokens). It
checks the signature, drops repeats and hands the message to ROBot on the same machine; the bot logic stays in ROBot.
Subscriptions are made when a streamer's game session starts and checked again then, so a lost subscription heals by itself.
If Kick ships a websocket later, ROBot can switch to it and RavenNest stops relaying.

The whole round trip: Kick posts the chat message to RavenNest, RavenNest hands it to ROBot, ROBot sends the command to the game
as it does for Twitch, the game answers ROBot, and **ROBot posts the reply straight to Kick** (`POST /public/v1/chat`, type
`bot`, `reply_to_message_id` set to the player's message so it shows as a reply, like the @name on Twitch). Replies go out
from ROBot directly, not through RavenNest; only incoming chat needs RavenNest, because only that needs a public address.
ROBot sends with the streamer's Kick token: RavenNest keeps it (the `UserAccess` row of the streamer's Kick login already has
access and refresh token fields), refreshes it before it runs out, and hands ROBot a fresh one with the session. If a send is
refused for the token (the streamer took the permission back), the bot stops posting there and the website asks the streamer
to connect Kick again. To confirm in a first test: what name a `bot` message shows in the chat (we expect the bot account
attached to our Kick app).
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

1. Connected accounts and linking (section 1), including the Kick sign-in fix. No Kick chat yet, so people can link first. **Built.**
2. Merging (2) together with active/stored characters (3), since a merge needs somewhere to put the 4th character. **Built.**
3. Deleting characters (4). Helps everyone today, can go before 2 and 3. **Built and deployed 2026-12-19.**
4. Kick chat in the hosted bot (5) and streamers connecting their Kick channel. **Built and deployed.**
5. Both chats in one game (6): routing, the platform mark.
6. Kick subs and tips (7). The local bot.

Each step needs a server deploy; 5 and 6 need a game version and a ROBot deploy.

## Open questions for the owner

1. (Decided 2026-12-19) Patron active slots: Mithril/Rune 4, Dragon/Abraxas 5, Phantom 6.
2. (Built 2026-12-19) Deleted characters leave the hiscores at once and come back if restored.
3. (Decided 2026-12-19) Kick chat goes with A: RavenNest takes the webhooks and hands them to ROBot. The 1,000 channel
   limit is far off (about 50 active game sessions on Twitch today), but apply for Kick app verification when we get the
   chance.
4. Discord as a place to play (later): how to handle streamers who stream on Discord and chat there.
