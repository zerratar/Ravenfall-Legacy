# The pet home

Built 2026-12-26 for the version after 0.9.8.6. From a Discord suggestion: a full stable meant releasing a pet for
good, and nobody likes doing that.

## What it does

- **`!pets home (name)`** sends a pet to the pet home. It keeps its name, level, stage and skills, and takes no place
  in the stable. If it was out, it goes home from there.
- **`!pets fetch (name)`** (also `bring`, `back`) brings it back to the stable. `!pets use (name)` does both at once.
- **`!pets home`** lists who lives there. `!pets release (name)` works on them too.
- **20 places** (`BattlePets.HomePlaces`), the same for everyone, no cost.
- Eggs cannot live there: an egg only warms in the stable.
- An outfit keeps a pet that is at home, and starts sending it out again once it is fetched.
- A pet woken from an item keeps its item. `!pets wake` on that item brings the pet back out.

## How

- `Pet.AtHome` on the server. A pet at home is left out of every stable list, so a game older than this feature
  simply does not see it, and nothing breaks if a streamer has not updated.
- `BattlePetManager.Home` (command `pets.home`) moves a pet either way. The answer carries the home's list, and the
  game keeps it in `PlayerBattlePets.Home`.
- The website shows a Pet home section under the stable once the released version knows the command
  (`BattlePetManager.HomeOpen`).

## Later ideas

- **A home you can see**: a small house in the village with a few of the players' pets sleeping outside. It needs the
  build mode and a limit for big streams.
- **A home that grows**: 20 places first, more after a quest or for materials (planks, stone), like the boats.
- **Naps**: a pet at home could be rested when it comes back (a short bonus). Only if it does not turn into a chore of
  swapping pets.
