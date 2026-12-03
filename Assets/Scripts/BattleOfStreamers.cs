using Shinobytes.Linq;
using System;
using System.Collections.Generic;
using UnityEngine;
public class BattleOfStreamers : MonoBehaviour
{
    [SerializeField] private Transform centerOfRing;
    [SerializeField] private float attackRange = 1.25f;
    [SerializeField] private float nameTagOffsetYDelta = 1f;
    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private GameManager gameManager;

    [SerializeField] private TMPro.TextMeshPro fightLabel;
    [SerializeField] private TMPro.TextMeshPro resetLabel;
    [SerializeField] private TMPro.TextMeshPro nextLabel;

    [SerializeField] private GameObject defendersWinUI;
    [SerializeField] private GameObject challengersWinUI;

    private List<string> availableJudges = new List<string>();

    private AICombatantController[] combatants;
    private AICombatantController judge;

    private List<AICombatantController> defenders;
    private List<AICombatantController> challengers;
    private string fightText;
    private bool judgeInitialized;

    private BattleOfStreamersState state;

    /// <summary>
    /// "Maybe one day you'll win" (RavenMMO, judging, to Yreon; Discord, 2026-12-03): while the arena's own two fight
    /// (before real players take their places), Yreon the challenger nearly always loses to Jeffrey, and about one fight
    /// in fifty he wins. Then there is confetti, and the judge faints (with the Silly surprises setting on).
    /// </summary>
    public const float YreonWins = 1f / 50f;
    private bool judgeFainted;

    // Start is called before the first frame update
    void Start()
    {
        fightLabel.enabled = true;
        resetLabel.enabled = false;
        nextLabel.enabled = false;

        defendersWinUI.SetActive(false);
        challengersWinUI.SetActive(false);

        availableJudges.Add("RavenMMO");
        availableJudges.Add("Zerratar");
        availableJudges.Add("CyBeRDoCToR");
        availableJudges.Add("Kohrean");
        availableJudges.Add("Stimpson");
        availableJudges.Add("Thpathpa");
        availableJudges.Add("Vertex101");
        availableJudges.Add("LosCuatroAmigos");
        availableJudges.Add("Madgarou");
        availableJudges.Add("CartiZ");

        AddCombatants();
    }

    private void AddCombatants()
    {
        this.defenders = new List<AICombatantController>();
        this.challengers = new List<AICombatantController>();
        this.combatants = GetComponentsInChildren<AICombatantController>();
        for (var i = 0; i < this.combatants.Length; i++)
        {
            var combatant = this.combatants[i];
            if (combatant.Role == AICombatantRole.Judge)
            {
                this.judge = combatant;
                this.judge.name = availableJudges.Random();
            }

            combatant.SetRole(combatant.name, combatant.Role);

            if (combatant.Role == AICombatantRole.Defender)
            {
                this.defenders.Add(combatant);
            }

            if (combatant.Role == AICombatantRole.Challenger)
            {
                this.challengers.Add(combatant);
            }
        }
    }

    public void ToggleBattle()
    {
        switch (state)
        {
            case BattleOfStreamersState.NotStarted:
                StartBattle();
                break;
            case BattleOfStreamersState.Started:
                EndBattle();
                break;
            case BattleOfStreamersState.Finished:
                NextBattle();
                break;
        }
    }


    private void SelectNewCombatants()
    {
        // should we assign new combatants based on the players in the game?
        var players = playerManager.GetAllRealPlayers().ToList(); // make a copy
        if (players.Count < 2)
        {
            return;
        }

        foreach (var combatant in this.combatants)
        {
            if (combatant.Role == AICombatantRole.Judge)
            {
                continue;
            }
            
            combatant.Reset();

            var player = players.Random();
            combatant.SetRole(player.Name, combatant.Role);
            players.Remove(player);
        }
    }

    /// <summary>Yreon won: confetti over the ring, a word from him, and the judge faints.</summary>
    private void Upset(AICombatantController yreon)
    {
        if (!SettingsApplier.SillySurprises || !GraphicsToggler.GraphicsEnabled) return;
        var confetti = SillySurprises.Template("Confetti");
        var center = centerOfRing ? centerOfRing.position : transform.position;
        if (confetti)
        {
            var fx = Instantiate(confetti, center + Vector3.up * 3f, Quaternion.identity);
            fx.SetActive(true);
            Destroy(fx, 8f);
        }
        SillySurprises.Say(yreon.transform, Localization.UI_FLOAT_YREON_WON, SillySurprises.FindColor, 2f);
        if (!judge) return;
        var cow = judge.GetComponentInChildren<Animator>();
        StartCoroutine(Faint(cow));
    }

    private System.Collections.IEnumerator Faint(Animator cow)
    {
        yield return new WaitForSeconds(1.2f);
        if (!judge) yield break;
        SillySurprises.Say(judge.transform, Localization.UI_FLOAT_FAINTS, Color.white, 1.8f);
        if (cow) cow.SetBool("isDead", true);
        judgeFainted = true;
    }

    private void NextBattle()
    {
        if (judgeFainted && judge)
        {
            // back on its hooves for the next fight
            judgeFainted = false;
            var cow = judge.GetComponentInChildren<Animator>();
            if (cow) { cow.SetBool("isDead", false); cow.SetTrigger("revive"); }
        }
        SelectNewCombatants();
        defendersWinUI.SetActive(false);
        challengersWinUI.SetActive(false);
        fightLabel.enabled = true;
        nextLabel.enabled = false;
        resetLabel.enabled = false;
        state = BattleOfStreamersState.NotStarted;
    }

    private void EndBattle()
    {
        foreach (var combatant in this.combatants)
        {
            combatant.Reset();
        }

        var yreon = challengers.Find(x => x && x.name == "Yreon");
        var jeffrey = defenders.Find(x => x && (x.name == "Jeffrey" || x.name == "Jeff"));
        var upset = false;
        int winner;
        if (yreon && jeffrey)
        {
            upset = UnityEngine.Random.value < YreonWins;
            winner = upset ? 1 : 0;
        }
        else
        {
            winner = UnityEngine.Random.Range(0, 2);
        }

        defendersWinUI.SetActive(winner == 0);
        challengersWinUI.SetActive(winner == 1);

        if (winner == 0)
        {
            // defenders won
            defenders.ForEach(x => x.Win());
            challengers.ForEach(x => x.Lose());
        }
        else
        {
            defenders.ForEach(x => x.Lose());
            challengers.ForEach(x => x.Win());
        }

        if (upset) Upset(yreon);

        this.state = BattleOfStreamersState.Finished;

        fightLabel.enabled = false;
        nextLabel.enabled = true;
        resetLabel.enabled = false;
    }
    public void StartBattle()
    {
        foreach (var combatant in this.combatants)
        {
            combatant.Reset();
        }
        fightLabel.enabled = false;
        nextLabel.enabled = false;
        resetLabel.enabled = true;
        state = BattleOfStreamersState.Started;
    }

    // Update is called once per frame
    void Update()
    {
        if (!judgeInitialized)
        {
            if (!gameManager || gameManager.RavenNest == null || !gameManager.RavenNest.SessionStarted)
            {
                return;
            }

            judgeInitialized = true;
            judge.SetRole(gameManager.RavenNest.TwitchUserName, AICombatantRole.Judge);
        }

        if (this.state != BattleOfStreamersState.Started)
        {
            return;
        }

        // simple AI logic
        // if the combatants are not close enough to eachother to fight. Walk towards the center of the ring.
        // but stop if close enough to the other combatant

        for (var i = 0; i < this.combatants.Length; i++)
        {
            var combatant = this.combatants[i];
            if (combatant.Role == AICombatantRole.Judge)
            {
                continue;
            }

            //// since name tags can overlap when players are to close to eachother
            //// then move the name tag up in Y axis to avoid overlap
            //// in the order of distance to the center, keep the closest player's name tag at the bottom
            //combatant.SetNameTagYOffset(i);

            var target = combatant.Role == AICombatantRole.Defender ? this.challengers : this.defenders;
            var closest = target.MinBy(x => Vector3.Distance(x.transform.position, combatant.transform.position));
            var distanceToTarget = Vector3.Distance(closest.transform.position, combatant.transform.position);

            // check if we are close enough to attack
            if (distanceToTarget > attackRange)
            {
                combatant.MoveTowards(centerOfRing.position);
            }
            else
            {
                combatant.SetNameTagYOffset(i * nameTagOffsetYDelta);
                combatant.StopMoving();
                combatant.Attack(closest);
            }
        }
    }
}

public enum BattleOfStreamersState
{
    NotStarted,
    Started,
    Finished
}
