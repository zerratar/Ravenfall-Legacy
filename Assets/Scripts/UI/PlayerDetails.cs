using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using TMPro;
using UnityEngine;
using Skill = RavenNest.Models.Skill;

public class PlayerDetails : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private PlayerController observedPlayer;
    [SerializeField] private CombatSkillObserver combatSkillObserver;
    [SerializeField] private ClanSkillObserver clanSkillObserver;
    [SerializeField] private SkillStatsObserver skillStatsObserver;
    [SerializeField] private ResourcesObserver resourcesObserver;
    [SerializeField] private TextMeshProUGUI lblObserving;
    [SerializeField] private TextMeshProUGUI lblPlayername;
    [SerializeField] private TextMeshProUGUI lblPlayerlevel;
    [SerializeField] private TextMeshProUGUI lblClanName;
    [SerializeField] private CanvasGroup canvasGroup;



    [SerializeField] private GameObject timeforlevelPanel;
    [SerializeField] private TextMeshProUGUI lblTimeForLevel;
    [SerializeField] private TextMeshProUGUI lblLevelUpTimeLabel;

    [SerializeField] private GameObject restedPanel;
    [SerializeField] private TextMeshProUGUI lblRestedAmount;

    [SerializeField] private TextMeshProUGUI lblTraining;
    [SerializeField] private TextMeshProUGUI lblTrainingSkill;

    [SerializeField] private AttributeStatsManager attributeStatsManager;
    [SerializeField] private EquipmentSlotManager equipmentSlotManager;

    [SerializeField] private GameObject subscriberBadge;
    [SerializeField] private GameObject vipBadge;
    [SerializeField] private GameObject modBadge;
    [SerializeField] private GameObject broadcasterBadge;
    [SerializeField] private GameObject devBadge;

    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private Dragscript dragscript;
    [SerializeField] private TooltipViewer playerDetailsTooltip;

    [Tooltip("Optional UI Toolkit window. When assigned, this component keeps deciding who is observed and for how long, but the window does the drawing and the uGUI panel stays hidden. Clear it to bring the old panel back.")]
    [SerializeField] private Shinobytes.UI.PlayerDetailsWindow uiToolkitWindow;

    public PlayerController ObservedPlayer => observedPlayer;

    public static bool IsMoving { get; private set; }
    public static bool IsExpanded { get; private set; }

    private float observedPlayerTimeout;
    private float observedPlayerTimeoutTotal;
    private RectTransform rectTransform;
    private bool visible = true;
    private ExpGainState CurrentExpGainState;
    private string defaultTimeToLevelUpLabelText;

    void Start()
    {
        if (!dragscript) dragscript = GetComponent<Dragscript>();
        if (!gameManager) gameManager = FindAnyObjectByType<GameManager>();
        playerInventory.Hide();

        // the text "Time left for next level" that is shown as smaller text
        // above the actual time left, keep track on this one so we can change it
        // to "Recommended island" when needed
        defaultTimeToLevelUpLabelText = lblLevelUpTimeLabel.text;

        if (uiToolkitWindow)
        {
            SuppressLegacyVisuals();
            uiToolkitWindow.CloseRequested += () => SetVisibility(false);
            uiToolkitWindow.SetVisible(visible);
        }
    }

    /// <summary>
    /// Hides the uGUI panel for good while the UI Toolkit window is in use. The panel's children are
    /// switched off so their per frame observers stop running, except the face camera image, which
    /// PlayerObserveCamera switches on and off itself; the canvas group keeps that invisible and
    /// stops anything here from catching clicks meant for the new window.
    /// </summary>
    private void SuppressLegacyVisuals()
    {
        if (canvasGroup)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;
        }

        for (var i = 0; i < transform.childCount; ++i)
        {
            var child = transform.GetChild(i);
            if (!child.GetComponent<UnityEngine.UI.RawImage>())
            {
                child.gameObject.SetActive(false);
            }
        }

        if (playerDetailsTooltip) playerDetailsTooltip.Disable();
    }
    public bool IsObservingPlayer => visible && observedPlayerTimeout > 0 && observedPlayer != null;
    public void ToggleVisibility()
    {
        this.visible = !this.visible;
        if (uiToolkitWindow)
        {
            uiToolkitWindow.SetVisible(this.visible);
            return;
        }

        if (this.visible)
        {
            canvasGroup.alpha = 1;
        }
        else
        {
            canvasGroup.alpha = 0;
            playerDetailsTooltip.Hide(0);
        }
    }

    public void SetVisibility(bool isVisible)
    {
        this.visible = !isVisible; // reverse
        ToggleVisibility(); // then toggle. :D
    }

    public bool IsVisible => visible;

    /// <summary>Whether the equipment part shows (the window remembers it between sessions, IsExpanded only
    /// once toggled).</summary>
    public bool IsGearOpen => uiToolkitWindow ? uiToolkitWindow.IsGearOpen : IsExpanded;

    public void ToggleInventory()
    {
        if (uiToolkitWindow)
        {
            IsExpanded = uiToolkitWindow.ToggleGear();
            return;
        }

        IsExpanded = playerInventory.ToggleVisibility();
    }

    // Update is called once per frame
    /// <summary>How often the panel text is rebuilt, in seconds. 10 times a second is
    /// indistinguishable from per frame for this content and allocates a sixth as much.</summary>
    private const float TextRefreshInterval = 0.1f;
    private float nextTextRefresh;

    void Update()
    {
        if (!visible)
        {
            return;
        }

        if (!observedPlayer || observedPlayer.isDestroyed || observedPlayer.gameObject == null || observedPlayer.Removed)
        {
            if (gameManager.Players.GetPlayerCount() == 0)
            {
                Observe(null, 0);
            }
            else
            {
                gameManager.Camera.ObserveNextPlayer();
            }
            return;
        }

        if (!uiToolkitWindow && canvasGroup.alpha != 1)
            canvasGroup.alpha = 1;

        IsMoving = dragscript.IsDragging;

        observedPlayerTimeout -= GameTime.deltaTime;

        // The panel text is rebuilt on a fixed interval rather than every frame. Every branch
        // in RefreshTexts builds new strings - clan tags, the level label, the countdown, the
        // training state - and the profiler measured that at 2.7 KB of garbage per frame with
        // a single player observed. None of it changes fast enough to need 60 updates a second;
        // the countdown only shows whole seconds. The timeout above and the camera switch below
        // still run every frame so observing behaviour is unchanged.
        if (Time.unscaledTime >= nextTextRefresh)
        {
            nextTextRefresh = Time.unscaledTime + TextRefreshInterval;
            if (uiToolkitWindow)
                uiToolkitWindow.SetObserveTime(observedPlayerTimeout, observedPlayerTimeoutTotal);
            else
                RefreshTexts();
        }

        if (observedPlayerTimeout < 0)
        {
            if (gameManager.Camera.State == GameCameraType.Island)
                gameManager.Camera.ObserveNextIsland();
            else
                gameManager.Camera.ObserveNextPlayer();
        }
    }

    /// <summary>
    /// Rebuilds every label on the panel. Called from Update at TextRefreshInterval rather than
    /// per frame; see the note there.
    /// </summary>
    private void RefreshTexts()
    {
        if (observedPlayer.clanHandler.InClan)
            SetText(lblClanName, "<" + observedPlayer.clanHandler.ClanInfo.Name + ">");
        else
            SetText(lblClanName, "");

        SetActive(subscriberBadge, observedPlayer.IsSubscriber);
        SetActive(vipBadge, observedPlayer.IsVip);
        SetActive(modBadge, observedPlayer.IsModerator);

        SetActive(devBadge, observedPlayer.IsGameAdmin);

        SetActive(broadcasterBadge, observedPlayer.IsBroadcaster);

        //if (gameManager.Camera.State == GameCameraType.Observe)
        //{
        SetText(lblObserving, $"({Mathf.FloorToInt(observedPlayerTimeout) + 1}s)");
        //}
        //else
        //{
        //SetActive(lblObserving, false);
        //}

        SetText(lblPlayerlevel, $"LV : <b>{observedPlayer.Stats.CombatLevel}");

        var isRested = observedPlayer.Rested.RestedTime > 0;
        SetActive(restedPanel, isRested);
        if (isRested)
        {
            var time = Utility.FormatTime(observedPlayer.Rested.RestedTime / 60f / 60f, false);
            if (observedPlayer.onsenHandler.InOnsen)
            {
                SetText(lblRestedAmount, "<color=#FFDE00>" + time + "</color>");
                // increasing time
            }
            else
            {
                SetText(lblRestedAmount, time);
                // decreasing time
            }
        }
        var playerTask = observedPlayer.GetTask();

        var isSailing = observedPlayer.ferryHandler && observedPlayer.ferryHandler.OnFerry;

        var isTrainingSomething = playerTask != TaskType.None || !string.IsNullOrEmpty(observedPlayer.GetTaskArgument()) || isSailing;
        SetActive(lblTraining.gameObject, isTrainingSomething);
        SetActive(lblTrainingSkill.gameObject, isTrainingSomething);

        if (isSailing)
        {
            lblTrainingSkill.text = "Sailing";
            lblTimeForLevel.text = GetTimeLeftForLevelFormatted(observedPlayer.Stats.Sailing);
            SetActive(lblTimeForLevel.gameObject, true);
        }
        else if (isTrainingSomething)
        {
            var activeSkill = observedPlayer.GetActiveSkillStat();
            if (activeSkill != null)
            {
                var trainingAll = activeSkill == observedPlayer.GetSkill(Skill.Health);
                var name = trainingAll ? "All" : activeSkill.Name;

                var recommendedIsland = IslandManager.GetSuitableIsland(activeSkill.Level);
                var currentIsland = observedPlayer.Island?.Island ?? RavenNest.Models.Island.Ferry;
                //var onRecommendedIsland = currentIsland != RavenNest.Models.Island.Ferry && recommendedIsland != currentIsland;
                if (CurrentExpGainState == ExpGainState.TargetLevelReached)
                {
                    SetActive(timeforlevelPanel, false);
                    lblTrainingSkill.text = "<color=green>" + name + "\r\n<size=14>Target level " + observedPlayer.AutoTrainTargetLevel + " reached</size></color>";
                }
                else if (activeSkill.Level >= GameMath.MaxLevel)
                {
                    SetActive(timeforlevelPanel, false);
                    lblTrainingSkill.text = "<color=yellow>" + name + "\r\n<size=14>Max level</size></color>";
                }
                else if (CurrentExpGainState == ExpGainState.LevelTooHigh && recommendedIsland != currentIsland)
                {
                    SetActive(timeforlevelPanel, true);
                    lblTrainingSkill.text = "<color=red>" + name + "\r\n<size=14>Level too high</size></color>";
                    lblLevelUpTimeLabel.text = "Recommended Island";
                    lblTimeForLevel.text = $"!sail <b>{recommendedIsland}</b>";
                }
                else if (CurrentExpGainState == ExpGainState.LevelTooLow && recommendedIsland != currentIsland)
                {
                    SetActive(timeforlevelPanel, true);
                    lblTrainingSkill.text = "<color=red>" + name + "\r\n<size=14>Level too low</size></color>";
                    lblLevelUpTimeLabel.text = "Recommended Island";
                    lblTimeForLevel.text = $"!sail <b>{recommendedIsland}</b>";
                }
                else if (observedPlayer.Chunk == null)
                {
                    if (!observedPlayer.Island || observedPlayer.Island == null)
                    {
                        SetActive(timeforlevelPanel, false);
                        lblTrainingSkill.text = "<color=red>" + name + "\r\n<size=14>Ineligible</size></color>";
                    }
                    else
                    {
                        SetActive(timeforlevelPanel, false);
                        lblTrainingSkill.text = "<color=red>" + name + "\r\n<size=14>Level too low</size></color>";
                    }
                }
                else
                {
                    lblLevelUpTimeLabel.text = defaultTimeToLevelUpLabelText;
                    SetActive(timeforlevelPanel, true);
                    lblTrainingSkill.text = name;
                    lblTimeForLevel.text = GetTimeLeftForLevelFormatted(trainingAll);
                }
            }
        }
        else
        {
            SetActive(timeforlevelPanel, false);
        }

        if (observedPlayer.CharacterIndex > 0)
            SetText(lblPlayername, $"{observedPlayer.PlayerName} #{observedPlayer.CharacterIndex}");
        else
            SetText(lblPlayername, $"{observedPlayer.PlayerName}");
    }

    private string GetTimeLeftForLevelFormatted(bool isTrainingAll = false)
    {
        if (isTrainingAll)
        {
            var now = DateTime.UtcNow;
            var str = observedPlayer.Stats.Strength;
            var strTimeLeft = str.GetEstimatedTimeToLevelUp() - now;
            var def = observedPlayer.Stats.Defense;
            var defTimeLeft = def.GetEstimatedTimeToLevelUp() - now;
            var atk = observedPlayer.Stats.Attack;
            var atkTimeLeft = def.GetEstimatedTimeToLevelUp() - now;

            if (strTimeLeft < defTimeLeft && strTimeLeft < atkTimeLeft)
                return GetTimeLeftForLevelFormatted(str);

            if (defTimeLeft < strTimeLeft && defTimeLeft < atkTimeLeft)
                return GetTimeLeftForLevelFormatted(def);

            return GetTimeLeftForLevelFormatted(atk);
        }

        var s = observedPlayer.ActiveSkill;
        if (s == Skill.None) return "";

        var skill = observedPlayer.Stats[s];
        return GetTimeLeftForLevelFormatted(skill);
    }

    internal void SetExpGainState(ExpGainState state)
    {
        this.CurrentExpGainState = state;
    }

    private string GetTimeLeftForLevelFormatted(SkillStat skill)
    {
        if (skill == null) return "";

        //var f = observedPlayer.GetExpFactor();
        //var expPerTick = ObservedPlayer.GetExperience(s, f);
        //var estimatedExpPerHour = expPerTick * GameMath.Exp.GetTicksPerMinute(s) * 60;
        //var nextLevelExp = GameMath.ExperienceForLevel(skill.Level + 1);
        //var expPerHour = System.Math.Min(estimatedExpPerHour, skill.GetExperiencePerHour());
        //var expLeft = nextLevelExp - skill.Experience;

        if (skill.Level >= GameMath.MaxLevel)
        {
            return "<color=yellow>Max level</color>";
        }

        var recommendedIsland = IslandManager.GetSuitableIsland(skill.Level);
        var currentIsland = observedPlayer.Island?.Island ?? RavenNest.Models.Island.Ferry;
        var onRecommendedIsland = (currentIsland == RavenNest.Models.Island.Ferry && skill.Type == Skill.Sailing)
            || (currentIsland != RavenNest.Models.Island.Ferry && recommendedIsland == currentIsland);

        switch (CurrentExpGainState)
        {
            case ExpGainState.TargetLevelReached:
                return "N/A";

            //case ExpGainState.LowGain:
            //    return $"<color=orange>Very low exp</color>\n<size=14>Recommended Island:{recommendedIsland}</size>";

            //case ExpGainState.PartialGain:
            //    return $"<color=yellow>Partial exp</color>\n<size=14>Recommended Island:{recommendedIsland}</size>";

            case ExpGainState.LevelTooLow:
                return $"<color=red>Your level is too low</color>\n<size=14>Recommended Island:{recommendedIsland}</size>";

            case ExpGainState.LevelTooHigh:
                return $"<color=red>Your level is too high</color>\n<size=14>Recommended Island:{recommendedIsland}</size>";
        }

        var timeLeft = skill.GetEstimatedTimeToLevelUp() - DateTime.UtcNow;
        var hoursLeft = timeLeft.TotalHours;

        var result = "";

        if (hoursLeft <= 0)
            result = "<color=red>Unknown</color>";

        else if (timeLeft.Days >= 365 * 10_000)
            result = "<color=red>When hell freezes over</color>";
        else if (timeLeft.Days >= 365 * 1000)
            result = "<color=red>Unreasonably long</color>";
        else if (timeLeft.Days >= 365)
            result = "<color=red>Way too long</color>";
        else if (timeLeft.Days > 21)
            result = "<color=orange>" + (int)(timeLeft.Days / 7) + " weeks</color>";
        else if (timeLeft.Days > 0)
            result = "<color=yellow>" + timeLeft.Days + " days, " + timeLeft.Hours + " hours</color>";
        else if (timeLeft.Hours > 0)
            result = timeLeft.Hours + " hours, " + timeLeft.Minutes + " mins";
        else if (timeLeft.Minutes > 0)
            result = timeLeft.Minutes + " mins, " + timeLeft.Seconds + " secs";
        else
            result = timeLeft.Seconds + " seconds";

        if (!onRecommendedIsland)
            result += $"\n<color=yellow><size=14>Recommended Island: {recommendedIsland}</size>";

        return result;
    }

    public void Observe(PlayerController player, float timeout)
    {
        if (!player || player == null)
            playerDetailsTooltip.Disable();
        else
            playerDetailsTooltip.Enable();

        if (observedPlayer)
        {
            observedPlayer.IsObserved = false;
        }

        observedPlayer = player;
        beside = null;

        if (player)
        {
            player.IsObserved = true;
        }

        ForceUpdate();

        this.gameObject.SetActive(player != null);
        observedPlayerTimeout = timeout;
        observedPlayerTimeoutTotal = timeout;

        if (uiToolkitWindow)
        {
            uiToolkitWindow.Observe(player);
            uiToolkitWindow.SetObserveTime(timeout, timeout);
        }
    }

    private PlayerController beside;
    private float besideLeft;
    private float besideTotal;
    private int besideNext;

    /// <summary>
    /// The panel goes through <paramref name="climbers"/> by itself while the camera follows nobody (the tower's group
    /// camera): a viewer still gets to see their stats (mikdawg. on Discord, 2026-12-11). Only the panel: nobody
    /// counts as observed, so the camera, the sounds and the name tags stay as they are. Every
    /// <see cref="Observe"/> ends it. Gives back whom it shows.
    /// </summary>
    public PlayerController ShowBeside(Func<List<PlayerController>> climbers, float seconds)
    {
        if (!uiToolkitWindow || observedPlayer) return null;
        besideLeft -= GameTime.deltaTime;
        if (!beside || beside.isDestroyed || beside.Removed || besideLeft <= 0f)
        {
            var players = climbers();
            beside = players.Count > 0 ? players[besideNext++ % players.Count] : null;
            besideLeft = besideTotal = seconds;
            uiToolkitWindow.Observe(beside);
        }
        if (beside) uiToolkitWindow.SetObserveTime(besideLeft, besideTotal);
        return beside;
    }

    /// <summary>Takes down what <see cref="ShowBeside"/> shows.</summary>
    public void EndBeside()
    {
        if (!beside) return;
        beside = null;
        if (uiToolkitWindow && !observedPlayer) uiToolkitWindow.Observe(null);
    }

    public void ForceUpdate()
    {
        //if (GameManager.BatchPlayerAddInProgress)
        //{
        //    return;
        //}

        if (uiToolkitWindow)
        {
            // The window reads the player itself; the uGUI observers are switched off.
            gameManager.Overlay.SendObservePlayer(observedPlayer);
            return;
        }

        attributeStatsManager.Observe(observedPlayer);
        equipmentSlotManager.Observe(observedPlayer);
        clanSkillObserver.Observe(observedPlayer);
        resourcesObserver.Observe(observedPlayer);
        combatSkillObserver.Observe(observedPlayer);
        skillStatsObserver.Observe(observedPlayer);

        gameManager.Overlay.SendObservePlayer(observedPlayer);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SetText(TextMeshProUGUI obj, string value)
    {
        if (!obj) return;
        if (obj.text != value)
            obj.text = value;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SetActive(GameObject obj, bool value)
    {
        if (!obj) return;
        if (obj.activeSelf != value)
            obj.SetActive(value);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void SetActive(Component obj, bool value)
    {
        if (!obj) return;
        var go = obj.gameObject;
        if (go.activeSelf != value)
            go.SetActive(value);
    }

    internal void PlayerEquipmentUpdated(PlayerController player)
    {
        if (!visible || observedPlayer == null || !observedPlayer || observedPlayer.Id != player.Id)
            return;

        if (uiToolkitWindow)
        {
            uiToolkitWindow.EquipmentChanged();
            return;
        }

        equipmentSlotManager.Observe(observedPlayer);
    }
}
