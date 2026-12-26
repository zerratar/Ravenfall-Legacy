using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using RavenNest.Combat;
using RavenNest.Models;

/// <summary>
///     Battle pets from chat (docs/battle-pets-design.md). !pet stays the cosmetic pet; the bot sends "pet_command" for
///     !pets with the action first: !pets (the pet that is out), !pets stable, !pets use (name or number), !pets away,
///     !pets rename (name), !pets skills, !pets slot 2 howl, !pets evolve, !pets wake (a pet item you have; the one you
///     wear when left out), !pets hatch (egg), !pets home (who lives in the pet home), !pets home (name), !pets fetch
///     (name), !pets release (name) confirm, !pets about (kind). The server keeps the
///     stable; the answer brings it back and the pet in the world follows.
/// </summary>
public class PetCommand : ChatBotCommandHandler<string>
{
    public PetCommand(GameManager game, RavenBotConnection server, PlayerManager playerManager)
        : base(game, server, playerManager)
    {
    }

    public override async void Handle(string data, GameMessage gm, GameClient client)
    {
        var player = PlayerManager.GetPlayer(gm.Sender);
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        var text = (data ?? "").Trim();
        var space = text.IndexOf(' ');
        var action = (space < 0 ? text : text.Substring(0, space)).ToLowerInvariant();
        var rest = space < 0 ? "" : text.Substring(space + 1).Trim();
        var pets = player.BattlePets;

        try
        {
            switch (action)
            {
                case "":
                case "info":
                    Info(player, gm, client);
                    return;
                case "stable":
                case "list":
                case "all":
                    // the places come from the server (Taming and the clan's Rookery): asked once, then known
                    if (pets.ServerStableSize == 0 && pets.Stable.Count > 0) pets.Apply(await Game.RavenNest.Players.PetListAsync(player.Id));
                    Stable(player, gm, client);
                    return;
                case "use":
                case "out":
                case "send":
                case "summon":
                    await Use(player, rest, gm, client);
                    return;
                case "away":
                case "rest":
                case "dismiss":
                case "stop":
                    await Result(player, gm, client, await Game.RavenNest.Players.PetUseAsync(player.Id, Guid.Empty), r => client.SendReply(gm, Localization.MSG_PET_AWAY));
                    return;
                case "rename":
                case "name":
                    await Rename(player, rest, gm, client);
                    return;
                case "skills":
                case "skill":
                    Skills(player, gm, client);
                    return;
                case "slot":
                    await Slot(player, rest, gm, client);
                    return;
                case "evolve":
                    await Evolve(player, gm, client);
                    return;
                case "starter":
                case "start":
                    await Starter(player, rest, gm, client);
                    return;
                case "wake":
                case "awaken":
                    await Wake(player, rest, gm, client);
                    return;
                case "home":
                case "store":
                case "storage":
                    await Home(player, rest, gm, client);
                    return;
                case "fetch":
                case "bring":
                case "back":
                    await Fetch(player, rest, gm, client);
                    return;
                case "release":
                case "free":
                    await Release(player, rest, gm, client);
                    return;
                case "hatch":
                case "egg":
                case "eggs":
                    await Hatch(player, rest, gm, client);
                    return;
                case "about":
                case "kind":
                case "species":
                    About(player, rest, gm, client);
                    return;
                default:
                    client.SendReply(gm, Localization.MSG_PET_USAGE);
                    return;
            }
        }
        catch (Exception exc)
        {
            Shinobytes.Debug.LogError("pet_command: " + exc);
            client.SendReply(gm, Localization.MSG_PET_ERROR);
        }
    }

    // ---------------------------------------------------------------- words

    public static string Strike(PetStrike s) => s == PetStrike.Bite ? "bites" : s == PetStrike.Pounce ? "pounces" : "fires bolts";
    public static string Element(Element e) => e == RavenNest.Combat.Element.Physical ? "no element" : e.ToString().ToLowerInvariant();
    public static string Role(PetRole r) => r.ToString().ToLowerInvariant();

    /// <summary>The role with an event pet's rarity before it: "Epic healer", "Legendary damage".</summary>
    public static string Role(PetSpecies s) => s == null ? "" : (s.IsRare ? BattlePets.RarityName(s.Rarity) + " " : "") + Role(s.Role);
    private static string Pct(double v) => (v * 100).ToString(v * 100 < 10 ? "0.#" : "0", CultureInfo.InvariantCulture) + "%";

    private static BattlePet Find(PlayerController player, string name) => Find(player.BattlePets.Stable, name);

    private static BattlePet Find(System.Collections.Generic.IReadOnlyList<BattlePet> stable, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        if (int.TryParse(name, out var n) && n >= 1 && n <= stable.Count) return stable[n - 1];
        return stable.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase))
            ?? stable.FirstOrDefault(p => p.Name != null && p.Name.StartsWith(name, StringComparison.OrdinalIgnoreCase))
            ?? stable.FirstOrDefault(p => string.Equals(BattlePets.GetSpecies(p.Species)?.NameAt(p.Stage), name, StringComparison.OrdinalIgnoreCase))
            // a word of its name ("floof" for Sir Floof), or of its kind's
            ?? stable.FirstOrDefault(p => p.Name != null && p.Name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
            ?? stable.FirstOrDefault(p => BattlePets.GetSpecies(p.Species)?.NameAt(p.Stage)?.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);
    }

    private static string List(PlayerController player) =>
        string.Join(", ", player.BattlePets.Stable.Select((p, i) => (i + 1) + ". " + p.Name + " (" + (PetEggs.IsUnhatched(p.Level)
            ? string.Format(Localization.MSG_PET_EGG_LEFT, player.BattlePets.MinutesLeft(p))
            : (BattlePets.GetSpecies(p.Species)?.NameAt(p.Stage) ?? p.Species) + ", " + string.Format(Localization.MSG_PET_LIST_LEVEL, p.Level) + (p.Active ? ", out" : "")) + ")"));

    // !pets use or !pets release with no name: which pets there are, not "You have no pet called ."
    private static bool Which(PlayerController player, string name, string action, GameMessage gm, GameClient client)
    {
        if (!string.IsNullOrWhiteSpace(name)) return false;
        if (player.BattlePets.Stable.Count == 0) client.SendReply(gm, Localization.MSG_PET_NONE);
        else client.SendReply(gm, Localization.MSG_PET_WHICH, action, List(player));
        return true;
    }

    /// <summary>What the next evolution needs, gems included.</summary>
    private static string NextEvolve(PlayerController player, BattlePet pet, PetSpecies species) =>
        pet.Stage >= BattlePets.MaxStage ? Localization.MSG_PET_NEXT_DONE
            : string.Format(Localization.MSG_PET_NEXT_EVOLVE_GEMS, species.NameAt(pet.Stage + 1), BattlePets.EvolveLevels[pet.Stage], BattlePets.EvolveSkillLevels[pet.Stage],
                PetEvolution.Describe(species, pet.Stage, player.BattlePets.RookeryLevel));

    private void Info(PlayerController player, GameMessage gm, GameClient client)
    {
        var pets = player.BattlePets;
        if (pets.Stable.Count == 0) { client.SendReply(gm, Localization.MSG_PET_NONE); return; }
        var pet = pets.Active;
        if (pet == null) { client.SendReply(gm, Localization.MSG_PET_NONE_OUT, List(player)); return; }
        var species = BattlePets.GetSpecies(pet.Species);
        if (species == null) { client.SendReply(gm, Localization.MSG_PET_ERROR); return; }
        var skills = string.Join(", ", (pet.Slots ?? "").Split(',').Select(BattlePets.GetSkill).Where(s => s != null).Select(s => s.Name));
        var taming = player.Stats.Taming.Level;
        var next = NextEvolve(player, pet, species);
        var c = pets.Controller;
        var max = c ? c.MaxHealth : species.Sheet(pet.Level, pet.Stage).MaxHealth;
        var health = c ? c.Health : max;
        client.SendReply(gm, Localization.MSG_PET_INFO, pet.Name, pet.Level, species.NameAt(pet.Stage), Role(species), Element(species.Element), Strike(species.Strike),
            health, max, skills.Length > 0 ? skills : "none yet", next);
    }

    private void Stable(PlayerController player, GameMessage gm, GameClient client)
    {
        var pets = player.BattlePets;
        if (pets.Stable.Count == 0)
        {
            if (pets.Home != null && pets.Home.Count > 0) client.SendReply(gm, Localization.MSG_PET_HOME, pets.Home.Count, BattlePets.HomePlaces, HomeList(pets.Home));
            else client.SendReply(gm, Localization.MSG_PET_NONE);
            return;
        }
        var size = pets.ServerStableSize > 0 ? pets.ServerStableSize : BattlePets.StableSize(player.Stats.Taming.Level);
        client.SendReply(gm, Localization.MSG_PET_STABLE, pets.Stable.Count, size, List(player));
    }

    private async Task Use(PlayerController player, string name, GameMessage gm, GameClient client)
    {
        if (Which(player, name, "use", gm, client)) return;
        // one from the pet home comes straight out when the stable has a place
        var pet = Find(player, name) ?? Find(await AtHome(player), name);
        if (pet == null) { client.SendReply(gm, Localization.MSG_PET_NOT_FOUND, name); return; }
        if (PetEggs.IsUnhatched(pet.Level)) { client.SendReply(gm, Localization.MSG_PET_NOT_HATCHED, pet.Name, player.BattlePets.MinutesLeft(pet)); return; }
        var result = await Game.RavenNest.Players.PetUseAsync(player.Id, pet.Id);
        await Result(player, gm, client, result, r => client.SendReply(gm, Localization.MSG_PET_OUT, r.Pet?.Name ?? pet.Name));
    }

    // ---------------------------------------------------------------- the pet home (docs/pet-home-design.md)

    /// <summary>Who lives in the pet home; the server is asked the first time.</summary>
    private async Task<System.Collections.Generic.IReadOnlyList<BattlePet>> AtHome(PlayerController player)
    {
        if (player.BattlePets.Home == null) player.BattlePets.Apply(await Game.RavenNest.Players.PetListAsync(player.Id));
        return player.BattlePets.Home ?? Array.Empty<BattlePet>();
    }

    private static string HomeList(System.Collections.Generic.IReadOnlyList<BattlePet> home) =>
        string.Join(", ", home.Select((p, i) => (i + 1) + ". " + p.Name + " (" + (BattlePets.GetSpecies(p.Species)?.NameAt(p.Stage) ?? p.Species) + ", " + string.Format(Localization.MSG_PET_LIST_LEVEL, p.Level) + ")"));

    /// <summary>!pets home: who lives there; with a name, that pet moves in.</summary>
    private async Task Home(PlayerController player, string name, GameMessage gm, GameClient client)
    {
        var home = await AtHome(player);
        if (string.IsNullOrWhiteSpace(name))
        {
            if (home.Count == 0) client.SendReply(gm, Localization.MSG_PET_HOME_EMPTY, BattlePets.HomePlaces);
            else client.SendReply(gm, Localization.MSG_PET_HOME, home.Count, BattlePets.HomePlaces, HomeList(home));
            return;
        }
        var pet = Find(player, name);
        if (pet == null)
        {
            var there = Find(home, name);
            if (there != null) client.SendReply(gm, Localization.MSG_PET_HOME_ALREADY, there.Name);
            else client.SendReply(gm, Localization.MSG_PET_NOT_FOUND, name);
            return;
        }
        if (PetEggs.IsUnhatched(pet.Level)) { client.SendReply(gm, Localization.MSG_PET_HOME_EGG, pet.Name); return; }
        var result = await Game.RavenNest.Players.PetHomeAsync(player.Id, pet.Id, true);
        await Result(player, gm, client, result, r => client.SendReply(gm, Localization.MSG_PET_HOME_SENT, pet.Name));
    }

    /// <summary>!pets fetch (name): back from the pet home into the stable.</summary>
    private async Task Fetch(PlayerController player, string name, GameMessage gm, GameClient client)
    {
        var home = await AtHome(player);
        if (home.Count == 0) { client.SendReply(gm, Localization.MSG_PET_HOME_EMPTY, BattlePets.HomePlaces); return; }
        if (string.IsNullOrWhiteSpace(name)) { client.SendReply(gm, Localization.MSG_PET_WHICH, "fetch", HomeList(home)); return; }
        var pet = Find(home, name);
        if (pet == null) { client.SendReply(gm, Localization.MSG_PET_NOT_FOUND, name); return; }
        var result = await Game.RavenNest.Players.PetHomeAsync(player.Id, pet.Id, false);
        await Result(player, gm, client, result, r => client.SendReply(gm, Localization.MSG_PET_FETCHED, pet.Name));
    }

    private async Task Rename(PlayerController player, string name, GameMessage gm, GameClient client)
    {
        var pet = player.BattlePets.Active;
        if (pet == null) { client.SendReply(gm, Localization.MSG_PET_NONE_OUT, List(player)); return; }
        var result = await Game.RavenNest.Players.PetRenameAsync(player.Id, pet.Id, name);
        await Result(player, gm, client, result, r => client.SendReply(gm, Localization.MSG_PET_RENAMED, r.Pet?.Name));
    }

    private void Skills(PlayerController player, GameMessage gm, GameClient client)
    {
        var pet = player.BattlePets.Active;
        if (pet == null) { client.SendReply(gm, Localization.MSG_PET_NONE_OUT, List(player)); return; }
        var species = BattlePets.GetSpecies(pet.Species);
        var count = BattlePets.SkillSlots(player.Stats.Taming.Level, pet.Stage) + (player.SkillBuild?.ExtraPetSkillSlots ?? 0); // Trick Training
        var slots = (pet.Slots ?? "").Split(',');
        var shown = Enumerable.Range(0, count).Select(i => (i + 1) + ". " + (i < slots.Length ? BattlePets.GetSkill(slots[i])?.Name ?? "empty" : "empty"));
        var learned = species.SkillsAt(pet.Level, pet.Stage).Select(s => s.Name).ToList();
        // an evolution's skill comes with the evolution: "Rend (as Soul Reaper)", the rest at a level
        var later = species.Skills.Select(BattlePets.GetSkill).Where(s => s != null && (s.LearnLevel > pet.Level || s.Stage > pet.Stage))
            .Select(s => s.Name + " (" + (s.Stage > pet.Stage ? "as " + species.NameAt(s.Stage) : s.LearnLevel.ToString()) + ")").ToList();
        client.SendReply(gm, Localization.MSG_PET_SKILLS, pet.Name, string.Join(", ", shown), learned.Count > 0 ? string.Join(", ", learned) : "none", later.Count > 0 ? string.Join(", ", later) : "nothing");
    }

    private async Task Slot(PlayerController player, string rest, GameMessage gm, GameClient client)
    {
        var pet = player.BattlePets.Active;
        if (pet == null) { client.SendReply(gm, Localization.MSG_PET_NONE_OUT, List(player)); return; }
        var parts = rest.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0 || !int.TryParse(parts[0], out var slot)) { client.SendReply(gm, Localization.MSG_PET_USAGE); return; }
        var skill = parts.Length > 1 ? parts[1] : "";
        var result = await Game.RavenNest.Players.PetSlotAsync(player.Id, pet.Id, slot - 1, skill);
        if (result != null && result.Status == PetResultStatus.NoSuchSkill) { client.SendReply(gm, Localization.MSG_PET_NO_SKILL, pet.Name, skill); return; }
        await Result(player, gm, client, result, r => client.SendReply(gm, Localization.MSG_PET_SLOT, BattlePets.FindSkill(skill)?.Name ?? "Nothing", slot));
    }

    private async Task Evolve(PlayerController player, GameMessage gm, GameClient client)
    {
        var pet = player.BattlePets.Active;
        if (pet == null) { client.SendReply(gm, Localization.MSG_PET_NONE_OUT, List(player)); return; }
        var species = BattlePets.GetSpecies(pet.Species);
        var old = species?.NameAt(pet.Stage) ?? pet.Name;
        var result = await Game.RavenNest.Players.PetEvolveAsync(player.Id, pet.Id);
        await Result(player, gm, client, result, r =>
        {
            Game.RavenBot?.Announce(Localization.MSG_PET_EVOLVED, player.PlayerName, old, species?.NameAt(r.Pet?.Stage ?? 0) ?? r.Pet?.Name);
        });
    }

    private async Task Starter(PlayerController player, string name, GameMessage gm, GameClient client)
    {
        var species = BattlePets.FindStarter(name);
        if (species == null) { client.SendReply(gm, Localization.MSG_PET_STARTER_PICK); return; }
        if (player.BattlePets.Stable.Count > 0) { client.SendReply(gm, Localization.MSG_PET_STARTER_HAVE); return; }
        var result = await Game.RavenNest.Players.PetStarterAsync(player.Id, species.Id);
        if (result != null && result.Status == PetResultStatus.StableFull) { client.SendReply(gm, Localization.MSG_PET_STARTER_HAVE); return; }
        await Result(player, gm, client, result, r => client.SendReply(gm, Localization.MSG_PET_STARTER, species.NameAt(0), Role(species.Role)));
    }

    private async Task Wake(PlayerController player, string name, GameMessage gm, GameClient client)
    {
        GameInventoryItem item;
        if (string.IsNullOrWhiteSpace(name)) item = player.Inventory.GetEquipmentOfCategory(ItemCategory.Pet);
        else
        {
            var owned = player.Inventory.GetInventoryItemsOfType(ItemCategory.Pet, ItemType.Pet);
            var equipped = player.Inventory.GetEquipmentOfCategory(ItemCategory.Pet);
            var all = owned.ToList();
            if (equipped != null) all.Add(equipped);
            item = all.FirstOrDefault(x => string.Equals(x.Item?.Name, name, StringComparison.OrdinalIgnoreCase))
                ?? all.FirstOrDefault(x => x.Item?.Name != null && x.Item.Name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);
        }
        if (item?.Item == null)
        {
            if (string.IsNullOrWhiteSpace(name)) client.SendReply(gm, Localization.MSG_PET_WAKE_NOT_WORN);
            else client.SendReply(gm, Localization.MSG_PET_NO_ITEM, name);
            return;
        }
        var species = BattlePets.SpeciesForItem(item.Item.GenericPrefab) ?? BattlePets.SpeciesForItem(item.Item.Name);
        if (species == null) { client.SendReply(gm, Localization.MSG_PET_NOT_A_PET, item.Item.Name); return; }

        var result = await Game.RavenNest.Players.PetWakeAsync(player.Id, item.Item.Id);
        // the shared answer for a full stable is the taming one ("You could have tamed a , but...")
        if (result != null && result.Status == PetResultStatus.StableFull) { client.SendReply(gm, Localization.MSG_PET_FULL, result.Missing, player.BattlePets.NextPlaceText()); return; }
        // woken before and living in the pet home now: back out
        if (result != null && result.Status == PetResultStatus.AlreadyAwake && result.Pet != null && result.Pet.AtHome)
        {
            var name2 = result.Pet.Name;
            result = await Game.RavenNest.Players.PetUseAsync(player.Id, result.Pet.Id);
            await Result(player, gm, client, result, r => client.SendReply(gm, Localization.MSG_PET_OUT, name2));
            return;
        }
        if (result != null && result.Status == PetResultStatus.Ok && result.Pet != null && !result.Pet.Active)
        {
            // woken pets go straight out
            player.BattlePets.Apply(result);
            result = await Game.RavenNest.Players.PetUseAsync(player.Id, result.Pet.Id);
        }
        await Result(player, gm, client, result, r => client.SendReply(gm, Localization.MSG_PET_WOKEN, item.Item.Name, species.NameAt(0), Role(species), Strike(species.Strike)));
    }

    private async Task Release(PlayerController player, string rest, GameMessage gm, GameClient client)
    {
        var confirm = rest.EndsWith(" confirm", StringComparison.OrdinalIgnoreCase);
        var name = confirm ? rest.Substring(0, rest.Length - 8).Trim() : rest;
        if (Which(player, name, "release", gm, client)) return;
        var pet = Find(player, name) ?? Find(await AtHome(player), name);
        if (pet == null) { client.SendReply(gm, Localization.MSG_PET_NOT_FOUND, name); return; }
        var egg = PetEggs.IsUnhatched(pet.Level);
        if (!confirm && !egg) { client.SendReply(gm, Localization.MSG_PET_RELEASE_CONFIRM, pet.Name); return; }
        var result = await Game.RavenNest.Players.PetReleaseAsync(player.Id, pet.Id);
        await Result(player, gm, client, result, r => client.SendReply(gm, egg ? Localization.MSG_PET_RELEASE_EGG : Localization.MSG_PET_RELEASED, pet.Name));
    }

    /// <summary>!pets hatch (egg): one from the bag into the stable; alone, the eggs in the bag.</summary>
    private async Task Hatch(PlayerController player, string name, GameMessage gm, GameClient client)
    {
        var eggs = player.Inventory.GetAllItems()
            .Where(x => x?.Item != null && x.Amount > 0 && (x.InventoryItem == null || !x.InventoryItem.Equipped) && PetEggs.IsEgg(x.Item.Id))
            .ToList();
        if (eggs.Count == 0) { client.SendReply(gm, Localization.MSG_PET_NO_EGGS); return; }
        if (string.IsNullOrWhiteSpace(name))
        {
            client.SendReply(gm, Localization.MSG_PET_EGGS, string.Join(", ", eggs.Select(x => x.Amount > 1 ? x.Amount + "x " + x.Item.Name : x.Item.Name)));
            return;
        }
        var wanted = PetEggs.FindEgg(name);
        var item = eggs.FirstOrDefault(x => string.Equals(x.Item.Name, name, StringComparison.OrdinalIgnoreCase))
            ?? (wanted != null ? eggs.FirstOrDefault(x => PetEggs.SpeciesForEgg(x.Item.Id) == wanted) : null)
            ?? eggs.FirstOrDefault(x => x.Item.Name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0);
        if (item == null) { client.SendReply(gm, Localization.MSG_PET_NO_SUCH_EGG, name); return; }
        var species = PetEggs.SpeciesForEgg(item.Item.Id);
        var result = await Game.RavenNest.Players.PetHatchAsync(player.Id, item.Item.Id);
        if (result != null && result.Status == PetResultStatus.TamingTooLow) { client.SendReply(gm, Localization.MSG_PET_HATCH_TAMING, species.EggName, species.TameLevel); return; }
        if (result != null && result.Status == PetResultStatus.StableFull) { client.SendReply(gm, Localization.MSG_PET_HATCH_FULL, result.Missing, player.BattlePets.NextPlaceText()); return; }
        if (result != null && result.Status == PetResultStatus.NoEgg) { client.SendReply(gm, Localization.MSG_PET_NO_SUCH_EGG, item.Item.Name); return; }
        await Result(player, gm, client, result, r => client.SendReply(gm, Localization.MSG_PET_HATCHING, species.EggName, species.NameAt(0),
            (int)Math.Ceiling(PetEggs.HatchMinutes(species, player.BattlePets.RookeryLevel))));
    }

    private void About(PlayerController player, string name, GameMessage gm, GameClient client)
    {
        // a starter by its short name first: "fox" and "bear" are pet items too, and their answer said "wake its pet item"
        var starter = BattlePets.FindStarter(name);
        var s = starter
            ?? BattlePets.Species.FirstOrDefault(x => x.StageNames.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)) || string.Equals(x.Id, name, StringComparison.OrdinalIgnoreCase))
            ?? BattlePets.SpeciesForCreature(null, name)
            ?? PetEggs.FindEgg(name)
            ?? BattlePets.Species.FirstOrDefault(x => x.StageNames.Any(n => n.IndexOf(name ?? "", StringComparison.OrdinalIgnoreCase) >= 0) && !string.IsNullOrWhiteSpace(name));
        if (s == null) { client.SendReply(gm, Localization.MSG_PET_UNKNOWN_KIND, name); return; }
        var where = "";
        if (s.Source == PetSource.Tamed)
        {
            var islands = PlayerBattlePets.IslandsWith(Game, s);
            if (islands.Count > 0) where = string.Format(Localization.MSG_PET_ABOUT_WHERE, string.Join(", ", islands));
        }
        var how = s == starter && starter != null ? string.Format(Localization.MSG_PET_ABOUT_STARTER, (name ?? "").Trim().ToLowerInvariant())
            : s.Source == PetSource.Tamed ? string.Format(Localization.MSG_PET_ABOUT_TAME, s.TameLevel, string.Join(" or ", s.Treats), s.CreatureName.ToLowerInvariant()) + where
            : s.Hatches ? string.Format(Localization.MSG_PET_ABOUT_EGG, s.EggName, s.EggFrom.ToLowerInvariant(), (int)s.HatchMinutes, s.TameLevel)
            : s.IsRare && !string.IsNullOrEmpty(s.Event) ? string.Format(Localization.MSG_PET_ABOUT_EVENT, Seasons.Name(s.Event), Seasons.Dates(s.Event).From, Seasons.Dates(s.Event).To, s.NameAt(0).ToLowerInvariant())
            : s.Source == PetSource.Companion ? Localization.MSG_PET_ABOUT_ITEM : "";
        var gem = Gems.RawName(PetEvolution.GemFor(s));
        how += " " + string.Format(Localization.MSG_PET_ABOUT_GEMS, PetEvolution.GemsFor(0, 0) + " " + gem, PetEvolution.GemsFor(1, 0), gem);
        client.SendReply(gm, Localization.MSG_PET_ABOUT, s.NameAt(0), Role(s), Element(s.Element), Strike(s.Strike), s.Blurb, how.Trim(), string.Join(", ", s.StageNames));
    }

    /// <summary>Applies a command's answer to the stable and replies: <paramref name="ok"/> on success, the reason otherwise.</summary>
    private static Task Result(PlayerController player, GameMessage gm, GameClient client, PetResult result, Action<PetResult> ok)
    {
        if (result == null) { client.SendReply(gm, Localization.MSG_PET_ERROR); return Task.CompletedTask; }
        if (result.Pets != null || result.Pet != null) player.BattlePets.Apply(result);
        var name = result.Pet?.Name ?? "";
        switch (result.Status)
        {
            case PetResultStatus.Ok: ok(result); break;
            case PetResultStatus.NoSuchPet: client.SendReply(gm, Localization.MSG_PET_NOT_FOUND, name); break;
            case PetResultStatus.CannotEvolve: client.SendReply(gm, Localization.MSG_PET_CANNOT_EVOLVE, name, result.Missing); break;
            case PetResultStatus.AlreadyAwake: client.SendReply(gm, Localization.MSG_PET_ALREADY_AWAKE, name); break;
            case PetResultStatus.ItemMissing: client.SendReply(gm, Localization.MSG_PET_ITEM_MISSING, name); break;
            case PetResultStatus.NoSuchItem: client.SendReply(gm, Localization.MSG_PET_NO_ITEM, name); break;
            case PetResultStatus.NotAPetItem: client.SendReply(gm, Localization.MSG_PET_NOT_A_PET, name); break;
            case PetResultStatus.StableFull: client.SendReply(gm, Localization.MSG_PET_FULL, result.Missing, player.BattlePets.NextPlaceText()); break;
            case PetResultStatus.HomeFull: client.SendReply(gm, Localization.MSG_PET_HOME_FULL, result.Missing); break;
            case PetResultStatus.BadName: client.SendReply(gm, Localization.MSG_PET_BAD_NAME); break;
            case PetResultStatus.NoSuchSkill: client.SendReply(gm, Localization.MSG_PET_NO_SKILL, player.BattlePets.Active?.Name ?? "Your pet", "that"); break;
            case PetResultStatus.NotLearned:
                {
                    var parts = (result.Missing ?? ":").Split(':');
                    client.SendReply(gm, Localization.MSG_PET_NOT_LEARNED, player.BattlePets.Active?.Name ?? "Your pet", parts[0], parts.Length > 1 ? parts[1] : "?");
                    break;
                }
            case PetResultStatus.NoSuchSlot: client.SendReply(gm, Localization.MSG_PET_NO_SLOT, player.BattlePets.Active?.Name ?? "Your pet", result.Missing); break;
            case PetResultStatus.NotHatched: client.SendReply(gm, Localization.MSG_PET_NOT_HATCHED, name, result.Pet != null ? player.BattlePets.MinutesLeft(result.Pet) : 0); break;
            case PetResultStatus.NoEgg: client.SendReply(gm, Localization.MSG_PET_NO_EGGS); break;
            default: client.SendReply(gm, Localization.MSG_PET_ERROR); break;
        }
        return Task.CompletedTask;
    }
}

/// <summary>
///     !tame (creature) from chat (docs/battle-pets-design.md, section 2): each defeat of that kind of creature is a try
///     while the player fights; !tame alone says what is being tamed, !tame stop ends it.
/// </summary>
public class TameCommand : ChatBotCommandHandler<string>
{
    public TameCommand(GameManager game, RavenBotConnection server, PlayerManager playerManager)
        : base(game, server, playerManager)
    {
    }

    public override void Handle(string data, GameMessage gm, GameClient client)
    {
        var player = PlayerManager.GetPlayer(gm.Sender);
        if (!player)
        {
            client.SendReply(gm, Localization.MSG_NOT_PLAYING);
            return;
        }

        var text = (data ?? "").Trim();
        var pets = player.BattlePets;
        var level = player.Stats.Taming.Level;
        if (text.Length == 0)
        {
            if (pets.Taming == null) client.SendReply(gm, Localization.MSG_TAME_NOTHING);
            else client.SendReply(gm, Localization.MSG_TAME_STATUS, pets.Taming.CreatureName, ChanceText(level, pets.Taming, pets.Treat(pets.Taming) != null, pets.GearTameChance), level);
            return;
        }
        if (text.Equals("stop", StringComparison.OrdinalIgnoreCase) || text.Equals("off", StringComparison.OrdinalIgnoreCase))
        {
            pets.StopTaming();
            client.SendReply(gm, Localization.MSG_TAME_STOPPED);
            return;
        }

        var species = Find(text);
        var problem = pets.StartTaming(species, text);
        if (problem != null) { client.SendReply(gm, Localization.MSG_TAME_CANNOT, problem); return; }
        var treat = pets.Treat(species);
        var treatText = string.Format(treat != null ? Localization.MSG_TAME_TREAT : Localization.MSG_TAME_NO_TREAT, treat?.Item?.Name ?? string.Join(" or ", species.Treats));
        var creature = species.CreatureName;
        var chance = ChanceText(level, species, treat != null, pets.GearTameChance);
        // the creature has to be where the player is: !tame red dragon on the home island answered as if it had
        // started, and then nothing ever happened
        if (!pets.HereToTame(species))
        {
            var islands = PlayerBattlePets.IslandsWith(Game, species);
            if (islands.Count == 0) client.SendReply(gm, Localization.MSG_TAME_NOWHERE, creature, chance, treatText);
            else client.SendReply(gm, Localization.MSG_TAME_NOT_HERE, creature, player.Island ? player.Island.Identifier : "this island", string.Join(" or ", islands), chance, treatText);
            return;
        }
        if (player.ActiveSkill.IsCombatSkill()) client.SendReply(gm, Localization.MSG_TAME_STARTED, creature, chance, level, creature.ToLowerInvariant(), treatText);
        else client.SendReply(gm, Localization.MSG_TAME_NOT_FIGHTING, creature, chance, creature.ToLowerInvariant(), treatText);
    }

    /// <summary>The chance as players read it, with a treat and the Beastmaster line's TAME_CHANCE in it.</summary>
    private static string ChanceText(int level, PetSpecies species, bool treat = false, double gearBonus = 0)
    {
        var c = Taming.Chance(level, species, treat, gearBonus) * 100;
        return c.ToString(c < 1 ? "0.##" : "0.#", CultureInfo.InvariantCulture) + "%";
    }

    /// <summary>A creature by what people call it: "bunny", "bunnies", "metalon", "red dragon", "quackers".</summary>
    private static PetSpecies Find(string text)
    {
        var t = text.Trim().ToLowerInvariant();
        if (t.EndsWith("ies")) t = t.Substring(0, t.Length - 3) + "y";
        else if (t.EndsWith("s") && t.Length > 3) t = t.Substring(0, t.Length - 1);
        foreach (var s in BattlePets.Tameable)
        {
            if (s.Id == t || s.Id.Replace('-', ' ') == t) return s;
            foreach (var c in s.Creatures) if (c.ToLowerInvariant() == t) return s;
            foreach (var n in s.StageNames) if (n.ToLowerInvariant() == t) return s;
        }
        foreach (var s in BattlePets.Tameable)
        {
            foreach (var c in s.Creatures) if (c.ToLowerInvariant().Contains(t)) return s;
            if (s.Id.Contains(t)) return s;
        }
        return null;
    }
}
