using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#region Trash cards from hand

public class IDiscardHands
{
    public IDiscardHands(List<IDiscardHand> discardHands, ICardEffect cardEffect)
    {
        foreach (IDiscardHand discardHand in discardHands)
        {
            this.discardHands.Add(discardHand);
        }

        this.cardEffect = cardEffect;
    }

    List<IDiscardHand> discardHands { get; set; } = new List<IDiscardHand>();
    ICardEffect cardEffect { get; set; }
    public bool HasDiscarded { get; set; }

    public IEnumerator DiscardHands()
    {
        foreach (IDiscardHand discardHand in discardHands)
        {
            yield return ContinuousController.instance.StartCoroutine(discardHand.Discard());
        }

        List<CardSource> discardedCards = new List<CardSource>();

        foreach (IDiscardHand discardHand in discardHands)
        {
            if (discardHand.discarded)
            {
                discardedCards.Add(discardHand.cardSource);
            }
        }

        if (discardedCards.Count >= 1)
        {
            #region "When cards are trashed from hand" effect

            #region Hashtable setting

            Hashtable hashtable = new Hashtable()
            {
                {"DiscardedCards", discardedCards},
                {"CardEffect", cardEffect},
            };

            #endregion

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(hashtable, EffectTiming.OnDiscardHand));

            #endregion
            HasDiscarded = true;
        }

        #region add log

        if (discardedCards.Count >= 1)
        {
            string log = "";

            log += $"\nDiscard hand:";

            foreach (CardSource cardSource in discardedCards)
            {
                log += $"\n{cardSource.BaseENGCardNameFromEntity}({cardSource.CardID})";
            }

            log += "\n";

            PlayLog.OnAddLog?.Invoke(log);
        }

        #endregion
    }
}

public class IDiscardHand
{
    public IDiscardHand(CardSource cardSource, Hashtable hashtable)
    {
        this.cardSource = cardSource;
        this.hashtable = hashtable;
    }

    public CardSource cardSource { get; private set; }

    public Hashtable hashtable { get; private set; }
    public bool discarded { get; private set; } = false;

    public IEnumerator Discard()
    {
        bool oldisHand = cardSource.Owner.HandCards.Contains(cardSource);

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().DeleteHandCardEffectCoroutine(cardSource));

        yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddTrashCard(cardSource));

        bool isTrash = CardEffectCommons.IsExistOnTrash(cardSource);

        if (oldisHand && isTrash)
        {
            discarded = true;
        }
    }
}

#endregion

#region Play cards

public class PlayCardClass
{
    private static WaitForSeconds _waitForSeconds0_5 = new WaitForSeconds(0.5f);

    public PlayCardClass(List<CardSource> cardSources,
        Hashtable hashtable,
        bool payCost,
        Permanent targetPermanent,
        bool isTapped,
        SelectCardEffect.Root root,
        bool activateETB,
        Func<List<CardSource>, IEnumerator> successProcess = null,
        Func<CardSource, IEnumerator> failedProcess = null)
    {
        if (cardSources != null)
        {
            CardSources = cardSources.Filter(cardSource => cardSource != null).Clone();
        }

        _hashtable = hashtable;
        PayCost = payCost;
        _targetPermanent = targetPermanent;
        _isTapped = isTapped;
        Root = root;
        _activateETB = activateETB;
        _successProcess = successProcess;
        _failedProcess = failedProcess;
    }

    public void SetJogress(int[] jogressEvoRootsFrameIDs)
    {
        if (jogressEvoRootsFrameIDs != null)
        {
            _jogressEvoRootsFrameIDs = jogressEvoRootsFrameIDs.CloneArray();
        }
    }

    public void SetBurst(int BurstTamerFrameID, CardSource card)
    {
        if (0 <= BurstTamerFrameID && BurstTamerFrameID <= card.Owner.fieldCardFrames.Count - 1)
        {
            _burstTamerFrameID = BurstTamerFrameID;
        }
    }

    public void SetAppFusion(int[] AppFusionFrameID)
    {
        if (AppFusionFrameID != null)
        {
            _appFusionFrameIDs = AppFusionFrameID.CloneArray(); ;
        }
    }

    public void SetShowEffect()
    {
        _showEffect = true;
    }

    public void SetIgnoreLevel()
    {
        _ignoreLevel = true;
        SetIgnoreRequirements(CardEffectCommons.IgnoreRequirement.Level);
    }

    public void SetIgnoreRequirements(CardEffectCommons.IgnoreRequirement ignore)
    {
        _ignoreRequirement = ignore;
    }

    private bool GetIgnoreRequirement(CardEffectCommons.IgnoreRequirement ignore)
    {
        return _ignoreRequirement.Equals(ignore) || _ignoreRequirement.Equals(CardEffectCommons.IgnoreRequirement.All);
    }

    public void SetFixedCost(int FixedCost)
    {
        _fixedCost = FixedCost;
    }

    public void SetReducedCost(int ReducedCost)
    {
        _reducedCost = ReducedCost;
    }

    public void SetIsBreedingArea()
    {
        _isBreedingArea = true;
    }

    public List<CardSource> CardSources { get; private set; } = new List<CardSource>();
    Hashtable _hashtable = null;
    public bool PayCost { get; private set; }
    Permanent _targetPermanent = null;
    bool _isTapped = false;
    public SelectCardEffect.Root Root { get; private set; } = SelectCardEffect.Root.None;
    bool _activateETB = true;
    bool _showEffect = false;
    bool _ignoreLevel = false;
    CardEffectCommons.IgnoreRequirement _ignoreRequirement = CardEffectCommons.IgnoreRequirement.None;
    int _fixedCost = -1;
    int _reducedCost = 0;
    int[] _jogressEvoRootsFrameIDs = null;
    int _burstTamerFrameID = -1;
    int[] _appFusionFrameIDs = null;
    bool _isBreedingArea = false;
    Func<List<CardSource>, IEnumerator> _successProcess;
    Func<CardSource, IEnumerator> _failedProcess;

    public bool isJogress => _jogressEvoRootsFrameIDs != null && _jogressEvoRootsFrameIDs.Length == 2;

    bool IsBurst(CardSource card)
    {
        Permanent burstTamer = BurstTamer(card);

        if (burstTamer != null)
        {
            if (burstTamer.TopCard != null)
            {
                if (card.burstDigivolutionCondition != null)
                {
                    if (card.burstDigivolutionCondition.tamerCondition != null)
                    {
                        if (card.burstDigivolutionCondition.tamerCondition(burstTamer))
                        {
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    Permanent BurstTamer(CardSource card)
    {
        if (0 <= _burstTamerFrameID && _burstTamerFrameID <= card.Owner.fieldCardFrames.Count - 1)
        {
            Permanent tamer = card.Owner.fieldCardFrames[_burstTamerFrameID].GetFramePermanent();

            return tamer;
        }

        return null;
    }

    bool IsAppFusion(CardSource card)
    {
        CardSource linkCard = LinkedCard(card);

        if (linkCard != null)
        {
            if (card.appFusionCondition != null)
            {
                if (card.appFusionCondition.digimonCondition != null)
                {
                    Permanent digimon = card.Owner.fieldCardFrames[_appFusionFrameIDs[0]].GetFramePermanent();

                    if (card.appFusionCondition.linkedCondition != null)
                    {
                        if (card.appFusionCondition.linkedCondition(digimon, linkCard))
                        {
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    public CardSource LinkedCard(CardSource card)
    {
        if (_appFusionFrameIDs != null && _appFusionFrameIDs.Length == 2)
        {
            if (0 <= _appFusionFrameIDs[0] && _appFusionFrameIDs[0] <= card.Owner.fieldCardFrames.Count - 1)
            {
                Permanent targetPermanent = card.Owner.fieldCardFrames[_appFusionFrameIDs[0]].GetFramePermanent();

                if (targetPermanent.LinkedCards.Count > _appFusionFrameIDs[1])
                {
                    CardSource link = targetPermanent.LinkedCards[_appFusionFrameIDs[1]];
                    return link;
                }
            }
        }

        return null;
    }

    private static void ClearDigivolutionAttemptEffects(IEnumerable<Permanent> permanents)
    {
        if (permanents == null)
            return;

        foreach (Permanent permanent in permanents
            .Where(permanent => permanent != null)
            .Distinct())
        {
            permanent.UntilDigivolutionAttemptEndEffects =
                new List<Func<EffectTiming, ICardEffect>>();
        }
    }

    public IEnumerator PlayCard()
    {
        bool burstDigivolved = false;
        bool appFusion = false;
        bool isEvolution = false;

        List<CardSource> playedCards_fixed = new List<CardSource>();
        List<Permanent> digivolutionAttemptPermanents = new List<Permanent>();

        foreach (CardSource card in CardSources)
        {
            GManager.instance.GetComponent<SelectDigiXrosClass>().ResetSelectDigiXrosClass();
            GManager.instance.GetComponent<SelectAssemblyClass>().ResetSelectAssemblyClass();
            GManager.instance.GetComponent<SelectDNACondition>().ResetSelectDNAConditionClass();

            if (card == null)
            {
                continue;
            }

            #region Set Root

            ICardEffect CardEffect = null;

            CardEffect = CardEffectCommons.GetCardEffectFromHashtable(this._hashtable);

            if (CardEffectCommons.IsExistOnTrash(card))
            {
                Root = SelectCardEffect.Root.Trash;
            }
            else if (card.Owner.HandCards.Contains(card))
            {
                Root = SelectCardEffect.Root.Hand;
            }
            else if (card.Owner.LibraryCards.Contains(card))
            {
                Root = SelectCardEffect.Root.Library;
            }
            else if (card.Owner.GetFieldPermanents().Count((permanent) => permanent.DigivolutionCards.Contains(card)) >= 1)
            {
                Root = SelectCardEffect.Root.DigivolutionCards;
            }
            else if (card.Owner.GetFieldPermanents().Count((permanent) => permanent.LinkedCards.Contains(card)) >= 1)
            {
                Root = SelectCardEffect.Root.LinkedCards;
            }
            else if (card.Owner.SecurityCards.Contains(card))
            {
                Root = SelectCardEffect.Root.Security;
            }
            else if (CardEffectCommons.IsExistOnExecutingArea(card))
            {
                Root = SelectCardEffect.Root.Execution;
            }

            #endregion

            #region Set target(s)

            List<Permanent> targetPermanents = new List<Permanent>();

            if (card.IsPermanent)
            {
                if (!isJogress)
                {
                    if (CardEffectCommons.IsOwnerPermanent(_targetPermanent, card))
                    {
                        targetPermanents.Add(_targetPermanent);
                    }
                }
                else
                {
                    for (int i = 0; i < _jogressEvoRootsFrameIDs.Length; i++)
                    {
                        int JogressFrameID = _jogressEvoRootsFrameIDs[i];

                        if (0 <= JogressFrameID && JogressFrameID <= card.Owner.fieldCardFrames.Count - 1)
                        {
                            Permanent targetPermanent = card.Owner.fieldCardFrames[JogressFrameID].GetFramePermanent();
                            targetPermanents.Add(targetPermanent);
                        }
                    }

                    foreach (Permanent permanent in targetPermanents)
                    {
                        permanent.ShowingPermanentCard.SetPermanentIndexText(targetPermanents, permanent.ShowingPermanentCard.GetPermanentIndexText1());
                    }
                }
            }

            #endregion

            #region Determine if Evolution

            if (targetPermanents.Count >= 1)
            {
                if (!isJogress)
                {
                    if (IsBurst(card))
                    {
                        if (card.CanBurstDigivolutionFromTargetPermanent(targetPermanents[0], PayCost))
                        {
                            isEvolution = true;
                        }
                    }
                    else if (IsAppFusion(card))
                    {
                        if (card.CanAppFusionFromTargetPermanent(targetPermanents[0], PayCost))
                        {
                            isEvolution = true;
                        }
                    }
                    else
                    {
                        if (card.CanEvolve(targetPermanents[0], true) || GetIgnoreRequirement(CardEffectCommons.IgnoreRequirement.Level) || _ignoreLevel)
                        {
                            isEvolution = true;
                        }
                    }
                }
                else
                {
                    if (targetPermanents.Count == 2)
                    {
                        isEvolution = true;
                    }
                }
            }

            #endregion

            List<CardSource> oldTrashCards = new List<CardSource>();

            foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForNonTurnPlayer)
            {
                foreach (Permanent permanent in player.GetFieldPermanents())
                {
                    permanent.oldIsTapped_playCard = permanent.IsSuspended;
                }
            }

            foreach (CardSource cardSource in card.Owner.TrashCards)
            {
                oldTrashCards.Add(cardSource);
            }

            // effect of removing digivolution/linked cards
            if (card.IsPermanent && !isEvolution && card.PermanentOfThisCard() != null && (Root == SelectCardEffect.Root.DigivolutionCards || Root == SelectCardEffect.Root.LinkedCards))
            {
                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().RemoveDigivolveRootEffect(card, card.PermanentOfThisCard()));
            }

            #region select digivolution cost

            int baseCost = -1;

            bool costSelected = false;

            yield return ContinuousController.instance.StartCoroutine(SelectCost());

            IEnumerator SelectCost()
            {
                if (!isJogress)
                {
                    if (PayCost)
                    {
                        if (_fixedCost < 0)
                        {
                            Permanent targetPermanent = null;

                            if (targetPermanents.Count >= 1)
                            {
                                targetPermanent = targetPermanents[0];
                            }

                            if (targetPermanent != null)
                            {
                                List<int> CostList = new List<int>();

                                bool isBurst = IsBurst(card);
                                bool isAppFusion = IsAppFusion(card);

                                if (isBurst || isAppFusion)
                                {
                                    if (isBurst)
                                        CostList.Add(card.burstDigivolutionCondition.cost);

                                    if (isAppFusion)
                                        CostList.Add(card.appFusionCondition.cost);
                                }
                                else
                                {
                                    foreach (int cost in card.CostList(targetPermanent, ignoreLevel: GetIgnoreRequirement(CardEffectCommons.IgnoreRequirement.Level), checkAvailability: false))
                                    {
                                        int evoCost = cost;

                                        if (_reducedCost > 0)
                                            evoCost -= _reducedCost;

                                        CostList.Add(evoCost);
                                    }
                                }

                                CostList = CostList.Distinct().ToList();

                                if (CostList.Count >= 1)
                                {
                                    if (CostList.Count == 1)
                                    {
                                        baseCost = CostList[0];
                                    }
                                    else
                                    {
                                        costSelected = true;

                                        bool MoveToExecuteCardEffect = true;

                                        if (card.Owner.HandCards.Contains(card) && card.ShowingHandCard != null)
                                        {
                                            if (card.ShowingHandCard.gameObject.activeSelf)
                                            {
                                                MoveToExecuteCardEffect = false;
                                            }
                                        }

                                        if (!card.Owner.isYou && GManager.instance.IsAI)
                                        {
                                            MoveToExecuteCardEffect = false;

                                            costSelected = false;
                                        }

                                        if (card.Owner.isYou && ContinuousController.instance.autoMinDigivolutionCost)
                                        {
                                            MoveToExecuteCardEffect = false;

                                            costSelected = false;
                                        }

                                        if (MoveToExecuteCardEffect)
                                        {
                                            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().MoveToExecuteCardEffect(card));
                                        }

                                        if (GManager.instance.TryGetComponent<SelectCountEffect>(out var selectCountEffect))
                                        {
                                            selectCountEffect.SetUp(
                                                SelectPlayer: card.Owner,
                                                targetPermanent: null,
                                                MaxCount: 1,
                                                CanNoSelect: false,
                                                Message: "Which digivolution cost do you pay?",
                                                Message_Enemy: "The opponent is choosing which digivolution cost to pay.",
                                                SelectCountCoroutine: SelectCountCoroutine);

                                            selectCountEffect.SetCandidates(CostList);
                                            selectCountEffect.SetPreferMin(true);
                                            selectCountEffect.SetIsDigivolutionCost(true);

                                            yield return ContinuousController.instance.StartCoroutine(selectCountEffect.Activate());

                                            IEnumerator SelectCountCoroutine(int count)
                                            {
                                                baseCost = count;
                                                yield return null;
                                            }
                                        }
                                    }
                                }
                            }
                            else
                            {
                                baseCost = card.BasePlayCostFromEntity;
                            }
                        }
                    }
                }
            }

            #endregion

            #region select DNA condition

            int baseDNA = 0;

            if (isJogress)
            {
                baseDNA = GManager.instance.GetComponent<SelectDNACondition>()._selectedCount;
            }

            #endregion

            #region HashTable Setting

            Hashtable hashtable = CardEffectCommons.WouldEnterFieldHashtable(
                payCost: PayCost,
                card: card,
                root: Root,
                isEvolution: isEvolution,
                playCardClass: this,
                cardEffect: CardEffect,
                isJogress: isJogress,
                targetPermanents: targetPermanents
            );

            #endregion

            List<SkillInfo> skillInfos_BeforePayCost = AutoProcessing.GetSkillInfos(hashtable, EffectTiming.BeforePayCost)
            .Concat(AutoProcessing.GetSkillInfosOfCards(hashtable, EffectTiming.BeforePayCost, new List<CardSource>() { card }
                .Filter(cardSource => !CardEffectCommons.IsExistOnHand(cardSource) && !CardEffectCommons.IsExistOnTrash(cardSource) && !CardEffectCommons.IsExistInSecurity(cardSource) && cardSource.PermanentOfThisCard() == null)))
            .ToList();

            yield return ContinuousController.instance.StartCoroutine(AutoProcessing.ActivateBackgroundEffects(hashtable, EffectTiming.BeforePayCost));

            // Track Permanents that received effects lasting until the digivolution attempt ends.
            List<Permanent> currentDigivolutionAttemptPermanents =
                targetPermanents
                    .Where(permanent =>
                        permanent != null &&
                        permanent.UntilDigivolutionAttemptEndEffects.Count > 0)
                    .Distinct()
                    .ToList();

            #region IsShowEffect()

            bool IsShowEffect()
            {
                if (skillInfos_BeforePayCost.Count >= 2)
                {
                    return true;
                }
                else if (skillInfos_BeforePayCost.Count == 1)
                {
                    if (skillInfos_BeforePayCost[0].CardEffect.CanActivate(skillInfos_BeforePayCost[0].Hashtable))
                    {
                        return true;
                    }
                }
                else if (card.HasDigiXros && !isEvolution)
                {
                    return true;
                }
                else if (IsBurst(card))
                {
                    return true;
                }
                else if (IsAppFusion(card))
                {
                    return true;
                }

                return false;
            }

            #endregion

            #region effect

            if (PayCost || IsShowEffect())
            {
                if (!costSelected)
                {
                    if (card.IsOption || IsShowEffect())
                    {
                        bool noHandCard = true;

                        if (card.Owner.HandCards.Contains(card))
                        {
                            if (card.ShowingHandCard != null)
                            {
                                if (card.ShowingHandCard.gameObject.activeSelf)
                                {
                                    if (card.ShowingHandCard.gameObject.transform.GetChild(0).gameObject.activeSelf)
                                    {
                                        noHandCard = false;
                                    }
                                }
                            }
                        }

                        if (noHandCard)
                        {
                            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().MoveToExecuteCardEffect(card));
                        }
                    }
                    else
                    {
                        if (CardEffect == null)
                        {
                            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShrinkUpUseHandCard(GManager.instance.GetComponent<Effects>().ShowUseHandCard));
                        }
                    }
                }
            }

            #endregion

            #region show expected cost

            if (PayCost)
            {
                if (!isJogress)
                {
                    int cost = card.GetPayingCostWithBaseCost(baseCost, Root, targetPermanents, checkAvailability: false, FixedCost: _fixedCost);

                    GManager.instance.memoryObject.ShowMemoryPredictionLine(card.Owner.ExpectedMemory(cost));
                }
                else
                {
                    if (card.jogressCondition.Count > 0)
                    {
                        int cost = card.GetPayingCostWithBaseCost(card.jogressCondition[baseDNA].cost, Root, targetPermanents, checkAvailability: false, FixedCost: _fixedCost);
                        GManager.instance.memoryObject.ShowMemoryPredictionLine(card.Owner.ExpectedMemory(cost));
                    }
                }
            }

            #endregion

            #region process cut in effects before paying cost

            if (skillInfos_BeforePayCost.Count >= 1)
            {
                foreach (SkillInfo skillInfo in skillInfos_BeforePayCost)
                {
                    GManager.instance.autoProcessing_CutIn.PutStackedSkill(skillInfo);
                }

                if (IsShowEffect())
                {
                    foreach (Permanent targetPermanent in targetPermanents)
                    {
                        targetPermanent?.ShowWillEvolutionEffect();
                    }
                }

                yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(false, AutoProcessing.HasExecutedSameEffect));

                foreach (Permanent targetPermanent in targetPermanents)
                {
                    targetPermanent?.HideWillEvolutionEffect();
                }
            }

            #endregion

            if (CardSources.Count == 1) //Do Digixros in this loop if playing 1 card as they will be needed to calculate cost, else will be done just before play
            {

                #region select DigiXros

                if (card.HasDigiXros && !isEvolution)
                {
                    GManager.instance.GetComponent<SelectDigiXrosClass>().SetExcludedCards(CardSources);
                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<SelectDigiXrosClass>().Select(card));
                }

                #endregion

                #region select Assembly

                if (card.HasAssembly && !isEvolution)
                {
                    GManager.instance.GetComponent<SelectAssemblyClass>().SetExcludedCards(CardSources);
                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<SelectAssemblyClass>().Select(card));
                }

                #endregion

            }

            #region Bounce Tamer of Burst digivolution

            if (IsBurst(card))
            {
                yield return ContinuousController.instance.StartCoroutine(GManager.instance.selectBurstDigivolutionEffect.BounceTamer(BurstTamer(card)));

                if (!GManager.instance.selectBurstDigivolutionEffect.TamerBounced)
                {
                    _burstTamerFrameID = -1;

                    yield return ContinuousController.instance.StartCoroutine(SelectCost());
                }
                else
                {
                    burstDigivolved = true;
                }
            }

            #endregion

            #region Add Link Card of App Fusion

            if (IsAppFusion(card))
            {
                yield return ContinuousController.instance.StartCoroutine(GManager.instance.selectAppFusionEffect.AddToSources(LinkedCard(card)));

                if (!GManager.instance.selectAppFusionEffect.LinkAdded)
                {
                    _appFusionFrameIDs = new int[0];

                    yield return ContinuousController.instance.StartCoroutine(SelectCost());
                }
                else
                {
                    appFusion = true;
                }

            }

            #endregion

            #region fix cost to pay

            int Cost = 0;

            if (PayCost)
            {
                if (!isJogress)
                {
                    Cost = card.GetPayingCostWithBaseCost(baseCost, Root, targetPermanents, checkAvailability: false, FixedCost: _fixedCost);
                    Cost = card.GetPayingCostWithBaseCost(baseCost, Root, targetPermanents, checkAvailability: false, FixedCost: _fixedCost);
                }
                else
                {
                    if (card.jogressCondition.Count > 0)
                    {
                        Cost = card.GetPayingCostWithBaseCost(card.jogressCondition[baseDNA].cost, Root, targetPermanents, checkAvailability: false, FixedCost: _fixedCost);
                    }
                }

                GManager.instance.memoryObject.ShowMemoryPredictionLine(card.Owner.ExpectedMemory(Cost));
            }

            #endregion

            #region end play cards

            bool endPlayCard = false;
            bool playFailed = false;

            if (PayCost)
            {
                if (Cost > card.Owner.MaxMemoryCost)
                {
                    endPlayCard = true;
                    playFailed = true;
                }
            }

            if (isEvolution)
            {
                if (targetPermanents != null)
                {
                    if (targetPermanents.Count >= 1)
                    {
                        foreach (Permanent permanent in targetPermanents)
                        {
                            if (permanent != null)
                            {
                                if (permanent.TopCard == null)
                                {
                                    endPlayCard = true;
                                }
                            }
                        }

                        if (!endPlayCard)
                        {
                            if (!isJogress && !IsBurst(card) && !IsAppFusion(card))
                            {
                                if (!GetIgnoreRequirement(CardEffectCommons.IgnoreRequirement.Level) && !card.CanPlayCardTargetFrame(targetPermanents[0].PermanentFrame, PayCost, CardEffect, root: Root, fixedCost: -1))
                                {
                                    endPlayCard = true;
                                    playFailed = true;
                                }
                            }
                            else if (isJogress)
                            {
                                if (!card.CanJogressFromTargetPermanents(targetPermanents, PayCost))
                                {
                                    endPlayCard = true;
                                    playFailed = true;
                                }
                            }
                            else if (IsBurst(card))
                            {
                                if (!card.CanBurstDigivolutionFromTargetPermanent(targetPermanents[0], PayCost))
                                {
                                    endPlayCard = true;
                                    playFailed = true;
                                }
                            }
                            else if (IsAppFusion(card))
                            {
                                if (!card.CanAppFusionFromTargetPermanent(targetPermanents[0], PayCost))
                                {
                                    endPlayCard = true;
                                    playFailed = true;
                                }
                            }
                        }
                    }
                }
            }

            if (endPlayCard)
            {
                PlayLog.OnAddLog?.Invoke($"\nFailed to play:\n{card.BaseENGCardNameFromEntity}({card.CardID})\n");

                GManager.instance.GetComponent<SelectDigiXrosClass>().ResetSelectDigiXrosClass();
                GManager.instance.GetComponent<SelectDNACondition>().ResetSelectDNAConditionClass();

                GManager.instance.GetComponent<SelectAssemblyClass>().ResetSelectAssemblyClass();

                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().FailedPlayCardEffect(card));

                if (card.Owner.HandCards.Contains(card))
                {
                    yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveFromAllArea(card));

                    yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddHandCards(new List<CardSource>() { card }, false, null));
                }

                ContinuousController.instance.StartCoroutine(OffMemoryPredictionLine());

                foreach (HandCard handCard in card.Owner.brainStormObject.BrainStormHandCards)
                {
                    if (handCard.gameObject.activeSelf && handCard.cardSource == card)
                    {
                        yield return ContinuousController.instance.StartCoroutine(card.Owner.brainStormObject.CloseBrainstrorm(card));
                    }
                }

                foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
                {
                    foreach (FieldPermanentCard fieldPermanentCard in player.FieldPermanentObjects)
                    {
                        if (fieldPermanentCard != null)
                        {
                            fieldPermanentCard.OffPermanentIndexText();
                        }
                    }
                }

                if (playFailed)
                {
                    foreach (CardSource cardSource in oldTrashCards)
                    {
                        if (!CardEffectCommons.IsExistOnTrash(cardSource))
                        {
                            yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddTrashCard(cardSource));
                        }
                        if (_failedProcess != null)
                        {
                            yield return ContinuousController.instance.StartCoroutine(_failedProcess(cardSource));
                        }
                    }
                }

                ClearDigivolutionAttemptEffects(currentDigivolutionAttemptPermanents);
            }

            #endregion

            card.Owner.UntilCalculateFixedCostEffect = new List<Func<EffectTiming, ICardEffect>>();

            if (endPlayCard)
            {
                continue;
            }

            #region pay cost

            if (PayCost)
            {
                // memory lose
                if (Cost <= card.Owner.MaxMemoryCost)
                {
                    yield return ContinuousController.instance.StartCoroutine(card.Owner.AddMemory(-1 * Cost, null));
                }

                ContinuousController.instance.StartCoroutine(OffMemoryPredictionLine());
            }

            #endregion

            #region cut in effect after paying cost

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(hashtable, EffectTiming.AfterPayCost));

            // cur in effect process
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(
                false,
                AutoProcessing.HasExecutedSameEffect));

            #endregion

            foreach (Permanent permanent in currentDigivolutionAttemptPermanents)
            {
                if (permanent != null &&
                    !digivolutionAttemptPermanents.Contains(permanent))
                {
                    digivolutionAttemptPermanents.Add(permanent);
                }
            }

            // add to played cards
            playedCards_fixed.Add(card);
        }

        #region filter cards

        bool isDualCardAsOption(CardSource cardSource) => cardSource.IsDigimon && cardSource.IsOption && !isEvolution;
        List<CardSource> permanentCards = playedCards_fixed.Filter(cardSource => cardSource.IsPermanent && !isDualCardAsOption(cardSource));
        List<CardSource> optionCards = playedCards_fixed.Filter(cardSource => !cardSource.IsPermanent || isDualCardAsOption(cardSource));

        #region play permanent

        PlayPermanentClass playPermanent = new PlayPermanentClass(permanentCards, _hashtable, _targetPermanent, _isTapped, Root, _activateETB);

        if (isJogress)
        {
            playPermanent.SetJogress(_jogressEvoRootsFrameIDs);
        }

        if (burstDigivolved)
        {
            playPermanent.SetBurstDigivolved();
        }

        if (appFusion)
            playPermanent.SetAppFusion(_appFusionFrameIDs);

        if (_isBreedingArea)
        {
            playPermanent.SetIsBreedingArea();
        }

        yield return ContinuousController.instance.StartCoroutine(playPermanent.PlayPermanent());

        if (_successProcess != null)
        {
            yield return ContinuousController.instance.StartCoroutine(_successProcess(permanentCards));
        }

        // The digivolution attempt has finished, including OnEnterFieldAnyone processing.
        ClearDigivolutionAttemptEffects(digivolutionAttemptPermanents);
        digivolutionAttemptPermanents.Clear();

        #endregion

        #region use option

        UseOptionClass useOption = new UseOptionClass(optionCards, _hashtable, Root)
        {
            _showEffect = _showEffect
        };

        yield return ContinuousController.instance.StartCoroutine(useOption.UseOption());

        if (_successProcess != null)
        {
            yield return ContinuousController.instance.StartCoroutine(_successProcess(optionCards));
        }

        #endregion

        #endregion
    }

    IEnumerator OffMemoryPredictionLine()
    {
        yield return _waitForSeconds0_5;

        GManager.instance.memoryObject.OffMemoryPredictionLine();
    }
}

#endregion

#region Hatch DigiEgg

public class HatchDigiEggClass
{
    public HatchDigiEggClass(Player player, Hashtable hashtable)
    {
        _player = player;
        _hashtable = hashtable;
    }

    Player _player { get; set; }
    Hashtable _hashtable { get; set; }

    public IEnumerator Hatch()
    {
        if (_player == null) yield break;
        if (!_player.CanHatch) yield break;

        CardSource card = _player.DigitamaLibraryCards[0];

        PlayPermanentClass playPermanentClass = new PlayPermanentClass(
        cardSources: new List<CardSource>() { card },
        hashtable: _hashtable,
        targetPermanent: null,
        isTapped: false,
        root: SelectCardEffect.Root.Library,
        ActivateETB: true);

        playPermanentClass.SetIsBreedingArea();
        playPermanentClass.SetIsHatching();

        yield return ContinuousController.instance.StartCoroutine(playPermanentClass.PlayPermanent());

        if (card.PermanentOfThisCard() != null)
        {
            card.PermanentOfThisCard().EnterFieldTurnCount = -1;
        }
    }
}

#endregion

#region Play permanents

#region Hashtable setting class

public class OnEnterFieldHashtableParams
{
    public OnEnterFieldHashtableParams(
        Permanent permanent,
        List<CardSource> evoRoots,
        List<CardSource> evoRootTops,
        SelectCardEffect.Root root,
        List<int> oldLevels,
        bool isFromDigimonDigivolutionCards,
        bool wasDigimonBeforeDigivolving = false,
        bool wasTamerBeforeDigivolving = false,
        int digiXrosCount = 0,
        int assemblyCount = 0)
    {
        Permanent = permanent;

        if (evoRoots != null)
        {
            EvoRoots = evoRoots.Clone();
        }

        if (evoRootTops != null)
        {
            EvoRootTops = evoRootTops.Clone();
        }

        Root = root;

        if (oldLevels != null)
        {
            OldLevels = oldLevels.Clone();
        }

        IsFromDigimonDigivolutionCards = isFromDigimonDigivolutionCards;

        WasDigimonBeforeDigivolving = wasDigimonBeforeDigivolving;

        WasTamerBeforeDigivolving = wasTamerBeforeDigivolving;

        DigixrosCount = digiXrosCount;

        AssemblyCount = assemblyCount;
    }

    public Permanent Permanent { get; private set; } = null;
    public List<CardSource> EvoRoots = new List<CardSource>();
    public List<CardSource> EvoRootTops { get; private set; } = new List<CardSource>();
    public SelectCardEffect.Root Root { get; private set; } = SelectCardEffect.Root.None;
    public List<int> OldLevels { get; private set; } = new List<int>();
    public bool IsFromDigimonDigivolutionCards { get; private set; } = false;
    public bool WasDigimonBeforeDigivolving { get; private set; } = false;
    public bool WasTamerBeforeDigivolving { get; private set; } = false;
    public int DigixrosCount { get; private set; } = 0;
    public int AssemblyCount { get; private set; } = 0;
}

#endregion

public class PlayPermanentClass
{
    public PlayPermanentClass(List<CardSource> cardSources, Hashtable hashtable, Permanent targetPermanent, bool isTapped, SelectCardEffect.Root root, bool ActivateETB, List<Permanent> asADigimonTargets = null)
    {
        if (cardSources != null)
        {
            _cardSources = cardSources.Filter(cardSource => cardSource != null).Clone();
        }

        _hashtable = hashtable;
        _targetPermanent = targetPermanent;
        _isTapped = isTapped;
        _root = root;
        _activateETB = ActivateETB;
        _asADigimonTargets = asADigimonTargets != null ? asADigimonTargets.Clone(): new List<Permanent>();
    }

    public void SetJogress(int[] jogressEvoRootsFrameIDs)
    {
        if (jogressEvoRootsFrameIDs != null)
        {
            _jogressEvoRootsFrameIDs = jogressEvoRootsFrameIDs.CloneArray();
        }
    }

    public void SetBurstDigivolved()
    {
        _burstDigivolved = true;
    }

    public void SetAppFusion(int[] appFusionFrameIDs)
    {
        if (appFusionFrameIDs != null)
        {
            _appFusionFrameIDs = appFusionFrameIDs.CloneArray();
        }
        _appFusion = true;
    }

    public void SetIsBreedingArea()
    {
        _isBreedingArea = true;
    }

    public void SetIsHatching()
    {
        _isHatching = true;
    }

    public void SetISPlayOption()
    {
        _isPlayOption = true;
    }

    List<CardSource> _cardSources = new List<CardSource>();
    List<Permanent> _asADigimonTargets = new List<Permanent>();
    Hashtable _hashtable = null;
    Permanent _targetPermanent = null;
    bool _isTapped = false;
    SelectCardEffect.Root _root = SelectCardEffect.Root.None;
    bool _activateETB = true;
    int[] _jogressEvoRootsFrameIDs = null;
    int _digiXrosCount = 0;
    int _maxDigixrosCount = 0;
    int _assemblyCount = 0;
    int _maxAssemblyCount = 0;
    bool _burstDigivolved = false;
    int[] _appFusionFrameIDs = null;
    bool _appFusion = false;
    bool _isBreedingArea = false;
    bool _isHatching = false;
    bool _isPlayOption = false;

    public bool isJogress => _jogressEvoRootsFrameIDs != null && _jogressEvoRootsFrameIDs.Length == 2;

    public bool isAppFusion => _appFusionFrameIDs != null && _appFusionFrameIDs.Length == 2;

    public IEnumerator PlayPermanent()
    {
        using (AsADigimonDigivolutionContext.Begin(_asADigimonTargets))
        {
            yield return PlayPermanentInternal();
        }
    }

    private IEnumerator PlayPermanentInternal()
    {
        List<OnEnterFieldHashtableParams> hashtableParams = new List<OnEnterFieldHashtableParams>();

        ICardEffect CardEffect = CardEffectCommons.GetCardEffectFromHashtable(_hashtable);

        bool isEvolution = false;

        foreach (CardSource card in _cardSources)
        {
            yield return ContinuousController.instance.StartCoroutine(card.Owner.brainStormObject.CloseBrainstrorm(card));

            if (_cardSources.Count > 1) //Do Digixros in this loop if playing more than 1 card as they shouldn't be paying cost and can then correctly work for each card being played
            {

                #region select DigiXros

                if (card.HasDigiXros)
                {
                    GManager.instance.GetComponent<SelectDigiXrosClass>().SetExcludedCards(_cardSources);
                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<SelectDigiXrosClass>().Select(card));
                }

                #endregion

                #region select Assembly

                if (card.HasAssembly)
                {
                    GManager.instance.GetComponent<SelectAssemblyClass>().SetExcludedCards(_cardSources);
                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<SelectAssemblyClass>().Select(card));
                }

                #endregion

            }

            if (GManager.instance.GetComponent<SelectDigiXrosClass>().playCard == card)
            {
                _digiXrosCount = GManager.instance.GetComponent<SelectDigiXrosClass>().selectedDigicrossCards.Count;
                _maxDigixrosCount = Math.Max(_digiXrosCount, _maxDigixrosCount);
            }

            if (GManager.instance.GetComponent<SelectAssemblyClass>().playCard == card)
            {
                _assemblyCount = GManager.instance.GetComponent<SelectAssemblyClass>().selectedAssemblyCards.Count;
                _maxAssemblyCount = Math.Max(_assemblyCount, _maxAssemblyCount);
            }

            bool isFromDigimonDigivolutionCards = card.Owner.GetFieldPermanents().Some((permanent) => permanent.DigivolutionCards.Contains(card));

            bool isFromSecurity = card.Owner.SecurityCards.Contains(card);

            yield return ContinuousController.instance.StartCoroutine(card.Owner.brainStormObject.CloseBrainstrorm(card));

            Permanent permanent = null;
            isEvolution = false;
            List<CardSource> evoRoots = new List<CardSource>();
            List<CardSource> evoRootTops = new List<CardSource>();
            bool wasDigimonBeforeDigivolving = false;
            bool wasTamerBeforeDigivolving = false;
            bool played = false;
            List<int> oldLevels = new List<int>();

            int frameId = -1;

            if (_targetPermanent == null)
            {
                if (_isBreedingArea)
                {
                    if (card.Owner.GetBreedingAreaPermanents().Count == 0)
                    {
                        FieldCardFrame digieggFrame = card.Owner.fieldCardFrames.Find(fieldCardFrame =>
                        fieldCardFrame.IsEmptyFrame() &&
                        !fieldCardFrame.IsBattleAreaFrame());

                        if (digieggFrame != null)
                        {
                            if (_isHatching)
                                frameId = digieggFrame.FrameID;
                            else if (card.CanPlayCardTargetFrame(digieggFrame, false, CardEffect, isBreedingArea: _isBreedingArea))
                                frameId = digieggFrame.FrameID;
                        }
                    }
                }
                else
                {
                    FieldCardFrame preferredFrame = card.PreferredFrame();

                    if (preferredFrame != null)
                    {
                        frameId = preferredFrame.FrameID;
                    }
                }
            }
            else
            {
                frameId = _targetPermanent.PermanentFrame.FrameID;
            }

            if (!isJogress)
            {
                if (!(0 <= frameId && frameId < card.Owner.fieldCardFrames.Count))
                {
                    foreach (FieldCardFrame fieldCardFrame in card.Owner.fieldCardFrames)
                    {
                        if (card.CanPlayCardTargetFrame(fieldCardFrame, false, CardEffect, isBreedingArea: _isBreedingArea))
                        {
                            if (fieldCardFrame.IsEmptyFrame())
                            {
                                frameId = fieldCardFrame.FrameID;
                                break;
                            }
                        }
                    }
                }

                if (0 <= frameId && frameId < card.Owner.fieldCardFrames.Count)
                {
                    played = true;

                    if (_targetPermanent != null)
                    {
                        isEvolution = true;
                    }
                    else
                    {
                        if (!CardEffectCommons.CanPlayAsNewPermanent(card, false, CardEffect, isBreedingArea: _isBreedingArea, isPlayOption: _isPlayOption))
                        {
                            played = false;
                        }

                        if (_isHatching)
                            played = _isHatching;
                    }

                    if (played)
                    {
                        card.Init();

                        yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveFromAllArea(card));

                        if (isEvolution)
                        {
                            oldLevels.Add(_targetPermanent.Level);

                            PlayLog.OnAddLog?.Invoke($"\nEvolution:\n{card.BaseENGCardNameFromEntity}({card.CardID})\n");

                            foreach (ICardEffect effect in _targetPermanent.TopCard.cEntity_EffectController.UseEffectsThisTurn)
                            {
                                if (effect.OriginalEffectSourceCard != null)
                                {
                                    card.cEntity_EffectController.UseEffectsThisTurn.Add(effect);
                                }
                            }

                            permanent = _targetPermanent;
                            wasDigimonBeforeDigivolving = permanent.IsDigimon;
                            wasTamerBeforeDigivolving = permanent.IsTamer;
                            evoRoots.Add(_targetPermanent.TopCard);
                            evoRootTops.Add(_targetPermanent.TopCard);
                            permanent.AddCardSource(card);
                        }
                        else
                        {
                            if (card.IsToken)
                                PlayLog.OnAddLog?.Invoke($"\nPlay on field:\n{card.BaseENGCardNameFromEntity} token\n");
                            else
                                PlayLog.OnAddLog?.Invoke($"\nPlay on field:\n{card.BaseENGCardNameFromEntity}({card.CardID})\n");

                            permanent = new Permanent(new List<CardSource>() { card }) { IsSuspended = _isTapped };

                            yield return ContinuousController.instance.StartCoroutine(CardObjectController.CreateNewPermanent(permanent, frameId));
                            permanent.EnterFieldTurnCount = GManager.instance.turnStateMachine.TurnCount;
                        }

                        if (GManager.instance.turnStateMachine.DoneStartGame)
                        {
                            if (!isEvolution)
                            {
                                #region wheter to have ETB effects

                                Hashtable hashtable = CardEffectCommons.OnEnterFieldHashtable(
                                hashtableParams: new List<OnEnterFieldHashtableParams>()
                                {
                                    new OnEnterFieldHashtableParams(
                                        permanent: permanent,
                                        evoRoots: evoRoots,
                                        evoRootTops: evoRootTops,
                                        root: _root,
                                        oldLevels: oldLevels,
                                        isFromDigimonDigivolutionCards:isFromDigimonDigivolutionCards,
                                        digiXrosCount: _digiXrosCount,
                                        assemblyCount: _assemblyCount
                                    )
                                },
                                isEvolution: isEvolution,
                                isJogress: isJogress,
                                digiXrosCount: _digiXrosCount,
                                assemblyCount: _assemblyCount,
                                cardEffect: CardEffect);

                                bool HasETB = permanent.EffectList(EffectTiming.OnEnterFieldAnyone).Some(cardEffect =>
                                cardEffect is ActivateICardEffect && cardEffect.CanUse(hashtable) && _activateETB && cardEffect.IsOnPlay);

                                #endregion

                                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().CreateFieldPermanentCardEffect(permanent.ShowingPermanentCard, HasETB: HasETB, isDigiXros: _digiXrosCount >= 1));
                            }
                            else
                            {
                                bool isBlast = CardEffect != null && CardEffect.EffectName != null && CardEffect.EffectName.Contains("Blast");
                                //effect
                                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().DigivolveFieldPermanentCardEffect(permanent.ShowingPermanentCard, _burstDigivolved, isBlast, _appFusion));
                            }
                        }
                    }
                }
            }
            else
            {
                if (_jogressEvoRootsFrameIDs.Length == 2)
                {
                    played = true;

                    card.Init();

                    yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveFromAllArea(card));

                    isEvolution = true;

                    List<Permanent> evoRootPermanents = new List<Permanent>();

                    for (int i = 0; i < _jogressEvoRootsFrameIDs.Length; i++)
                    {
                        int frameID = _jogressEvoRootsFrameIDs[i];
                        Permanent evoRoot = card.Owner.fieldCardFrames[frameID].GetFramePermanent();

                        if (evoRoot != null)
                        {
                            if (evoRoot.TopCard != null)
                            {
                                evoRootPermanents.Add(evoRoot);
                            }
                        }
                    }

                    // At least one Jogress material must have been a Digimon.
                    wasDigimonBeforeDigivolving = evoRootPermanents.Some(
                        evoRootPermanent => evoRootPermanent.IsDigimon);

                    int targetFrameID = evoRootPermanents[0].PermanentFrame.FrameID;

                    foreach (Permanent evoRootPermanent in evoRootPermanents)
                    {
                        evoRoots.Add(evoRootPermanent.TopCard);
                    }

                    List<CardSource> newDigivolutionCards = evoRootPermanents
                        .Map(evoRootPermanent => evoRootPermanent.StackCards)
                        .Flat();

                    List<CardSource> linkCards = evoRootPermanents
                        .Map(evoRootPermanent => evoRootPermanent.LinkedCards)
                        .Flat();

                    foreach (Permanent evoRootPermanent in evoRootPermanents)
                    {
                        oldLevels.Add(evoRootPermanent.Level);

                        evoRootTops.Add(evoRootPermanent.TopCard);
                    }

                    foreach (Permanent evoRootPermanent in evoRootPermanents)
                    {
                        yield return ContinuousController.instance.StartCoroutine(evoRootPermanent.DiscardEvoRoots(ignoreOverflow: true, putToTrash: false));

                        yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveField(evoRootPermanent, ignoreOverflow: true));
                    }

                    foreach (CardSource linkCard in linkCards)
                    {
                        yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddTrashCard(linkCard));
                    }

                    PlayLog.OnAddLog?.Invoke($"\nJogress:\n{card.BaseENGCardNameFromEntity}({card.CardID})\n");

                    permanent = new Permanent(new List<CardSource>() { card }) { IsSuspended = false };

                    yield return ContinuousController.instance.StartCoroutine(CardObjectController.CreateNewPermanent(permanent, targetFrameID));
                    permanent.EnterFieldTurnCount = -1;

                    newDigivolutionCards.Reverse();

                    yield return ContinuousController.instance.StartCoroutine(permanent.AddDigivolutionCardsTop(newDigivolutionCards, null));

                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().CreateFieldPermanentCardEffect(permanent.ShowingPermanentCard, isDigiXros: false, jogressEvoRoots: evoRootTops.ToArray()));

                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(evoRootTops, "DNA Digivolution Cards", true, true));

                    foreach (CardSource evolutionCard in permanent.DigivolutionCards)
                    {
                        evolutionCard.cEntity_EffectController.InitUseCountThisTurn();
                    }
                }
            }

            if (played)
            {
                if (isFromSecurity)
                {
                    yield return ContinuousController.instance.StartCoroutine(new IReduceSecurity(
                        player: card.Owner,
                        refSkillInfos: ref ContinuousController.instance.nullSkillInfos,
                        CardEffectCommons.GetCardEffectFromHashtable(_hashtable)).ReduceSecurity());
                }

                if (isEvolution)
                {
                    card.Owner.DigivolveCount_ThisTurn++;
                    yield return ContinuousController.instance.StartCoroutine(new DrawClass(card.Owner, 1, null).Draw());

                    yield return new WaitForEndOfFrame();

                    if (_burstDigivolved)
                    {
                        if (permanent.TopCard != null)
                        {
                            permanent.IsBurstDigivolved = true;

                            GManager.instance.selectBurstDigivolutionEffect.AddTrashTopCardAtTurnEnd(permanent);
                        }
                    }

                    if (_appFusion)
                    {
                        if (permanent.TopCard != null)
                        {
                            permanent.IsAppFusion = true;
                        }
                    }

                    permanent.CardNamesJustAfterDigivolved = permanent.TopCard.CardNames.Clone();

                    permanent.DigivolvingEffect = CardEffect;
                }
                else
                {
                    permanent.PlayingEffect = CardEffect;

                    if (permanent.TopCard.HasLevel)
                    {
                        permanent.LevelJustAfterPlayed = permanent.Level;
                    }

                    if (permanent.TopCard.HasPlayCost)
                    {
                        permanent.PlayCostJustAfterPlayed = permanent.TopCard.GetCostItself;
                    }

                    permanent.CardNamesJustAfterPlayed = permanent.TopCard.CardNames.Clone();

                    permanent.TraitsJustAfterPlayed = permanent.TopCard.CardTraits.Clone();
                }

                #region move permanents (hybrid)

                if (CardEffectCommons.IsPermanentExistsOnBattleArea(permanent))
                {
                    if (permanent.TopCard.PreferredFrame() != null)
                    {
                        if (permanent.PermanentFrame != permanent.TopCard.PreferredFrame())
                        {
                            if (permanent.TopCard.PreferredFrame().IsEmptyFrame())
                            {
                                bool move = false;

                                if (permanent.IsDigimon)
                                {
                                    if (permanent.TopCard.Owner.isYou)
                                    {
                                        if (permanent.TopCard.PreferredFrame().Frame.transform.parent.localPosition.y > permanent.PermanentFrame.Frame.transform.parent.localPosition.y + 5)
                                        {
                                            move = true;
                                        }
                                    }
                                    else
                                    {
                                        if (permanent.TopCard.PreferredFrame().Frame.transform.parent.localPosition.y < permanent.PermanentFrame.Frame.transform.parent.localPosition.y - 5)
                                        {
                                            move = true;
                                        }
                                    }
                                }
                                else if (permanent.IsTamer || permanent.TopCard.IsOption)
                                {
                                    if (permanent.TopCard.Owner.isYou)
                                    {
                                        if (permanent.TopCard.PreferredFrame().Frame.transform.parent.localPosition.y < permanent.PermanentFrame.Frame.transform.parent.localPosition.y - 5)
                                        {
                                            move = true;
                                        }
                                    }
                                    else
                                    {
                                        if (permanent.TopCard.PreferredFrame().Frame.transform.parent.localPosition.y > permanent.PermanentFrame.Frame.transform.parent.localPosition.y + 5)
                                        {
                                            move = true;
                                        }
                                    }
                                }

                                if (move)
                                {
                                    yield return ContinuousController.instance.StartCoroutine(CardObjectController.MovePermanent(permanent.PermanentFrame));
                                }
                            }
                        }
                    }
                }

                #endregion

                yield return GManager.instance.GetComponent<SelectDigiXrosClass>().AddDigivolutiuonCardsByEffect(card);
                yield return GManager.instance.GetComponent<SelectDigiXrosClass>().AddDigivolutiuonCards(card);

                yield return GManager.instance.GetComponent<SelectAssemblyClass>().AddDigivolutiuonCardsByEffect(card);
                yield return GManager.instance.GetComponent<SelectAssemblyClass>().AddDigivolutiuonCards(card);

                if (GManager.instance.turnStateMachine.DoneStartGame)
                {
                    hashtableParams.Add(
                        new OnEnterFieldHashtableParams(
                            permanent: permanent,
                            evoRoots: evoRoots,
                            evoRootTops: evoRootTops,
                            root: _root,
                            oldLevels: oldLevels,
                            isFromDigimonDigivolutionCards: isFromDigimonDigivolutionCards,
                            wasDigimonBeforeDigivolving: wasDigimonBeforeDigivolving,
                            wasTamerBeforeDigivolving: wasTamerBeforeDigivolving,
                            digiXrosCount: _digiXrosCount,
                            assemblyCount: _assemblyCount
                            )
                    );
                }
            }

            GManager.instance.GetComponent<SelectDigiXrosClass>().ResetSelectDigiXrosClass();
            GManager.instance.GetComponent<SelectAssemblyClass>().ResetSelectAssemblyClass();
            GManager.instance.GetComponent<SelectDNACondition>().ResetSelectDNAConditionClass();

        }

        // except [On Play] effect
        bool CardEffectCondition(ICardEffect cardEffect)
        {
            if (cardEffect == null)
            {
                return false;
            }

            if (!_activateETB)
            {
                if (cardEffect is ActivateICardEffect)
                {
                    if (cardEffect.IsOnPlay)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        Hashtable effectHashtable = CardEffectCommons.OnEnterFieldHashtable(
            hashtableParams: hashtableParams,
            isEvolution: isEvolution,
            isJogress: isJogress,
            digiXrosCount: _digiXrosCount,
            assemblyCount: _assemblyCount,
            cardEffect: CardEffect);

        #region "When permanents are played" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(
            hashtable: effectHashtable,
            timing: EffectTiming.OnEnterFieldAnyone,
            cardEffectCondition: CardEffectCondition));

        #endregion
    }
}

#endregion

#region Use option

public class UseOptionClass
{
    public UseOptionClass(List<CardSource> cardSources, Hashtable hashtable, SelectCardEffect.Root root)
    {
        if (cardSources != null)
        {
            _cardSources = cardSources.Filter(cardSource => cardSource != null).Clone();
        }

        _hashtable = hashtable;
        _root = root;
    }

    List<CardSource> _cardSources = new List<CardSource>();
    SelectCardEffect.Root _root = SelectCardEffect.Root.None;
    Hashtable _hashtable = null;
    public bool _showEffect = false;

    public IEnumerator UseOption()
    {
        ICardEffect CardEffect = CardEffectCommons.GetCardEffectFromHashtable(_hashtable);

        foreach (CardSource card in _cardSources)
        {
            if (_showEffect)
            {
                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().DeleteHandCardEffectCoroutine(card));

                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowUseHandCardEffect_PlayCard(card));

                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().MoveToExecuteCardEffect(card));
            }

            PlayLog.OnAddLog?.Invoke($"\nPlay Option:\n{card.BaseENGCardNameFromEntity}({card.CardID})\n");

            card.Init();

            card.SetFace();

            int cost = card.GetCostItself;

            //Remove from all areas
            yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveFromAllArea(card));

            yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddExecutingCard(card));

            yield return ContinuousController.instance.StartCoroutine(card.Owner.brainStormObject.BrainStormCoroutine(card));

            CardEffectCommons.EnforceLocationCheck();//Check if using an option is removing a card from location of pending effect

            #region Set HashTable

            Hashtable hashtable = new Hashtable()
        {
            {"Card", card},
            {"Root", _root},
            {"Cost", cost},
        };

            #endregion

            #region "When option is used" effect

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(hashtable, EffectTiming.OnUseOption));

            yield return ContinuousController.instance.StartCoroutine(AutoProcessing.ActivateBackgroundEffects(hashtable, EffectTiming.OnUseOption));

            #endregion

            #region effect process of option card

            foreach (ICardEffect cardEffect in card.EffectList(EffectTiming.OptionSkill))
            {
                if (cardEffect is ActivateICardEffect)
                {
                    if (cardEffect.CanUse(hashtable))
                    {
                        cardEffect.SetIsOptionEffect(true);
                        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.ActivateEffectProcess(
                                                    cardEffect,
                                                    hashtable));
                    }
                }
            }

            #endregion

            if (card.Owner.ExecutingCards.Contains(card))
            {
                List<OptionResolutionClass> optionResolutionEffects = new List<OptionResolutionClass>();
                foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
                {
                    #region Effects of permanents in play
                    foreach (Permanent permanent in player.GetFieldPermanents())
                    {
                        foreach (ICardEffect cardEffect in permanent.EffectList(EffectTiming.None))
                        {
                            if (cardEffect is OptionResolutionClass)
                            {
                                if (cardEffect.CanUse(null))
                                {
                                    optionResolutionEffects.Add((OptionResolutionClass)cardEffect);
                                }
                            }
                        }
                    }
                    #endregion

                    #region Effects on the Player
                    foreach (ICardEffect cardEffect in player.EffectList(EffectTiming.None))
                    {
                        if (cardEffect is OptionResolutionClass)
                        {
                            if (cardEffect.CanUse(null))
                            {
                                optionResolutionEffects.Add((OptionResolutionClass)cardEffect);
                            }
                        }
                    }
                    #endregion
                }

                #region effects of the card itself
                foreach (ICardEffect cardEffect in card.EffectList(EffectTiming.None))
                {
                    if (cardEffect is OptionResolutionClass)
                    {
                        if (cardEffect.CanUse(null))
                        {
                            optionResolutionEffects.Add((OptionResolutionClass)cardEffect);
                        }
                    }
                }
                #endregion

                while (card.Owner.ExecutingCards.Contains(card))
                {
                    List<OptionResolutionClass> possibleEffects = optionResolutionEffects.Filter(effect => effect.CanResolve(card));
                    if (possibleEffects.Count() == 0)
                    {
                        break;
                    }
                    else if (possibleEffects.Count() == 1)
                    {
                        OptionResolutionClass currentEffect = possibleEffects[0];
                        if (currentEffect != null) yield return ContinuousController.instance.StartCoroutine(currentEffect.Resolve(card));
                        optionResolutionEffects.Remove(currentEffect);
                    }
                    else
                    {
                        List<SkillInfo> skillInfos = possibleEffects.Map(effect => new SkillInfo(effect, null, EffectTiming.None));
                        List<CardSource> rootCardSources = skillInfos.Map(skillInfo => skillInfo.CardEffect.EffectSourceCard);

                        int skillIndex = -1;

                        yield return ContinuousController.instance.StartCoroutine(GManager.instance.selectCardPanel.OpenSelectCardPanel(
                                Message: "Option has multiple resolutions instead of going to trash.\nChoose which to process.",
                                RootCardSources: rootCardSources,
                                _CanTargetCondition: _ => true,
                                _CanTargetCondition_ByPreSelecetedList: null,
                                _CanEndSelectCondition: null,
                                _MaxCount: 1,
                                _CanEndNotMax: false,
                                _CanNoSelect: () => false,
                                CanLookReverseCard: true,
                                skillInfos: skillInfos,
                                root: SelectCardEffect.Root.None));

                        if (GManager.instance.selectCardPanel.SelectedIndex.Count > 0)
                        {
                            skillIndex = GManager.instance.selectCardPanel.SelectedIndex[0];
                        }

                        if (skillIndex >= 0)
                        {
                            OptionResolutionClass currentEffect = possibleEffects[skillIndex];
                            if (currentEffect != null) yield return ContinuousController.instance.StartCoroutine(currentEffect.Resolve(card));
                            optionResolutionEffects.Remove(currentEffect);
                        }
                        else
                        {
                            break; // Should not happen, unless we later allow denying all by no select
                        }
                    }
                }
            }

            if (card.Owner.ExecutingCards.Contains(card))
            {
                yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddTrashCard(card));
            }

            yield return ContinuousController.instance.StartCoroutine(card.Owner.brainStormObject.CloseBrainstrorm(card));

        }
    }
}

#endregion

#region Draw cards

public class DrawClass
{
    public DrawClass(Player player, int drawCount, ICardEffect cardEffect)
    {
        _player = player;
        _drawCount = drawCount;
        _cardEffect = cardEffect;
    }

    Player _player = null;
    int _drawCount = 0;
    ICardEffect _cardEffect = null;

    public IEnumerator Draw()
    {
        if (_drawCount <= 0) yield break;
        if (!_player.LibraryCards.Any(cardSource => !cardSource.IsBeingRevealed)) yield break;

        List<CardSource> DrawCards = new List<CardSource>();

        for (int i = 0; i < _drawCount; i++)
        {
            List<CardSource> drawableCards = _player.LibraryCards.Filter(cardSource => !cardSource.IsBeingRevealed);

            if (drawableCards.Count > 0)
            {
                CardSource DrawCard = drawableCards[0];

                yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveFromAllArea(DrawCard));

                DrawCards.Add(DrawCard);
            }
        }

        yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddHandCards(DrawCards, true, _cardEffect));

        #region add log

        if (DrawCards.Count >= 1)
        {
            PlayLog.OnAddLog?.Invoke($"\nDraw {DrawCards.Count} card{Utils.PluralFormSuffix(DrawCards.Count)}\n{_player.PlayerName}\n");
        }

        #endregion

        #region "When draw cards" effect

        if (DrawCards.Count >= 1)
        {
            #region Hashtable setting

            Hashtable _hashtable = new Hashtable()
            {
                {"Player", _player},
                {"CardEffect", _cardEffect}
            };

            #endregion

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(_hashtable, EffectTiming.OnDraw));
        }

        #endregion
    }
}

#endregion

#region Trash cards from deck too

public class IAddTrashCardsFromLibraryTop
{
    private static WaitForSeconds _waitForSeconds0_06 = new WaitForSeconds(0.06f);

    public IAddTrashCardsFromLibraryTop(int addTrashCount, Player player, ICardEffect cardEffect)
    {
        _addTrashCount = addTrashCount;
        _player = player;
        _cardEffect = cardEffect;
    }

    public void SetNotShowCards()
    {
        _notShowCards = true;
    }

    int _addTrashCount;
    Player _player;
    public List<CardSource> discardedCards = new List<CardSource>();
    ICardEffect _cardEffect { get; set; } = null;
    bool _notShowCards = false;

    public IEnumerator AddTrashCardsFromLibraryTop()
    {
        if (_addTrashCount <= 0) yield break;
        if (_player.LibraryCards.Count == 0) yield break;

        string log = "";

        log += $"\nTrash cards from deck :";

        for (int i = 0; i < _addTrashCount; i++)
        {
            if (_player.LibraryCards.Count > i)
            {
                CardSource DiscardCard = _player.LibraryCards[i];

                discardedCards.Add(DiscardCard);

                log += $"\n{DiscardCard.BaseENGCardNameFromEntity}({DiscardCard.CardID})";
            }
        }

        if (discardedCards.Count >= 1)
        {
            if (!_notShowCards)
            {
                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(discardedCards, "Discarded Cards", true, true));
            }
        }

        yield return ContinuousController.instance.StartCoroutine(new ITrashDeckCards(discardedCards, _cardEffect).TrashDeckCards());

        if (discardedCards.Count >= 1)
        {
            for (int i = 0; i < discardedCards.Count; i++)
            {
                ContinuousController.instance.PlaySE(GManager.instance.DrawSE);
                yield return _waitForSeconds0_06;
            }

            log += "\n";

            PlayLog.OnAddLog?.Invoke(log);
        }
    }
}

#endregion

#region Add security from deck top

public class IAddSecurityFromLibrary
{
    public IAddSecurityFromLibrary(Player player, int addLifeCount)
    {
        _player = player;
        _addSecurityCount = addLifeCount;
    }

    Player _player = null;
    int _addSecurityCount = 0;

    public IEnumerator AddSecurity()
    {
        int count = 0;

        for (int i = 0; i < _addSecurityCount; i++)
        {
            if (_player.LibraryCards.Count > 0)
            {
                CardSource StockCard = _player.LibraryCards[0];

                yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddSecurityCard(StockCard, useEffect: (i == 0)));

                count++;
            }
        }

        if (count > 0)
        {
            string log = "";

            log += $"\nAdd {count} cards to security:{_player.PlayerName}";

            log += "\n";

            PlayLog.OnAddLog?.Invoke(log);
        }
    }
}

#endregion

#region Recovery

public class IRecovery
{
    public IRecovery(Player player, int AddLifeCount, ICardEffect cardEffect)
    {
        _player = player;
        _addLifeCount = AddLifeCount;
        _cardEffect = cardEffect;
    }

    Player _player = null;
    int _addLifeCount = 0;
    ICardEffect _cardEffect = null;

    public IEnumerator Recovery()
    {
        if (_player.LibraryCards.Count == 0) yield break;
        if (_addLifeCount <= 0) yield break;
        if (!_player.CanAddSecurity(_cardEffect)) yield break;

        yield return ContinuousController.instance.StartCoroutine(new IAddSecurityFromLibrary(_player, _addLifeCount).AddSecurity());

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().CreateRecoveryEffect(_player));
    }
}

#endregion

#region Digi-Burst

public class IDigiBurst
{
    public IDigiBurst(Permanent permanent, int DigiBurstCount, ICardEffect cardEffect)
    {
        _permanent = permanent;
        _digiBurstCount = DigiBurstCount;
        _cardEffect = cardEffect;
    }

    Permanent _permanent = null;
    int _digiBurstCount = 0;
    ICardEffect _cardEffect = null;
    bool _upToMaxCount = false;

    public List<CardSource> discardedCards = new List<CardSource>();

    public void SetUpToMaxCount()
    {
        _upToMaxCount = true;
    }

    public bool CanDigiBurst()
    {
        if (_permanent != null)
        {
            if (_permanent.TopCard != null)
            {
                if (_permanent.ImmuneFromStackTrashing(_cardEffect)) return false;

                if (_upToMaxCount)
                {
                    if (_permanent.DigivolutionCards.Some((cardSource) => !cardSource.CanNotTrashFromDigivolutionCards(_cardEffect)))
                    {
                        return true;
                    }
                }
                else
                {
                    if (_permanent.DigivolutionCards.Count((cardSource) => !cardSource.CanNotTrashFromDigivolutionCards(_cardEffect)) >= _digiBurstCount)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    public IEnumerator DigiBurst()
    {
        if (CanDigiBurst())
        {
            discardedCards = new List<CardSource>();

            List<CardSource> selectedCards = new List<CardSource>();

            SelectCardEffect selectCardEffect = GManager.instance.GetComponent<SelectCardEffect>();

            selectCardEffect.SetUp(
                        canTargetCondition: (cardSource) => !cardSource.CanNotTrashFromDigivolutionCards(_cardEffect),
                        canTargetCondition_ByPreSelecetedList: null,
                        canEndSelectCondition: CanEndSelectCondition,
                        canNoSelect: () => false,
                        selectCardCoroutine: SelectCardCoroutine,
                        afterSelectCardCoroutine: null,
                        message: "Select digivolution cards to discard.",
                        maxCount: _digiBurstCount,
                        canEndNotMax: _upToMaxCount,
                        isShowOpponent: true,
                        mode: SelectCardEffect.Mode.Custom,
                        root: SelectCardEffect.Root.Custom,
                        customRootCardList: _permanent.DigivolutionCards,
                        canLookReverseCard: true,
                        selectPlayer: _permanent.TopCard.Owner,
                        cardEffect: null);

            selectCardEffect.SetUseFaceDown();

            selectCardEffect.SetUpCustomMessage("Select digivolution cards to discard.", "The opponent is selecting digivolution cards to discard.");

            yield return ContinuousController.instance.StartCoroutine(selectCardEffect.Activate());

            bool CanEndSelectCondition(List<CardSource> cardSources)
            {
                if (CardEffectCommons.HasNoElement(cardSources))
                {
                    return false;
                }

                return true;
            }

            IEnumerator SelectCardCoroutine(CardSource cardSource)
            {
                selectedCards.Add(cardSource);

                yield return null;
            }

            if (selectedCards.Count >= 1)
            {
                #region "When use Digi-Burst" effect

                #region Hashtable setting

                Hashtable hashtable = new Hashtable()
                {
                    {"Permanent", _permanent},
                    {"CardEffect", _cardEffect},
                };

                #endregion

                yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(hashtable, EffectTiming.OnUseDigiburst));

                #endregion

                // trash digivolution cards
                yield return ContinuousController.instance.StartCoroutine(new ITrashDigivolutionCards(_permanent, selectedCards, _cardEffect).TrashDigivolutionCards());

                foreach (CardSource cardSource in selectedCards)
                {
                    discardedCards.Add(cardSource);
                }

                #region add log

                if (selectedCards.Count >= 1)
                {
                    string log = "";

                    log += $"\nDigiburst :";

                    foreach (CardSource cardSource in selectedCards)
                    {
                        if (cardSource != null)
                        {
                            log += $"\n{cardSource.BaseENGCardNameFromEntity}({cardSource.CardID})";
                        }
                    }

                    log += "\n";

                    PlayLog.OnAddLog?.Invoke(log);
                }

                #endregion
            }
        }
    }
}

#endregion

#region Place permanents to deck bottom

public class DeckBottomBounceClass
{
    public DeckBottomBounceClass(List<Permanent> deckBounceTargetPermanents, Hashtable hashtable)
    {
        _deckBounceTargetPermanents = deckBounceTargetPermanents.Clone();

        _hashtable = hashtable;
    }

    public void SetNotShowCards()
    {
        _notShowCards = true;
    }

    public bool IsDeckBounced(Permanent permanent)
    {
        return DeckBouncedPermanents.Contains(permanent);
    }

    List<Permanent> _deckBounceTargetPermanents = new List<Permanent>();
    public List<Permanent> DeckBouncedPermanents { get; private set; } = new List<Permanent>();
    Hashtable _hashtable = new Hashtable();
    bool _notShowCards = false;

    public IEnumerator DeckBounce()
    {
        if (_deckBounceTargetPermanents == null) yield break;

        ICardEffect cardEffect = CardEffectCommons.GetCardEffectFromHashtable(_hashtable);

        _deckBounceTargetPermanents = _deckBounceTargetPermanents.Filter(permanent =>
        permanent != null
        && permanent.TopCard != null
        && (cardEffect == null ||
        (!permanent.TopCard.CanNotBeAffected(cardEffect)
        && !permanent.CannotReturnToLibrary(cardEffect)
        && permanent.CanBeRemoved())));

        if (_deckBounceTargetPermanents.Count == 0) yield break;

        _deckBounceTargetPermanents.ForEach(permanent => permanent.willBeRemoveField = true);

        #region cut in effect

        // "When permanents would return to deck" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(
            CardEffectCommons.WhenPermanentWouldRemoveFieldCheckHashtable(
                _deckBounceTargetPermanents,
                cardEffect,
                null
            ),
            EffectTiming.WhenReturntoLibraryAnyone));

        // "When permanents would remove field" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(
            CardEffectCommons.WhenPermanentWouldRemoveFieldCheckHashtable(
                _deckBounceTargetPermanents,
                cardEffect,
                null
            ),
            EffectTiming.WhenRemoveField));

        if (GManager.instance.autoProcessing_CutIn.HasAwaitingActivateEffects())
        {
            foreach (Permanent permanent in _deckBounceTargetPermanents)
            {
                permanent.ShowDeckBounceEffect();
            }

            // cut in effect process
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(false, null));

            foreach (Permanent permanent in _deckBounceTargetPermanents)
            {
                permanent.HideDeckBounceEffect();
            }
        }

        #endregion

        // fix deck bounce target permanents
        List<Permanent> deckBounceTargetPermanents_Fixed = _deckBounceTargetPermanents.Filter(permanent =>
        permanent != null
        && permanent.TopCard != null
        && permanent.willBeRemoveField);

        #region show cards

        List<CardSource> returnedCards = deckBounceTargetPermanents_Fixed.Map(permanent => permanent.TopCard);

        if (!_notShowCards)
        {
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(returnedCards, "Deck bottom cards", true, true));
        }

        #endregion

        #region "When permanents leave the battle area" effect

        if (deckBounceTargetPermanents_Fixed.Count > 0) yield return ContinuousController.instance.StartCoroutine(
            GManager.instance.autoProcessing.StackSkillInfos(
                CardEffectCommons.OnDeletionHashtable(
                    deckBounceTargetPermanents_Fixed,
                    cardEffect,
                    null,
                    false
                ),
                EffectTiming.OnLeaveFieldAnyone));

        #endregion

        #region

        List<CardSource> deckBottomCards = new List<CardSource>();

        foreach (Permanent permanent in deckBounceTargetPermanents_Fixed)
        {
            #region recoed used effect

            if (permanent.TopCard != null)
            {
                permanent.LibraryBounceEffect = cardEffect;
            }

            #endregion

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().DeckBounceEffect(permanent));

            yield return ContinuousController.instance.StartCoroutine(permanent.DiscardEvoRoots());

            CardSource topCard = permanent.TopCard;

            yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveField(permanent));

            deckBottomCards.Add(topCard);

            DeckBouncedPermanents.Add(permanent);
        }

        yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddLibraryBottomCards(deckBottomCards, cardEffect: cardEffect));

        #endregion

        #region off icon

        foreach (Permanent permanent in _deckBounceTargetPermanents)
        {
            if (permanent != null)
            {
                if (permanent.TopCard != null)
                {
                    permanent.willBeRemoveField = false;
                }
            }
        }

        #endregion
    }
}

#endregion

#region Place permanents to deck top

public class DeckTopBounceClass
{
    public DeckTopBounceClass(List<Permanent> deckBounceTargetPermanents, Hashtable hashtable)
    {
        _deckBounceTargetPermanents = deckBounceTargetPermanents.Clone();

        _hashtable = hashtable;
    }

    public void SetNotShowCards()
    {
        _notShowCards = true;
    }

    public bool IsDeckBounced(Permanent permanent)
    {
        return DeckBouncedPermanents.Contains(permanent);
    }

    List<Permanent> _deckBounceTargetPermanents = new List<Permanent>();
    public List<Permanent> DeckBouncedPermanents { get; private set; } = new List<Permanent>();
    Hashtable _hashtable = new Hashtable();
    bool _notShowCards = false;

    public IEnumerator DeckBounce()
    {
        if (_deckBounceTargetPermanents == null) yield break;

        ICardEffect cardEffect = CardEffectCommons.GetCardEffectFromHashtable(_hashtable);

        _deckBounceTargetPermanents = _deckBounceTargetPermanents.Filter(permanent =>
        permanent != null
        && permanent.TopCard != null
        && (cardEffect == null ||
        (!permanent.TopCard.CanNotBeAffected(cardEffect)
        && !permanent.CannotReturnToLibrary(cardEffect)
        && permanent.CanBeRemoved())));

        if (_deckBounceTargetPermanents.Count == 0) yield break;

        _deckBounceTargetPermanents.ForEach(permanent => permanent.willBeRemoveField = true);

        #region cut in effect

        // "When permanents would return to deck" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(
            CardEffectCommons.WhenPermanentWouldRemoveFieldCheckHashtable(
                _deckBounceTargetPermanents,
                cardEffect,
                null
            ),
            EffectTiming.WhenReturntoLibraryAnyone));

        // "When permanents would remove field" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(
            CardEffectCommons.WhenPermanentWouldRemoveFieldCheckHashtable(
                _deckBounceTargetPermanents,
                cardEffect,
                null
            ),
            EffectTiming.WhenRemoveField));

        if (GManager.instance.autoProcessing_CutIn.HasAwaitingActivateEffects())
        {
            foreach (Permanent permanent in _deckBounceTargetPermanents)
            {
                permanent.ShowDeckBounceEffect();
            }

            // cut in effect process
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(false, null));

            foreach (Permanent permanent in _deckBounceTargetPermanents)
            {
                permanent.HideDeckBounceEffect();
            }
        }

        #endregion

        // fix deck bounce target permanents
        List<Permanent> deckBounceTargetPermanents_Fixed = _deckBounceTargetPermanents.Filter(permanent =>
        permanent != null
        && permanent.TopCard != null
        && permanent.willBeRemoveField);

        #region show cards

        List<CardSource> returnedCards = deckBounceTargetPermanents_Fixed.Map(permanent => permanent.TopCard);

        if (!_notShowCards)
        {
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(returnedCards, "Deck bottom cards", true, true));
        }

        #endregion

        #region "When permanents leave the battle area" effect

        if (deckBounceTargetPermanents_Fixed.Count > 0) yield return ContinuousController.instance.StartCoroutine(
            GManager.instance.autoProcessing.StackSkillInfos(
                CardEffectCommons.OnDeletionHashtable(
                    deckBounceTargetPermanents_Fixed,
                    cardEffect,
                    null,
                    false
                ),
                EffectTiming.OnLeaveFieldAnyone));

        #endregion

        #region

        List<CardSource> deckTopCards = new List<CardSource>();

        foreach (Permanent permanent in deckBounceTargetPermanents_Fixed)
        {
            #region recoed used effect

            if (permanent.TopCard != null)
            {
                permanent.LibraryBounceEffect = cardEffect;
            }

            #endregion

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().DeckBounceEffect(permanent));

            yield return ContinuousController.instance.StartCoroutine(permanent.DiscardEvoRoots());

            CardSource topCard = permanent.TopCard;

            yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveField(permanent));

            deckTopCards.Add(topCard);

            DeckBouncedPermanents.Add(permanent);
        }

        yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddLibraryTopCards(deckTopCards, cardEffect: cardEffect));

        #endregion

        #region off icon

        foreach (Permanent permanent in _deckBounceTargetPermanents)
        {
            if (permanent != null)
            {
                if (permanent.TopCard != null)
                {
                    permanent.willBeRemoveField = false;
                }
            }
        }

        #endregion
    }
}

#endregion

#region Return permanent to hand

public class HandBounceClaass
{
    public HandBounceClaass(List<Permanent> bounceTargetPermanents, Hashtable hashtable)
    {
        _bounceTargetPermanents = bounceTargetPermanents.Clone().Filter(CardEffectCommons.IsPermanentExistsOnBattleArea);

        _hashtable = hashtable;
    }

    public bool IsBounced(Permanent permanent)
    {
        return BouncedPermanents.Contains(permanent);
    }

    List<Permanent> _bounceTargetPermanents = new List<Permanent>();
    public List<Permanent> BouncedPermanents { get; private set; } = new List<Permanent>();
    Hashtable _hashtable = new Hashtable();
    bool _notShowCards = false;

    public IEnumerator Bounce()
    {
        if (_bounceTargetPermanents == null) yield break;

        ICardEffect cardEffect = CardEffectCommons.GetCardEffectFromHashtable(_hashtable);

        _bounceTargetPermanents = _bounceTargetPermanents.Filter(permanent =>
        permanent != null
        && permanent.TopCard != null
        && (cardEffect == null ||
        (!permanent.TopCard.CanNotBeAffected(cardEffect)
        && !permanent.CannotReturnToHand(cardEffect)
        && permanent.CanBeRemoved())));

        if (_bounceTargetPermanents.Count == 0) yield break;

        _bounceTargetPermanents.ForEach(permanent => permanent.willBeRemoveField = true);

        #region cut in effect

        // "When permanents would return to hand" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(
            CardEffectCommons.WhenPermanentWouldRemoveFieldCheckHashtable(
                _bounceTargetPermanents,
                cardEffect,
                null
            ),
            EffectTiming.WhenReturntoHandAnyone));

        // "When permanents would remove field" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(
            CardEffectCommons.WhenPermanentWouldRemoveFieldCheckHashtable(
                _bounceTargetPermanents,
                cardEffect,
                null
            ),
            EffectTiming.WhenRemoveField));

        if (GManager.instance.autoProcessing_CutIn.HasAwaitingActivateEffects())
        {
            foreach (Permanent permanent in _bounceTargetPermanents)
            {
                permanent.ShowHandBounceEffect();
            }

            // shrink security Digimon display
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.ShrinkSecurityDigimonDisplay());

            // cut in effect process
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(false, null));

            foreach (Permanent permanent in _bounceTargetPermanents)
            {
                permanent.HideHandBounceEffect();
            }
        }

        #endregion

        // fix bounce target permanents
        List<Permanent> bounceTargetPermanents_Fixed = _bounceTargetPermanents.Filter(permanent =>
        permanent != null
        && permanent.TopCard != null
        && permanent.willBeRemoveField);

        #region "When permanents returned to hand" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing
            .StackSkillInfos(CardEffectCommons.OnDeletionHashtable(
                bounceTargetPermanents_Fixed,
                cardEffect,
                null,
                false
                ),
                EffectTiming.OnPermamemtReturnedToHand));

        #endregion

        #region "When permanents leave the battle area" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(
            CardEffectCommons.OnDeletionHashtable(
                bounceTargetPermanents_Fixed,
                cardEffect,
                null,
                false
            ),
            EffectTiming.OnLeaveFieldAnyone));

        #endregion

        #region record parameter just before bounce

        foreach (Permanent permanent in bounceTargetPermanents_Fixed)
        {
            permanent.DPJustBeforeRemoveField = permanent.DP;

            if (permanent.TopCard.HasLevel)
            {
                permanent.LevelJustBeforeRemoveField = permanent.Level;
            }

            if (permanent.TopCard.HasPlayCost)
            {
                permanent.CostJustBeforeRemoveField = permanent.TopCard.GetCostItself;
            }

            permanent.CardNamesJustBeforeRemoveField = new List<string>(permanent.TopCard.CardNames);
            permanent.CardTraitsJustBeforeRemoveField = new List<string>(permanent.TopCard.CardTraits);

            foreach (CardSource cardSource in permanent.cardSources)
            {
                cardSource.PermanentJustBeforeRemoveField = permanent;
            }
        }

        #endregion

        #region add log

        if (bounceTargetPermanents_Fixed.Count >= 1)
        {
            string log = "";

            log += $"\nReturn to hand:";

            foreach (Permanent permanent in bounceTargetPermanents_Fixed)
            {
                log += $"\n{permanent.TopCard.BaseENGCardNameFromEntity}({permanent.TopCard.CardID})";
            }

            log += "\n";

            PlayLog.OnAddLog?.Invoke(log);
        }

        #endregion

        #region show cards

        List<CardSource> returnedCards = bounceTargetPermanents_Fixed.Map(permanent => permanent.TopCard);

        if (!_notShowCards)
        {
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(returnedCards, "Cards returned to hand", true, true));
        }

        #endregion

        #region return permanent cards to hand

        List<CardSource> handCards = new List<CardSource>();

        foreach (Permanent permanent in bounceTargetPermanents_Fixed)
        {
            #region record used effect

            if (permanent.TopCard != null)
            {
                permanent.HandBounceEffect = cardEffect;
            }

            #endregion

            // record whether to return to hand by Burst Digivolution
            permanent.IsReturnedToHandByBurstDigivolution = CardEffectCommons.IsBurst(_hashtable);

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().BounceEffect(permanent, !permanent.IsReturnedToHandByBurstDigivolution));

            yield return ContinuousController.instance.StartCoroutine(permanent.DiscardEvoRoots());

            CardSource topCard = permanent.TopCard;

            yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveField(permanent));

            yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveFromAllArea(topCard));

            if (!topCard.IsDigiEgg)
            {
                handCards.Add(topCard);

                BouncedPermanents.Add(permanent);
            }
            else
            {
                yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddLibraryBottomCards(new List<CardSource>() { topCard }, cardEffect: cardEffect));
            }
        }

        yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddHandCards(handCards, false, cardEffect));

        #endregion

        #region hide icon

        foreach (Permanent permanent in _bounceTargetPermanents)
        {
            if (permanent != null)
            {
                if (permanent.TopCard != null)
                {
                    permanent.willBeRemoveField = false;
                }
            }
        }

        #endregion
    }
}

#endregion

#region Place permanent to another permanent's digivolution cards

public class IPlacePermanentToDigivolutionCards
{
    public IPlacePermanentToDigivolutionCards(
        List<Permanent[]> permanentArrays,
        bool toTop,
        ICardEffect cardEffect,
        bool skipEffectAndActivateSkill = false,
        bool isDigixros = false)
    {
        permanentArrays.Clone().ForEach(permanentArray => _permanentArrays.Add(permanentArray.CloneArray()));
        _toTop = toTop;
        _cardEffect = cardEffect;
        _skipEffectAndActivateSkill = skipEffectAndActivateSkill;
        _isDigixros = isDigixros;
    }

    public void SetNotShowCards()
    {
        _notShowCards = true;
    }

    List<Permanent[]> _permanentArrays = new List<Permanent[]>();
    ICardEffect _cardEffect = null;
    bool _toTop = false;
    bool _notShowCards = false;
    bool _skipEffectAndActivateSkill = false;
    bool _isDigixros = false;
    public bool Placed { get; private set; } = false;

    public IEnumerator PlacePermanentToDigivolutionCards()
    {
        if (_permanentArrays.Count == 0)
        {
            yield break;
        }

        List<CardSource> addedDigivolutionCards = new List<CardSource>();

        List<Permanent> removeFieldPermanents = new List<Permanent>();

        foreach (Permanent[] permanentArray in _permanentArrays)
        {
            if (permanentArray.Length == 2)
            {
                Permanent DigivolutionPermanent = permanentArray[0];
                Permanent getDigivolutionPermanent = permanentArray[1];

                if (DigivolutionPermanent != null && getDigivolutionPermanent != null)
                {
                    if (DigivolutionPermanent.TopCard != null && getDigivolutionPermanent.TopCard != null && !getDigivolutionPermanent.IsToken)
                    {
                        if (_cardEffect != null)
                        {
                            if (DigivolutionPermanent.TopCard.CanNotBeAffected(_cardEffect) || getDigivolutionPermanent.TopCard.CanNotBeAffected(_cardEffect))
                            {
                                continue;
                            }
                        }

                        removeFieldPermanents.Add(DigivolutionPermanent);
                    }
                }
            }
        }

        foreach (Permanent permanent in removeFieldPermanents)
        {
            permanent.willBeRemoveField = true;
        }

        if (removeFieldPermanents.Count == 0)
        {
            yield break;
        }

        #region

        List<SkillInfo> skillInfos = new List<SkillInfo>();

        Hashtable hashtable1 =
        CardEffectCommons.WhenPermanentWouldRemoveFieldCheckHashtable(
                removeFieldPermanents,
                _cardEffect,
                null,
                _isDigixros);

        #region  "When permanents would remove field" effect

        foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
        {
            #region permanents' effects

            foreach (Permanent permanent1 in player.GetFieldPermanents())
            {
                foreach (ICardEffect cardEffect in permanent1.EffectList(EffectTiming.WhenRemoveField))
                {
                    if (cardEffect is ActivateICardEffect)
                    {
                        if (cardEffect.CanTrigger(hashtable1))
                        {
                            skillInfos.Add(new SkillInfo(cardEffect, hashtable1, EffectTiming.WhenRemoveField));
                        }
                    }
                }
            }

            #endregion

            #region players' effects

            foreach (ICardEffect cardEffect in player.EffectList(EffectTiming.WhenRemoveField))
            {
                if (cardEffect is ActivateICardEffect)
                {
                    if (cardEffect.CanTrigger(hashtable1))
                    {
                        skillInfos.Add(new SkillInfo(cardEffect, hashtable1, EffectTiming.WhenRemoveField));
                    }
                }
            }

            #endregion
        }

        #endregion

        if (skillInfos.Count >= 1)
        {
            foreach (SkillInfo skillInfo in skillInfos)
            {
                GManager.instance.autoProcessing_CutIn.PutStackedSkill(skillInfo);
            }

            bool showEffect()
            {
                if (skillInfos.Count >= 2)
                {
                    return true;
                }
                else if (skillInfos.Count == 1)
                {
                    if (skillInfos[0].CardEffect.CanActivate(skillInfos[0].Hashtable))
                    {
                        return true;
                    }
                }

                return false;
            }

            if (showEffect())
            {
                foreach (Permanent Permanent in removeFieldPermanents)
                {
                    if (Permanent != null)
                    {
                        if (Permanent.TopCard != null)
                        {
                            if (Permanent.willBeRemoveField)
                            {
                                if (Permanent.ShowingPermanentCard != null)
                                {
                                    if (Permanent.ShowingPermanentCard.WillRemoveFieldObject != null)
                                    {
                                        Permanent.ShowingPermanentCard.WillRemoveFieldObject.transform.parent.gameObject.SetActive(true);
                                        Permanent.ShowingPermanentCard.WillRemoveFieldObject.SetActive(true);
                                    }
                                }
                            }
                        }
                    }
                }

                #region shrink security Digimon display

                if (GManager.instance.attackProcess.IsAttacking)
                {
                    if (GManager.instance.attackProcess.SecurityDigimon != null)
                    {
                        if (GManager.instance.GetComponent<Effects>().ShowUseHandCard.gameObject.activeSelf && GManager.instance.GetComponent<Effects>().ShowUseHandCard.cardSource == GManager.instance.attackProcess.SecurityDigimon)
                        {
                            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().MoveToExecuteCardEffect(GManager.instance.attackProcess.SecurityDigimon));
                            yield return ContinuousController.instance.StartCoroutine(GManager.instance.attackProcess.SecurityDigimon.Owner.brainStormObject.BrainStormCoroutine(GManager.instance.attackProcess.SecurityDigimon));
                        }
                    }
                }

                #endregion
            }

            // cut in effect process
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(false, null));

            foreach (Permanent Permanent in removeFieldPermanents)
            {
                if (Permanent != null)
                {
                    if (Permanent.TopCard != null)
                    {
                        if (Permanent.ShowingPermanentCard != null)
                        {
                            if (Permanent.ShowingPermanentCard.WillRemoveFieldObject != null)
                            {
                                Permanent.ShowingPermanentCard.WillRemoveFieldObject.SetActive(false);
                            }
                        }
                    }
                }
            }
        }

        #endregion

        foreach (Permanent[] permanentArray in _permanentArrays)
        {
            if (permanentArray.Length == 2)
            {
                Permanent DigivolutionPermanent = permanentArray[0];
                Permanent getDigivolutionPermanent = permanentArray[1];

                if (DigivolutionPermanent != null && getDigivolutionPermanent != null)
                {
                    if (DigivolutionPermanent.TopCard != null
                        && getDigivolutionPermanent.TopCard != null
                        && !getDigivolutionPermanent.IsToken
                        && DigivolutionPermanent.willBeRemoveField)
                    {
                        #region "When permanents leave the battle area" effect

                        yield return ContinuousController.instance.StartCoroutine(
                            GManager.instance.autoProcessing.StackSkillInfos(
                                CardEffectCommons.OnDeletionHashtable(
                                    new List<Permanent> { DigivolutionPermanent },
                                    _cardEffect,
                                    null,
                                    false
                                ),
                                EffectTiming.OnLeaveFieldAnyone));

                        #endregion

                        // Recheck after interruptive effects.
                        if (DigivolutionPermanent == null
                            || DigivolutionPermanent.TopCard == null
                            || !DigivolutionPermanent.willBeRemoveField)
                        {
                            continue;
                        }

                        bool isToken = DigivolutionPermanent.IsToken;

                        yield return ContinuousController.instance.StartCoroutine(
                            DigivolutionPermanent.DiscardEvoRoots());

                        CardSource cardSource = DigivolutionPermanent.TopCard;

                        #region record used effect

                        if (_cardEffect != null && DigivolutionPermanent.TopCard != null)
                        {
                            DigivolutionPermanent.PlaceOtherPermanentEffect = _cardEffect;
                        }

                        #endregion

                        yield return ContinuousController.instance.StartCoroutine(
                            CardObjectController.RemoveField(
                                DigivolutionPermanent,
                                ignoreOverflow: true));

                        if (isToken)
                        {
                            // Tokens cannot become digivolution cards.
                            // Successful placement only requires leaving the field.
                            if (DigivolutionPermanent.TopCard == null)
                            {
                                Placed = true;
                            }
                        }
                        else
                        {
                            List<CardSource> digivolutionCards = new List<CardSource>() { cardSource };

                            if (_toTop)
                            {
                                yield return ContinuousController.instance.StartCoroutine(
                                    getDigivolutionPermanent.AddDigivolutionCardsTop(
                                        digivolutionCards,
                                        _cardEffect,
                                        _skipEffectAndActivateSkill));
                            }
                            else
                            {
                                yield return ContinuousController.instance.StartCoroutine(
                                    getDigivolutionPermanent.AddDigivolutionCardsBottom(
                                        digivolutionCards,
                                        _cardEffect,
                                        _skipEffectAndActivateSkill));
                            }

                            cardSource.cEntity_EffectController.InitUseCountThisTurn();

                            addedDigivolutionCards.Add(cardSource);

                            Placed = true;
                        }
                    }
                }
            }
        }
        #region add log

        if (addedDigivolutionCards.Count >= 1)
        {
            string log = "";

            log += $"\nPlace in digivolution cards:";

            foreach (CardSource cardSource in addedDigivolutionCards)
            {
                log += $"\n{cardSource.BaseENGCardNameFromEntity}({cardSource.CardID})";
            }

            log += "\n";

            PlayLog.OnAddLog?.Invoke(log);
        }

        #endregion

        #region hide icon

        if (addedDigivolutionCards.Count >= 1)
        {
            if (!_notShowCards)
            {
                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(addedDigivolutionCards, "Digivolution Cards", true, true));
            }
        }

        #endregion
    }
}

#endregion

#region Place permanent to another permanent's Link cards

public class IPlacePermanentToLinkCards
{
    public IPlacePermanentToLinkCards(
        List<Permanent[]> permanentArrays,
        ICardEffect cardEffect,
        bool skipEffectAndActivateSkill = false)
    {
        permanentArrays.Clone().ForEach(permanentArray => _permanentArrays.Add(permanentArray.CloneArray()));
        _cardEffect = cardEffect;
        _skipEffectAndActivateSkill = skipEffectAndActivateSkill;
    }

    public void SetNotShowCards()
    {
        _notShowCards = true;
    }

    List<Permanent[]> _permanentArrays = new List<Permanent[]>();
    ICardEffect _cardEffect = null;
    bool _notShowCards = false;
    bool _skipEffectAndActivateSkill = false;
    public bool Placed { get; private set; } = false;

    public IEnumerator PlacePermanentToLinkCards()
    {
        if (_permanentArrays.Count == 0)
        {
            yield break;
        }

        List<CardSource> addedLinkCards = new List<CardSource>();

        List<Permanent> removeFieldPermanents = new List<Permanent>();

        foreach (Permanent[] permanentArray in _permanentArrays)
        {
            if (permanentArray.Length == 2)
            {
                Permanent LinkedPermanent = permanentArray[0];
                Permanent getLinkPermanent = permanentArray[1];

                if (LinkedPermanent != null && getLinkPermanent != null)
                {
                    if (LinkedPermanent.TopCard != null && getLinkPermanent.TopCard != null && !getLinkPermanent.IsToken)
                    {
                        if (_cardEffect != null)
                        {
                            if (LinkedPermanent.TopCard.CanNotBeAffected(_cardEffect) || getLinkPermanent.TopCard.CanNotBeAffected(_cardEffect))
                            {
                                continue;
                            }
                        }

                        removeFieldPermanents.Add(LinkedPermanent);
                    }
                }
            }
        }

        foreach (Permanent permanent in removeFieldPermanents)
        {
            permanent.willBeRemoveField = true;
        }

        if (removeFieldPermanents.Count == 0)
        {
            yield break;
        }

        #region Cut in Effects

        List<SkillInfo> skillInfos = new List<SkillInfo>();

        Hashtable hashtable1 =
        CardEffectCommons.WhenPermanentWouldRemoveFieldCheckHashtable(
                removeFieldPermanents,
                _cardEffect,
                null);

        #region  "When permanents would remove field" effect

        foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
        {
            #region permanents' effects

            foreach (Permanent permanent1 in player.GetFieldPermanents())
            {
                foreach (ICardEffect cardEffect in permanent1.EffectList(EffectTiming.WhenRemoveField))
                {
                    if (cardEffect is ActivateICardEffect)
                    {
                        if (cardEffect.CanTrigger(hashtable1))
                        {
                            skillInfos.Add(new SkillInfo(cardEffect, hashtable1, EffectTiming.WhenRemoveField));
                        }
                    }
                }
            }

            #endregion

            #region players' effects

            foreach (ICardEffect cardEffect in player.EffectList(EffectTiming.WhenRemoveField))
            {
                if (cardEffect is ActivateICardEffect)
                {
                    if (cardEffect.CanTrigger(hashtable1))
                    {
                        skillInfos.Add(new SkillInfo(cardEffect, hashtable1, EffectTiming.WhenRemoveField));
                    }
                }
            }

            #endregion
        }

        #endregion

        if (skillInfos.Count >= 1)
        {
            foreach (SkillInfo skillInfo in skillInfos)
            {
                GManager.instance.autoProcessing_CutIn.PutStackedSkill(skillInfo);
            }

            bool showEffect()
            {
                if (skillInfos.Count >= 2)
                {
                    return true;
                }
                else if (skillInfos.Count == 1)
                {
                    if (skillInfos[0].CardEffect.CanActivate(skillInfos[0].Hashtable))
                    {
                        return true;
                    }
                }

                return false;
            }

            if (showEffect())
            {
                foreach (Permanent Permanent in removeFieldPermanents)
                {
                    if (Permanent != null)
                    {
                        if (Permanent.TopCard != null)
                        {
                            if (Permanent.willBeRemoveField)
                            {
                                if (Permanent.ShowingPermanentCard != null)
                                {
                                    if (Permanent.ShowingPermanentCard.WillRemoveFieldObject != null)
                                    {
                                        Permanent.ShowingPermanentCard.WillRemoveFieldObject.transform.parent.gameObject.SetActive(true);
                                        Permanent.ShowingPermanentCard.WillRemoveFieldObject.SetActive(true);
                                    }
                                }
                            }
                        }
                    }
                }

                #region shrink security Digimon display

                if (GManager.instance.attackProcess.IsAttacking)
                {
                    if (GManager.instance.attackProcess.SecurityDigimon != null)
                    {
                        if (GManager.instance.GetComponent<Effects>().ShowUseHandCard.gameObject.activeSelf && GManager.instance.GetComponent<Effects>().ShowUseHandCard.cardSource == GManager.instance.attackProcess.SecurityDigimon)
                        {
                            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().MoveToExecuteCardEffect(GManager.instance.attackProcess.SecurityDigimon));
                            yield return ContinuousController.instance.StartCoroutine(GManager.instance.attackProcess.SecurityDigimon.Owner.brainStormObject.BrainStormCoroutine(GManager.instance.attackProcess.SecurityDigimon));
                        }
                    }
                }

                #endregion
            }

            // cut in effect process
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(false, null));

            foreach (Permanent Permanent in removeFieldPermanents)
            {
                if (Permanent != null)
                {
                    if (Permanent.TopCard != null)
                    {
                        if (Permanent.ShowingPermanentCard != null)
                        {
                            if (Permanent.ShowingPermanentCard.WillRemoveFieldObject != null)
                            {
                                Permanent.ShowingPermanentCard.WillRemoveFieldObject.SetActive(false);
                            }
                        }
                    }
                }
            }
        }

        #endregion

        foreach (Permanent[] permanentArray in _permanentArrays)
        {
            if (permanentArray.Length == 2)
            {
                Permanent LinkedPermanent = permanentArray[0];
                Permanent getLinkPermanent = permanentArray[1];

                if (LinkedPermanent != null && getLinkPermanent != null)
                {
                    if (LinkedPermanent.TopCard != null && getLinkPermanent.TopCard != null && !getLinkPermanent.IsToken && LinkedPermanent.willBeRemoveField)
                    {
                        #region "When permanents leave the battle area" effect

                        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(
                            CardEffectCommons.OnDeletionHashtable(
                                new List<Permanent> { LinkedPermanent },
                                _cardEffect,
                                null,
                                false
                            ),
                            EffectTiming.OnLeaveFieldAnyone));

                        #endregion

                        yield return ContinuousController.instance.StartCoroutine(LinkedPermanent.DiscardEvoRoots());

                        CardSource cardSource = LinkedPermanent.TopCard;

                        #region record used effect

                        if (_cardEffect != null)
                        {
                            if (LinkedPermanent.TopCard != null)
                            {
                                LinkedPermanent.PlaceOtherPermanentEffect = _cardEffect;
                            }
                        }

                        #endregion

                        yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveField(
                            LinkedPermanent,
                            ignoreOverflow: true));

                        yield return ContinuousController.instance.StartCoroutine(getLinkPermanent.AddLinkCard(cardSource, _cardEffect));

                        cardSource.cEntity_EffectController.InitUseCountThisTurn();

                        addedLinkCards.Add(cardSource);

                        Placed = true;
                    }
                }
            }
        }

        #region add log

        if (addedLinkCards.Count >= 1)
        {
            string log = "";

            log += $"\nLink cards:";

            foreach (CardSource cardSource in addedLinkCards)
            {
                log += $"\n{cardSource.BaseENGCardNameFromEntity}({cardSource.CardID})";
            }

            log += "\n";

            PlayLog.OnAddLog?.Invoke(log);
        }

        #endregion

        #region hide icon

        if (addedLinkCards.Count >= 1)
        {
            if (!_notShowCards)
            {
                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(addedLinkCards, "Link Cards", true, true));
            }
        }

        #endregion
    }
}

#endregion

#region Link a Card to a Permanent
public class ILinkCard
{
    public ILinkCard(bool payCost, CardSource card, Permanent permanent, ICardEffect cardEffect)
    {
        _payCost = payCost;
        _linkCard = card;
        _permanent = permanent;
        _cardEffect = cardEffect;
    }

    bool _payCost = false;
    CardSource _linkCard = null;
    Permanent _permanent = null;
    ICardEffect _cardEffect = null;
    public bool WasLinked = false;

    public IEnumerator LinkCard()
    {
        if (_linkCard == null) yield break;
        if (_permanent == null || _permanent.TopCard == null) yield break;
        if (_cardEffect == null) yield break;

        #region Trigger When Would Link effects
        SelectCardEffect.Root root;
        if (CardEffectCommons.IsExistOnHand(_linkCard))
            root = SelectCardEffect.Root.Hand;
        else if (CardEffectCommons.IsExistInAnyTrash(_linkCard))
            root = SelectCardEffect.Root.Trash;
        else if (CardEffectCommons.IsExistDigivolutionCards(_linkCard))
            root = SelectCardEffect.Root.DigivolutionCards;
        else if (CardEffectCommons.IsExistLinked(_linkCard))
            root = SelectCardEffect.Root.LinkedCards;
        else
            root = SelectCardEffect.Root.None;

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(
            CardEffectCommons.WouldLinkHashtable(_linkCard, _permanent, root, null),
            EffectTiming.WhenWouldLink));

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(false, null));
        #endregion

        if (_payCost)
        {
            int Cost = _linkCard.GetChangedLinkCost(_permanent, root);

            yield return ContinuousController.instance.StartCoroutine(_linkCard.Owner.AddMemory(-1 * Cost, _cardEffect));
        }

        if (root == SelectCardEffect.Root.None)
            yield return ContinuousController.instance.StartCoroutine(new IPlacePermanentToLinkCards(new List<Permanent[]>() { new Permanent[] { _linkCard.PermanentOfThisCard(), _permanent } }, _cardEffect).PlacePermanentToLinkCards());
        else
            yield return ContinuousController.instance.StartCoroutine(_permanent.AddLinkCard(_linkCard, _cardEffect));

        WasLinked = _permanent.LinkedCards.Contains(_linkCard);

        _linkCard.Owner.UntilCalculateFixedCostEffect = new List<Func<EffectTiming, ICardEffect>>();
    }
}
#endregion

#region Place permanents to security

public class IPutSecurityPermanent
{
    public IPutSecurityPermanent(Permanent permanent, Hashtable hashtable, bool toTop, bool isFaceup = false)
    {
        _permanent = permanent;
        _hashtable = hashtable;
        _toTop = toTop;
        _isFaceup = isFaceup;
    }

    Permanent _permanent = null;
    Hashtable _hashtable = new Hashtable();
    bool _toTop = false;
    bool _isFaceup = false;
    public bool IsPlacedSecurity = false;

    public IEnumerator PutSecurity()
    {
        if (_permanent == null) yield break;
        if (_permanent.TopCard == null) yield break;
        ICardEffect cardEffect = CardEffectCommons.GetCardEffectFromHashtable(_hashtable);

        if (_permanent.TopCard.CanNotBeAffected(cardEffect) || !_permanent.TopCard.Owner.CanAddSecurity(cardEffect)) yield break;
        if (!_permanent.CanBeRemoved()) yield break;

        _permanent.willBeRemoveField = true;

        #region "When permanents would remove field" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(
            CardEffectCommons.WhenPermanentWouldRemoveFieldCheckHashtable(
                new List<Permanent>() { _permanent },
                cardEffect,
                null
            ),
            EffectTiming.WhenRemoveField));

        if (GManager.instance.autoProcessing_CutIn.HasAwaitingActivateEffects())
        {
            _permanent.ShowWillRemoveFieldEffect();

            //effect
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.ShrinkSecurityDigimonDisplay());

            // cut in effect process
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(false, null));

            _permanent.HideWillRemoveFieldEffect();
        }

        #endregion

        CardSource topCard = _permanent.TopCard;

        if (!_permanent.willBeRemoveField)
            yield break;

        if (topCard == null)
            yield break;

        #region add log

        string log = "";
        string fromString = _toTop ? "top" : "bottom";

        log += $"\nPut cards on {fromString} of security:";

        log += $"\n{_permanent.TopCard.BaseENGCardNameFromEntity}({_permanent.TopCard.CardID})";

        log += "\n";

        PlayLog.OnAddLog?.Invoke(log);

        #endregion

        IsPlacedSecurity = true;

        #region show cards

        if (!topCard.IsToken)
        {
            if (_toTop)
            {
                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(new List<CardSource>() { topCard }, "Security Top Card", true, true));
            }
            else
            {
                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(new List<CardSource>() { topCard }, "Security Bottom Card", true, true));
            }
        }

        #endregion

        #region "When permanents leave the battle area" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(
            CardEffectCommons.OnDeletionHashtable(
                new List<Permanent> { _permanent },
                cardEffect,
                null,
                false
            ),
            EffectTiming.OnLeaveFieldAnyone));

        #endregion


        #region place permanent to security

        yield return ContinuousController.instance.StartCoroutine(_permanent.DiscardEvoRoots());
        yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveField(_permanent));

        if (!topCard.IsToken)
        {
            if (!topCard.IsDigiEgg)
            {
                yield return ContinuousController.instance.StartCoroutine(
                    CardObjectController.AddSecurityCard(
                        topCard,
                        toTop: _toTop,
                        faceUp: _isFaceup));
            }
            else
            {
                yield return ContinuousController.instance.StartCoroutine(
                    CardObjectController.AddLibraryBottomCards(
                        new List<CardSource>() { topCard },
                        cardEffect: cardEffect));
            }
        }

        #endregion
    }
}

#endregion

#region Place multiple permanents simultaneously to security

public class IPutMultipleSecurityPermanent
{
    public IPutMultipleSecurityPermanent(List<Permanent> permanents, Hashtable hashtable, bool toTop, bool isFaceup = false)
    {
        _permanents = permanents;
        _hashtable = hashtable;
        _toTop = toTop;
        _isFaceup = isFaceup;
    }

    List<Permanent> _permanents = null;
    Hashtable _hashtable = new Hashtable();
    bool _toTop = false;
    bool _isFaceup = false;
    public List<Permanent> PlacedPermanents { get; private set; } = new List<Permanent>();
    public bool IsPlacedSecurity(Permanent permanent)
    {
        return PlacedPermanents.Contains(permanent);
    }

    public IEnumerator PutSecurity()
    {
        if (_permanents == null) yield break;
        ICardEffect cardEffect = CardEffectCommons.GetCardEffectFromHashtable(_hashtable);

        _permanents = _permanents.Filter(permanent =>
            permanent != null
            && permanent.TopCard != null
            && (cardEffect == null ||
            (!permanent.TopCard.CanNotBeAffected(cardEffect)
            && permanent.CanBeRemoved())));

        if (_permanents.Count == 0) yield break;

        _permanents.ForEach(permanent => permanent.willBeRemoveField = true);

        #region "When permanents would remove field" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(
            CardEffectCommons.WhenPermanentWouldRemoveFieldCheckHashtable(
                _permanents,
                cardEffect,
                null
            ),
            EffectTiming.WhenRemoveField));

        if (GManager.instance.autoProcessing_CutIn.HasAwaitingActivateEffects())
        {
            _permanents.ForEach(permanent => permanent.ShowWillRemoveFieldEffect());

            //effect
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.ShrinkSecurityDigimonDisplay());

            // cut in effect process
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(false, null));

            _permanents.ForEach(permanent => permanent.HideWillRemoveFieldEffect());
        }

        #endregion

        //fix remove target permanents
        List<Permanent> targetPermanents_Fixed = _permanents.Filter(permanent =>
            permanent != null
            && permanent.TopCard != null
            && permanent.willBeRemoveField);

        #region add log

        string log = "";
        string fromString = _toTop ? "top" : "bottom";

        log += $"\nPut cards on {fromString} of security:";

        foreach (Permanent permanent in targetPermanents_Fixed)
        {
            log += $"\n{permanent.TopCard.BaseENGCardNameFromEntity}({permanent.TopCard.CardID})";
        }

        log += "\n";

        PlayLog.OnAddLog?.Invoke(log);

        #endregion

        List<CardSource> placedCards = targetPermanents_Fixed.Map(permanent => permanent.TopCard);

        #region show cards

       if (_toTop)
        {
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(placedCards, "Security Top Cards", true, true));
        }
        else
        {
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(placedCards, "Security Bottom Cards", true, true));
        }

        #endregion

        #region "When permanents leave the battle area" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(
            CardEffectCommons.OnDeletionHashtable(
                targetPermanents_Fixed,
                cardEffect,
                null,
                false
            ),
            EffectTiming.OnLeaveFieldAnyone));

        #endregion

        #region place permanent to security
        foreach(Permanent _permanent in targetPermanents_Fixed)
        {
            CardSource topCard = _permanent.TopCard;
            
            yield return ContinuousController.instance.StartCoroutine(_permanent.DiscardEvoRoots());
            yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveField(_permanent));

            if (!topCard.IsToken)
            {
                if (!topCard.IsDigiEgg)
                {
                    yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddSecurityCard(topCard, faceUp: _isFaceup));

                    if (!_isFaceup)
                        topCard.SetReverse();
                    else
                        topCard.SetFace();

                    if (!_toTop)
                    {
                        topCard.Owner.SecurityCards.Remove(topCard);
                        topCard.Owner.SecurityCards.Add(topCard);
                    }

                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().CreateRecoveryEffect(topCard.Owner));
                    yield return ContinuousController.instance.StartCoroutine(new IAddSecurity(topCard).AddSecurity());
                }
                else
                {
                    yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddLibraryBottomCards(new List<CardSource>() { topCard }, cardEffect: cardEffect));
                }
            }
        }

        #endregion
    }
}

#endregion

#region Delete permanents

public class DestroyPermanentsClass
{
    public DestroyPermanentsClass(List<Permanent> destroyTargetPermanents, Hashtable hashtable, bool notShowCards = false)
    {
        _destroytargetPermanents = destroyTargetPermanents.Clone();
        _hashtable = hashtable;
        _notShowCards = notShowCards;
    }

    public bool IsDestroyed(Permanent permanent)
    {
        return DestroyedPermanents.Contains(permanent);
    }

    List<Permanent> _destroytargetPermanents = new List<Permanent>();
    public List<Permanent> DestroyedPermanents { get; private set; } = new List<Permanent>();
    Hashtable _hashtable = null;
    bool _notShowCards = false;

    public IEnumerator Destroy()
    {
        if (_destroytargetPermanents == null) yield break;

        ICardEffect cardEffect = CardEffectCommons.GetCardEffectFromHashtable(_hashtable);
        IBattle battle = CardEffectCommons.GetBattleFromHashtable(_hashtable);
        bool isDPZero = CardEffectCommons.IsDPZeroDelete(_hashtable);

        _destroytargetPermanents = _destroytargetPermanents.Filter(permanent =>
        permanent != null
        && permanent.TopCard != null
        && (cardEffect == null ||
        (!permanent.TopCard.CanNotBeAffected(cardEffect)
        && permanent.CanBeDestroyedBySkill(cardEffect))));

        if (_destroytargetPermanents.Count == 0) yield break;

        _destroytargetPermanents.ForEach(permanent => permanent.willBeRemoveField = true);

        #region cut in effect

        // "When permanents would be deleted" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(
            CardEffectCommons.WhenPermanentWouldRemoveFieldCheckHashtable(
                _destroytargetPermanents,
                cardEffect,
                battle
            ),
            EffectTiming.WhenPermanentWouldBeDeleted));

        // "When permanents would remove field" effect
        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(
            CardEffectCommons.WhenPermanentWouldRemoveFieldCheckHashtable(
                _destroytargetPermanents,
                cardEffect,
                battle
            ),
            EffectTiming.WhenRemoveField));

        if (GManager.instance.autoProcessing_CutIn.HasAwaitingActivateEffects())
        {
            foreach (Permanent permanent in _destroytargetPermanents)
            {
                permanent.ShowDeleteEffect();
            }

            // effect
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.ShrinkSecurityDigimonDisplay());

            // cut in effect process
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(false, null));

            foreach (Permanent permanent in _destroytargetPermanents)
            {
                permanent.HideDeleteEffect();
            }
        }

        #endregion

        // fix delete target permanents
        List<Permanent> destroyTargetPermanents_Fixed = _destroytargetPermanents.Filter(permanent =>
            permanent != null
            && permanent.TopCard != null
            && permanent.willBeRemoveField);

        #region "When permanents are deleted" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing
            .StackSkillInfos(CardEffectCommons.OnDeletionHashtable(
                destroyTargetPermanents_Fixed,
                cardEffect,
                battle,
                isDPZero
                ),
                EffectTiming.OnDestroyedAnyone));

        #endregion

        #region "When permanents leave the battle area" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(
            CardEffectCommons.OnDeletionHashtable(
                destroyTargetPermanents_Fixed,
                cardEffect,
                battle,
                isDPZero
            ),
            EffectTiming.OnLeaveFieldAnyone));

        #endregion

        #region record parameters just before deletion

        foreach (Permanent permanent in destroyTargetPermanents_Fixed)
        {
            permanent.DPJustBeforeRemoveField = permanent.DP;

            if (permanent.TopCard.HasLevel)
            {
                permanent.LevelJustBeforeRemoveField = permanent.Level;
            }

            if (permanent.TopCard.HasPlayCost)
            {
                permanent.CostJustBeforeRemoveField = permanent.TopCard.GetCostItself;
            }

            permanent.CardNamesJustBeforeRemoveField = new List<string>(permanent.TopCard.CardNames);
            permanent.CardTraitsJustBeforeRemoveField = new List<string>(permanent.TopCard.CardTraits);

            foreach (CardSource cardSource in permanent.cardSources)
            {
                cardSource.PermanentJustBeforeRemoveField = permanent;
            }
        }

        #endregion

        #region add log

        if (destroyTargetPermanents_Fixed.Count >= 1)
        {
            string log = "";

            log += $"\nDelete:";

            foreach (Permanent permanent in destroyTargetPermanents_Fixed)
            {
                log += $"\n{permanent.TopCard.BaseENGCardNameFromEntity}({permanent.TopCard.CardID})";
            }

            log += "\n";

            PlayLog.OnAddLog?.Invoke(log);
        }

        #endregion

        #region show cards

        List<CardSource> destroyedCards = destroyTargetPermanents_Fixed.Map(permanent => permanent.TopCard);

        if (!_notShowCards)
        {
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(destroyedCards, "Deleted cards", true, true));
        }

        #endregion

        #region trash permanent cards

        foreach (Permanent permanent in destroyTargetPermanents_Fixed)
        {
            #region record wheter to be deleted by battle

            if (battle != null)
            {
                if (permanent.TopCard != null)
                {
                    if (CardEffectCommons.GetLoserPermanentsFromHashtable(battle.hashtable).Contains(permanent))
                        permanent.IsDestroyedByBattle = true;
                }
            }

            #endregion

            #region record used effect

            if (permanent.TopCard != null)
            {
                permanent.DestroyingEffect = cardEffect;
            }

            #endregion

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().DestroyPermanentEffect(permanent));

            yield return ContinuousController.instance.StartCoroutine(permanent.DiscardEvoRoots());

            CardSource topCard = permanent.TopCard;

            yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveField(permanent));

            yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddTrashCard(topCard));

            DestroyedPermanents.Add(permanent);
        }

        #endregion

        #region hide icon

        foreach (Permanent permanent in _destroytargetPermanents)
        {
            if (permanent != null)
            {
                if (permanent.TopCard != null)
                {
                    permanent.willBeRemoveField = false;
                }
            }
        }

        #endregion
    }
}

#endregion

#region Security check

public class ISecurityCheck
{
    private static WaitForSeconds _waitForSeconds0_1 = new WaitForSeconds(0.1f);
    private static WaitForSeconds _waitForSeconds0_3 = new WaitForSeconds(0.3f);

    public ISecurityCheck(Permanent AttackingPermanent, Player player)
    {
        this.AttackingPermanent = AttackingPermanent;
        this.player = player;
    }

    Permanent AttackingPermanent { get; set; }
    Player player { get; set; }

    public IEnumerator SecurityCheck()
    {
        bool StopSecurityCheck()
        {
            if (AttackingPermanent == null)
            {
                return true;
            }

            if (AttackingPermanent.TopCard == null)
            {
                return true;
            }

            if (!AttackingPermanent.IsDigimon)
                return true;

            return false;
        }

        if (!StopSecurityCheck())
        {
            if (AttackingPermanent.Strike == 0)
            {
                yield break;
            }

            GManager.instance.turnStateMachine.IsSelecting = true;

            GManager.instance.turnStateMachine.isSecurityCehck = true;

            #region loop while there are 1 or more security cards

            if (player.SecurityCards.Count >= 1)
            {
                int checkedCount = 0;

                while (true)
                {
                    if (StopSecurityCheck())
                    {
                        break;
                    }

                    if (checkedCount >= AttackingPermanent.Strike)
                    {
                        break;
                    }

                    if (player.SecurityCards.Count >= 1)
                    {
                        List<SkillInfo> triggeredSkillInfos = new List<SkillInfo>();


                        CardSource brokenSecurityCard = player.SecurityCards[0];
                        bool isFaceDown = brokenSecurityCard.IsFlipped;

                        Hashtable hashtable = new Hashtable()
                            {
                                {"AttackingPermanent", AttackingPermanent},
                                {"Card", brokenSecurityCard}
                            };

                        foreach (SkillInfo skillInfo in AutoProcessing.GetSkillInfos(hashtable, EffectTiming.OnSecurityCheck))
                        {
                            triggeredSkillInfos.Add(skillInfo);
                        }

                        checkedCount++;

                        PlayLog.OnAddLog?.Invoke($"\nSecurity Check:\n{brokenSecurityCard.BaseENGCardNameFromEntity}({brokenSecurityCard.CardID})\n");

                        if (brokenSecurityCard.IsDigimon)
                        {
                            GManager.instance.attackProcess.SecurityDigimon = brokenSecurityCard;
                        }

                        #region effect

                        player.securityObject.securityBreakGlass.ShowBlueMatarial();

                        yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().BreakSecurityEffect(player));

                        yield return _waitForSeconds0_1;

                        yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().EnterSecurityCardEffect(brokenSecurityCard));

                        #endregion

                        yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddExecutingCard(brokenSecurityCard));

                        yield return ContinuousController.instance.StartCoroutine(new IReduceSecurity(
                            player: brokenSecurityCard.Owner,
                            refSkillInfos: ref triggeredSkillInfos,
                            null).ReduceSecurity());

                        #region security effect

                        List<SkillInfo> secuityEffectSkillInfos = new List<SkillInfo>();

                        foreach (ICardEffect cardEffect in brokenSecurityCard.EffectList(EffectTiming.SecuritySkill))
                        {
                            if (cardEffect is ActivateICardEffect)
                            {
                                Hashtable hashtable1 = new Hashtable
                                {
                                    { "Card", brokenSecurityCard },
                                    { "isFaceDown", isFaceDown }
                                };

                                if (cardEffect.CanUse(hashtable1))
                                {
                                    secuityEffectSkillInfos.Add(new SkillInfo(cardEffect, hashtable1, EffectTiming.SecuritySkill));
                                }
                            }
                        }

                        List<SkillInfo> beingStackedSkillInfos = GManager.instance.autoProcessing.StackedSkillInfos.Filter(skillInfo => skillInfo.Timing == EffectTiming.OnLoseSecurity || skillInfo.Timing == EffectTiming.OnSecurityCheck);

                        bool isSkillStacked = (beingStackedSkillInfos.Count == 1 && beingStackedSkillInfos[0].CardEffect.CanActivate(beingStackedSkillInfos[0].Hashtable)) || (beingStackedSkillInfos.Count >= 2);

                        if (secuityEffectSkillInfos.Count == 0 && !isSkillStacked)
                        {
                            if (!brokenSecurityCard.IsDigimon)
                            {
                                yield return _waitForSeconds0_3;
                                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShrinkUpUseHandCard(GManager.instance.GetComponent<Effects>().ShowUseHandCard));
                            }
                        }
                        else
                        {
                            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().MoveToExecuteCardEffect(brokenSecurityCard));
                            yield return ContinuousController.instance.StartCoroutine(player.brainStormObject.BrainStormCoroutine(brokenSecurityCard));

                            List<SkillInfo> skillInfos = new List<SkillInfo>();

                            foreach (SkillInfo skillInfo in secuityEffectSkillInfos)
                            {
                                skillInfos.Add(skillInfo);
                            }

                            List<CardSource> cardSources = new List<CardSource>();

                            for (int j = 0; j < skillInfos.Count; j++)
                            {
                                cardSources.Add(brokenSecurityCard);
                            }

                            while (skillInfos.Count >= 1)
                            {
                                SkillInfo selectedSkillInfo = null;

                                if (skillInfos.Count == 1)
                                {
                                    selectedSkillInfo = skillInfos[0];
                                }
                                else
                                {
                                    SelectCardEffect selectCardEffect = GManager.instance.GetComponent<SelectCardEffect>();

                                    selectCardEffect.SetUp(
                                        canTargetCondition: (cardSource) => true,
                                        canTargetCondition_ByPreSelecetedList: null,
                                        canEndSelectCondition: null,
                                        canNoSelect: () => false,
                                        selectCardCoroutine: null,
                                        afterSelectCardCoroutine: null,
                                        message: "select security effect",
                                        maxCount: 1,
                                        canEndNotMax: false,
                                        isShowOpponent: false,
                                        mode: SelectCardEffect.Mode.Custom,
                                        root: SelectCardEffect.Root.Custom,
                                        customRootCardList: cardSources,
                                        canLookReverseCard: true,
                                        selectPlayer: player,
                                        cardEffect: null);

                                    selectCardEffect.SetUpSkillInfos(skillInfos);

                                    selectCardEffect.SetUpCustomMessage("select security effect", "the opponent is selecting security effect");

                                    selectCardEffect.SetUpAfterSelectIndexCoroutine(AfterSelectIndexCoroutine);

                                    yield return ContinuousController.instance.StartCoroutine(selectCardEffect.Activate());

                                    IEnumerator AfterSelectIndexCoroutine(List<int> selectedIndexes)
                                    {
                                        if (selectedIndexes.Count == 1)
                                        {
                                            selectedSkillInfo = skillInfos[selectedIndexes[0]];
                                            yield return null;
                                        }
                                    }
                                }

                                if (selectedSkillInfo != null)
                                {
                                    ICardEffect cardEffect = selectedSkillInfo.CardEffect;
                                    Hashtable hashtable2 = selectedSkillInfo.Hashtable;

                                    if (cardEffect.EffectSourceCard == brokenSecurityCard)
                                    {
                                        if (cardEffect is ActivateICardEffect)
                                        {
                                            skillInfos.Remove(selectedSkillInfo);

                                            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.ActivateEffectProcess(
                                                cardEffect,
                                                hashtable2));
                                        }
                                    }
                                }
                            }
                        }

                        #endregion

                        // auto process check
                        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.AutoProcessCheck());

                        // stack effect of "When cards are removed from security" and "checks secuirty"
                        foreach (SkillInfo skillInfo in triggeredSkillInfos)
                        {
                            GManager.instance.autoProcessing.PutStackedSkill(skillInfo);
                        }

                        // auto process check
                        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.AutoProcessCheck());

                        if (!StopSecurityCheck())
                        {
                            #region battle with security Digimon

                            if (brokenSecurityCard.IsDigimon)
                            {
                                bool doBattle = true;

                                #region "ignore battle" effect

                                Hashtable hashtable3 = new Hashtable()
                                {
                                    {"Card", brokenSecurityCard}
                                };

                                #region the security Digimon's effect

                                foreach (ICardEffect cardEffect in brokenSecurityCard.EffectList(EffectTiming.None))
                                {
                                    if (cardEffect is IDontBattleSecurityDigimonEffect)
                                    {
                                        if (cardEffect.CanUse(hashtable3))
                                        {
                                            if (((IDontBattleSecurityDigimonEffect)cardEffect).DontBattleSecurityDigimon(brokenSecurityCard))
                                            {
                                                doBattle = false;
                                            }
                                        }
                                    }
                                }

                                #endregion

                                #region player's effect

                                foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
                                {
                                    foreach (ICardEffect cardEffect in player.EffectList(EffectTiming.None))
                                    {
                                        if (cardEffect is IDontBattleSecurityDigimonEffect)
                                        {
                                            if (cardEffect.CanUse(hashtable3))
                                            {
                                                if (((IDontBattleSecurityDigimonEffect)cardEffect).DontBattleSecurityDigimon(brokenSecurityCard))
                                                {
                                                    doBattle = false;
                                                }
                                            }
                                        }
                                    }
                                }

                                #endregion

                                #endregion

                                if (doBattle)
                                {
                                    yield return _waitForSeconds0_3;

                                    yield return ContinuousController.instance.StartCoroutine(new IBattle(AttackingPermanent: AttackingPermanent, DefendingPermanent: null, DefendingCard: brokenSecurityCard).Battle());
                                }
                            }

                            #endregion
                        }

                        #region effect

                        yield return ContinuousController.instance.StartCoroutine(brokenSecurityCard.Owner.brainStormObject.CloseBrainstrorm(brokenSecurityCard));

                        if (brokenSecurityCard.Owner.ExecutingCards.Contains(brokenSecurityCard))
                        {
                            yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddTrashCard(brokenSecurityCard));

                            if (GManager.instance.GetComponent<Effects>().ShowUseHandCard.gameObject.activeSelf)
                            {
                                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShrinkUpUseHandCard(GManager.instance.GetComponent<Effects>().ShowUseHandCard));
                            }
                        }

                        GManager.instance.GetComponent<Effects>().ShowUseHandCard.OffDP();

                        GManager.instance.attackProcess.SecurityDigimon = null;

                        #endregion

                        // reset effect until end of security check
                        foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
                        {
                            player.UntilSecurityCheckEndEffects = new List<Func<EffectTiming, ICardEffect>>();
                        }

                        // auto process check
                        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.AutoProcessCheck());

                        GManager.instance.turnStateMachine.IsSelecting = true;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            #endregion

            GManager.instance.turnStateMachine.isSecurityCehck = false;
        }
    }
}

#endregion

#region trash cards from security

public class IDestroySecurity
{
    private static WaitForSeconds _waitForSeconds0_1 = new WaitForSeconds(0.1f);
    private static WaitForSeconds _waitForSeconds0_5 = new WaitForSeconds(0.5f);

    private enum TrashMode
    {
        TopSecurity,
        BottomSecurity,
        SelectedCard,
    }

    public IDestroySecurity(Player player, int destroySecurityCount, ICardEffect cardEffect, bool fromTop)
    {
        _player = player;
        _destroySecurityCount = destroySecurityCount;
        _cardEffect = cardEffect;
        _trashMode = fromTop ? TrashMode.TopSecurity : TrashMode.BottomSecurity;
    }

    public IDestroySecurity(Player player, CardSource card, ICardEffect cardEffect)
    {
        _player = player;
        _destroySecurityCount = 1;
        _cardEffect = cardEffect;
        _trashMode = TrashMode.SelectedCard;
        _selectedCard = card;
    }

    Player _player = null;
    int _destroySecurityCount = 0;
    public List<CardSource> DestroyedSecurity = new List<CardSource>();
    ICardEffect _cardEffect = null;
    TrashMode _trashMode = TrashMode.TopSecurity;
    CardSource _selectedCard = null;

    public bool IsDestroyed(CardSource cardSource)
    {
        return DestroyedSecurity.Contains(cardSource);
    }

    public IEnumerator DestroySecurity()
    {
        bool StopDestroySecurity()
        {
            if (_player.SecurityCards.Count == 0)
            {
                return true;
            }

            if (!_player.CanReduceSecurity())
            {
                return true;
            }

            return false;
        }

        if (_player.SecurityCards.Count >= 1 && _destroySecurityCount >= 1)
        {
            int count = 0;

            List<CardSource> discardedCards = new List<CardSource>();

            while (true)
            {
                if (StopDestroySecurity())
                {
                    break;
                }

                if (count >= _destroySecurityCount)
                {
                    break;
                }

                if (_player.SecurityCards.Count >= 1)
                {
                    count++;

                    CardSource destroyedSecurityCard = null;

                    switch (_trashMode)
                    {
                        case TrashMode.TopSecurity:
                            destroyedSecurityCard = _player.SecurityCards[0];
                            break;
                        case TrashMode.BottomSecurity:
                            destroyedSecurityCard = _player.SecurityCards[_player.SecurityCards.Count - 1];
                            break;
                        case TrashMode.SelectedCard:
                            destroyedSecurityCard = _player.SecurityCards.Contains(_selectedCard) ? _selectedCard : null;
                            break;
                    }

                    if (destroyedSecurityCard == null)
                    {
                        break;
                    }

                    discardedCards.Add(destroyedSecurityCard);

                    #region effect

                    _player.securityObject.securityBreakGlass.ShowBlueMatarial();

                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().BreakSecurityEffect(_player));

                    yield return _waitForSeconds0_1;

                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().EnterSecurityCardEffect(destroyedSecurityCard));

                    yield return _waitForSeconds0_5;

                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().DestroySecurityEffect(destroyedSecurityCard));

                    #endregion

                    yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddTrashCard(destroyedSecurityCard));

                    DestroyedSecurity.Add(destroyedSecurityCard);
                }
            }

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(discardedCards, "Discarded Cards", true, true));

            if (discardedCards.Count >= 1)
            {
                yield return ContinuousController.instance.StartCoroutine(new IReduceSecurity(
                    player: _player,
                    refSkillInfos: ref ContinuousController.instance.nullSkillInfos,
                    cardEffect: _cardEffect).ReduceSecurity());

                #region "When security cards are trashed" effect

                #region Hashtable setting

                Hashtable hashtable = new Hashtable()
                {
                    {"DiscardedCards", discardedCards},
                    {"CardEffect", _cardEffect},
                };

                #endregion

                yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(hashtable, EffectTiming.OnDiscardSecurity));

                #endregion
            }

            #region add log

            if (discardedCards.Count >= 1)
            {
                string log = "";

                string modeString = "";

                switch (_trashMode)
                {
                    case TrashMode.TopSecurity:
                        modeString = "Top";
                        break;
                    case TrashMode.BottomSecurity:
                        modeString = "Bottom";
                        break;
                    case TrashMode.SelectedCard:
                        modeString = "Selected";
                        break;
                }

                log += $"\nDiscarded From {modeString} Security Cards:";

                foreach (CardSource cardSource in discardedCards)
                {
                    if (cardSource != null)
                    {
                        log += $"\n{cardSource.BaseENGCardNameFromEntity}({cardSource.CardID})";
                    }
                }

                log += "\n";

                PlayLog.OnAddLog?.Invoke(log);
            }

            #endregion
        }
    }
}

#endregion

#region Battle

public class IBattle
{
    public IBattle(Permanent AttackingPermanent, Permanent DefendingPermanent, CardSource DefendingCard, bool IsWithoutAttack = false, bool CompareDigivolutionCards = false)
    {
        this.AttackingPermanent = AttackingPermanent;
        this.DefendingPermanent = DefendingPermanent;
        this.DefendingCard = DefendingCard;
        this.IsWithoutAttack = IsWithoutAttack;
        this.CompareDigivolutionCards = CompareDigivolutionCards;
    }

    public Permanent AttackingPermanent { get; private set; } = null;
    public Permanent DefendingPermanent { get; private set; } = null;
    CardSource DefendingCard { get; set; } = null;
    bool IsWithoutAttack { get; set; } = false;
    bool CompareDigivolutionCards { get; set; } = false; //Iceclad existed first, this is specifically for battle by effect comparing digiviolution cards without having Iceclad
    public Hashtable hashtable { get; set; } = new Hashtable();

    public Permanent enemyPermanent(Permanent permanent)
    {
        if (permanent != null)
        {
            if (permanent == AttackingPermanent)
            {
                return DefendingPermanent;
            }
            else if (permanent == DefendingPermanent)
            {
                return AttackingPermanent;
            }
        }

        return null;
    }

    public int CompareStats()
    {
        int statCheck;

        if (AttackingPermanent.HasIceclad || DefendingPermanent.HasIceclad || CompareDigivolutionCards)
            statCheck = AttackingPermanent.DigivolutionCards.Count - DefendingPermanent.DigivolutionCards.Count;
        else
            statCheck = AttackingPermanent.DP - DefendingPermanent.DP;

        statCheck = Mathf.Clamp(statCheck, -1, 1);

        return statCheck;
    }

    public IEnumerator Battle()
    {
        hashtable = new Hashtable();

        if (AttackingPermanent != null && AttackingPermanent.HasDP)
        {
            bool IsExistingDefender()
            {
                // whether defender exists
                if ((DefendingPermanent == null) != (DefendingCard == null))
                {
                    if (DefendingPermanent != null)
                    {
                        if (DefendingPermanent.TopCard != null)
                        {
                            return DefendingPermanent.HasDP;
                        }
                    }
                    else if (DefendingCard != null)
                    {
                        return DefendingCard.HasDP;
                    }
                }

                return false;
            }

            if (IsExistingDefender())
            {
                if (AttackingPermanent != null)
                {
                    AttackingPermanent.battle = this;
                }

                if (DefendingPermanent != null)
                {
                    DefendingPermanent.battle = this;
                }

                List<Permanent> WinnerPermanents = new List<Permanent>();
                List<Permanent> LoserPermanents = new List<Permanent>();
                CardSource LoserCard = null;
                bool WasTie = false;

                //add log
                string log = $"\nBattle:\n{AttackingPermanent.TopCard.BaseENGCardNameFromEntity}({AttackingPermanent.TopCard.CardID})";

                if (DefendingPermanent != null)
                {
                    log += $"\n??\n{DefendingPermanent.TopCard.BaseENGCardNameFromEntity}({DefendingPermanent.TopCard.CardID})\n";
                }
                else if (DefendingCard != null)
                {
                    log += $"\n??\n{DefendingCard.BaseENGCardNameFromEntity}({DefendingCard.CardID})\n";
                }

                PlayLog.OnAddLog?.Invoke(log);

                #region "At the start of battle" effect

                Permanent _AttackingPermanent = null;
                Permanent _DefendingPermanent = null;

                if (AttackingPermanent != null)
                {
                    if (AttackingPermanent.TopCard != null)
                    {
                        _AttackingPermanent = new Permanent(AttackingPermanent.cardSources);
                    }
                }

                if (DefendingPermanent != null)
                {
                    if (DefendingPermanent.TopCard != null)
                    {
                        _DefendingPermanent = new Permanent(DefendingPermanent.cardSources);
                    }
                }

                hashtable.Add("AttackingPermanent", _AttackingPermanent);
                hashtable.Add("DefendingPermanent", _DefendingPermanent);
                hashtable.Add("DefendingCard", DefendingCard);

                yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(hashtable, EffectTiming.OnStartBattle));

                #endregion

                #region Show effect

                bool ShowEffect()
                {
                    if (GManager.instance.autoProcessing.StackedSkillInfos.Count >= 2)
                    {
                        return true;
                    }
                    else if (GManager.instance.autoProcessing.StackedSkillInfos.Count == 1)
                    {
                        if (GManager.instance.autoProcessing.StackedSkillInfos[0].CardEffect.CanActivate(GManager.instance.autoProcessing.StackedSkillInfos[0].Hashtable))
                        {
                            return true;
                        }
                    }

                    return false;
                }

                if (ShowEffect())
                {
                    if (GManager.instance.attackProcess.IsAttacking)
                    {
                        if (GManager.instance.attackProcess.SecurityDigimon != null)
                        {
                            if (GManager.instance.GetComponent<Effects>().ShowUseHandCard.gameObject.activeSelf && GManager.instance.GetComponent<Effects>().ShowUseHandCard.cardSource == GManager.instance.attackProcess.SecurityDigimon)
                            {
                                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().MoveToExecuteCardEffect(GManager.instance.attackProcess.SecurityDigimon));
                                yield return ContinuousController.instance.StartCoroutine(GManager.instance.attackProcess.SecurityDigimon.Owner.brainStormObject.BrainStormCoroutine(GManager.instance.attackProcess.SecurityDigimon));
                            }
                        }
                    }
                }

                #endregion

                if (!IsWithoutAttack)//If started by effect, do not perform processing during this battle
                {
                    // auto process check
                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.AutoProcessCheck());

                    GManager.instance.turnStateMachine.IsSelecting = true;

                    //Preemptive end battle if the attack process is ended
                    if (GManager.instance.attackProcess.IsEndAttack)
                        yield break;
                }

                #region battle with permanent

                if (DefendingPermanent != null)
                {
                    int battleResults = CompareStats();
                    if (battleResults == 1)
                    {
                        WinnerPermanents.Add(AttackingPermanent);

                        if (DefendingPermanent.CanBeDestroyedByBattle(AttackingPermanent, DefendingPermanent, DefendingCard))
                            LoserPermanents.Add(DefendingPermanent);
                    }
                    else if (battleResults == 0)
                    {
                        WasTie = true;

                        WinnerPermanents.Add(AttackingPermanent);
                        WinnerPermanents.Add(DefendingPermanent);

                        if (AttackingPermanent.CanBeDestroyedByBattle(AttackingPermanent, DefendingPermanent, DefendingCard))
                            LoserPermanents.Add(AttackingPermanent);

                        if (DefendingPermanent.CanBeDestroyedByBattle(AttackingPermanent, DefendingPermanent, DefendingCard))
                            LoserPermanents.Add(DefendingPermanent);
                    }
                    else if (battleResults == -1)
                    {
                        WinnerPermanents.Add(DefendingPermanent);

                        if (AttackingPermanent.CanBeDestroyedByBattle(AttackingPermanent, DefendingPermanent, DefendingCard))
                            LoserPermanents.Add(AttackingPermanent);
                    }
                }

                #endregion

                #region battle with card
                else if (DefendingCard != null)
                {
                    if (AttackingPermanent.DP > DefendingCard.CardDP)
                    {
                        WinnerPermanents.Add(AttackingPermanent);
                        LoserCard = DefendingCard;
                    }
                    else if (AttackingPermanent.DP == DefendingCard.CardDP)
                    {
                        WasTie = true;

                        if (AttackingPermanent.CanBeDestroyedByBattle(AttackingPermanent, DefendingPermanent, DefendingCard))
                        {
                            LoserPermanents.Add(AttackingPermanent);
                        }

                        LoserCard = DefendingCard;
                    }
                    else if (AttackingPermanent.DP < DefendingCard.CardDP)
                    {
                        if (AttackingPermanent.CanBeDestroyedByBattle(AttackingPermanent, DefendingPermanent, DefendingCard))
                        {
                            LoserPermanents.Add(AttackingPermanent);
                        }
                    }
                }

                #endregion

                List<Permanent> _WinnerPermanents = new List<Permanent>();
                List<Permanent> _LoserPermanents = new List<Permanent>();

                // Permanent's constructor rebuilds cardSources via AddCardSource, which inserts
                // each source at index 0 - replaying an already top-first ordered list through it
                // reverses the stack, so TopCard ends up wrong. Reverse here first to cancel that out.
                foreach (Permanent permanent in WinnerPermanents)
                {
                    if (permanent.TopCard != null)
                    {
                        List<CardSource> reversedCardSources = permanent.cardSources.Clone();
                        reversedCardSources.Reverse();
                        _WinnerPermanents.Add(new Permanent(reversedCardSources));
                    }
                }

                foreach (Permanent permanent in LoserPermanents)
                {
                    if (permanent.TopCard != null)
                    {
                        List<CardSource> reversedCardSources = permanent.cardSources.Clone();
                        reversedCardSources.Reverse();
                        _LoserPermanents.Add(new Permanent(reversedCardSources));
                    }
                }

                hashtable.Add("WinnerPermanents", _WinnerPermanents);
                hashtable.Add("WinnerPermanents_real", WinnerPermanents);
                hashtable.Add("LoserPermanents", _LoserPermanents);
                hashtable.Add("LoserPermanents_real", LoserPermanents);
                hashtable.Add("LoserCard", LoserCard);
                hashtable.Add("WasTie", WasTie);
                hashtable.Add("battle", this);

                // battle effect
                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().BattleEffect(WinnerPermanents, LoserPermanents, LoserCard));

                DestroyPermanentsClass destoryBattlePermanents = new DestroyPermanentsClass(LoserPermanents, hashtable);
                yield return ContinuousController.instance.StartCoroutine(destoryBattlePermanents.Destroy());

                //Fix Loser Permanents
                if (LoserPermanents.Count != destoryBattlePermanents.DestroyedPermanents.Count)
                {
                    LoserPermanents = destoryBattlePermanents.DestroyedPermanents;
                    _LoserPermanents = destoryBattlePermanents.DestroyedPermanents;
                    hashtable["LoserPermanents"] = _LoserPermanents;
                    hashtable["LoserPermanents_real"] = LoserPermanents;
                }

                // "At the end of battle" effect
                yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(hashtable, EffectTiming.OnEndBattle));

                #region move up effect

                if (ShowEffect())
                {
                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.ShrinkSecurityDigimonDisplay());
                }

                #endregion

                #region effect when determine whether to do security check

                List<SkillInfo> skillInfos_Pierce = AutoProcessing.GetSkillInfos(hashtable, EffectTiming.OnDetermineDoSecurityCheck)
                    .Filter(skillInfo => skillInfo.CardEffect != null && skillInfo.CardEffect.CanActivate(skillInfo.Hashtable));

                if (skillInfos_Pierce.Count >= 1)
                {
                    GManager.instance.autoProcessing.PutStackedSkill(skillInfos_Pierce[0]);
                }

                #endregion
            }
        }

        if (!IsWithoutAttack)//If started by effect, do not perform processing & don't reset effects relevant to the actual attack process
        {
            // auto process check
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.AutoProcessCheck());

            #region reset effect until the end of battle

            foreach (Player player in GManager.instance.turnStateMachine.gameContext.Players_ForTurnPlayer)
            {
                foreach (Permanent permanent in player.GetFieldPermanents())
                {
                    permanent.UntilEndBattleEffects = new List<Func<EffectTiming, ICardEffect>>();
                }

                player.UntilEndBattleEffects = new List<Func<EffectTiming, ICardEffect>>();
            }

            #endregion
        }

        if (AttackingPermanent != null)
        {
            AttackingPermanent.battle = null;
        }

        if (DefendingPermanent != null)
        {
            DefendingPermanent.battle = null;
        }
    }
}

#endregion

#region De-digivolve

public class IDegeneration
{
    /// <summary>
    /// De-Digivolve Class
    /// </summary>
    /// <param name="permanent">Target Permanent</param>
    /// <param name="DegenerationCount">De-Digivolve Amount</param>
    /// <param name="cardEffect">Card Effect</param>
    /// <param name="DegenerationCountRuling">Should we enforce rule to select De-digivolve amount before digimon, disabled by default</param>
    public IDegeneration(Permanent permanent, int DegenerationCount, ICardEffect cardEffect, bool? DegenerationCountRuling = null)
    {
        _permanent = permanent;
        _degenerationCount = DegenerationCount;
        _cardEffect = cardEffect;
        _degenerationCountRuling = DegenerationCountRuling;
    }

    Permanent _permanent = null;
    int _degenerationCount;
    ICardEffect _cardEffect = null;
    bool? _degenerationCountRuling;

    public IEnumerator Degeneration()
    {
        if (_cardEffect == null) yield break;
        if (_cardEffect.EffectSourceCard == null) yield break;
        if (_permanent == null) yield break;
        if (_permanent.TopCard == null) yield break;
        if (_permanent.ImmuneFromDeDigivolve()) yield break;
        if (_permanent.ImmuneFromStackTrashing(_cardEffect)) yield break;
        if (_permanent.TopCard.CanNotBeAffected(_cardEffect)) yield break;

        int maxCount = Math.Min(_permanent.DigivolutionCards.Count, _degenerationCount);

        SelectCountEffect selectCountEffect = GManager.instance.GetComponent<SelectCountEffect>();

        if (selectCountEffect != null && _degenerationCountRuling == null)
        {
            Player selectPlayer = _cardEffect.EffectSourceCard.Owner;

            selectCountEffect.SetUp(
                SelectPlayer: selectPlayer,
                targetPermanent: _permanent,
                MaxCount: maxCount,
                CanNoSelect: false,
                Message: "How many cards do you trash?",
                Message_Enemy: "The opponent is choosing how many cards to trash.",
                SelectCountCoroutine: SelectCountCoroutine);

            yield return ContinuousController.instance.StartCoroutine(selectCountEffect.Activate());

            IEnumerator SelectCountCoroutine(int count)
            {
                _degenerationCount = count;
                yield return null;
            }
        }

        if (_degenerationCount >= 1)
        {
            int count = 0;

            List<CardSource> selectedCards = new List<CardSource>();

            while (true)
            {
                bool StopCondition()
                {
                    if (_permanent.HasNoDigivolutionCards)
                    {
                        return true;
                    }

                    if (_permanent.Level == 3)
                    {
                        if (_permanent.TopCard != null)
                        {
                            if (_permanent.TopCard.HasLevel)
                            {
                                return true;
                            }
                        }
                    }

                    if (count >= _degenerationCount)
                    {
                        return true;
                    }

                    return false;
                }

                if (StopCondition())
                {
                    break;
                }

                if (count == 0)
                {
                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().CreateDebuffEffect(_permanent));
                }

                CardSource cardSource = _permanent.TopCard;

                selectedCards.Add(cardSource);

                yield return ContinuousController.instance.StartCoroutine(new AceOverflowClass(new List<CardSource>() { cardSource }).Overflow());

                yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveFromAllArea(cardSource));

                if (!cardSource.IsToken)
                {
                    yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddTrashCard(cardSource));
                }

                _permanent.ShowingPermanentCard.ShowPermanentData(true);
                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().RemoveDigivolveRootEffect(cardSource, _permanent));

                _permanent.TopCard.SetChangedLocationTime();//register that the new topcard just became a top card for the purpose of the start of timestamped continuous effects

                count++;
            }

            #region "When Top Card is Trashed" effect

            #region Hashtable Setting

            System.Collections.Hashtable hashtable = new System.Collections.Hashtable()
                        {
                            {"Permanent", _permanent},
                            {"CardSources", selectedCards}
                        };

            #endregion

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing
                .StackSkillInfos(hashtable, EffectTiming.WhenTopCardTrashed));

            #endregion

            #region add log

            if (selectedCards.Count >= 1)
            {
                string log = "";

                log += $"\nDe-Digivolve :";

                foreach (CardSource cardSource in selectedCards)
                {
                    if (cardSource != null)
                    {
                        log += $"\n{cardSource.BaseENGCardNameFromEntity}({cardSource.CardID})";
                    }
                }

                log += "\n";

                PlayLog.OnAddLog?.Invoke(log);
            }

            #endregion
        }
    }
}

public class IMassDegeneration
{
    /// <summary>
    /// De-Digivolve Class for applying simultaneous De-digivolve to multiple digimon at once 
    /// to behave correctly around immunity effects, especially blanket immunity
    /// </summary>
    /// <param name="permanents">Target Permanents</param>
    /// <param name="DegenerationCount">De-Digivolve Amount</param>
    /// <param name="cardEffect">Card Effect</param>
    /// <param name="DegenerationCountRuling">Should we enforce rule to select De-digivolve amount before digimon, disabled by default.</param>
    public IMassDegeneration(List<Permanent> permanents, int DegenerationCount, ICardEffect cardEffect, bool? DegenerationCountRuling = null)
    {
        _permanents = permanents;
        _degenerationCount = DegenerationCount;
        _cardEffect = cardEffect;
        _degenerationCountRuling = DegenerationCountRuling;
    }

    List<Permanent> _permanents = null;
    int _degenerationCount;
    ICardEffect _cardEffect = null;
    bool? _degenerationCountRuling;

    public IEnumerator Degeneration()
    {
        if (_cardEffect == null) yield break;
        if (_cardEffect.EffectSourceCard == null) yield break;

        bool ValidTarget(Permanent permanent)
        {
            return permanent != null
                && permanent.TopCard != null
                && !permanent.ImmuneFromDeDigivolve()
                && !permanent.ImmuneFromStackTrashing(_cardEffect)
                && !permanent.TopCard.CanNotBeAffected(_cardEffect);
        }

        List<Permanent> permanents_Fixed = _permanents.Filter(ValidTarget);

        // Removed the choice for now as the only possible card is de-digivolve 1 several times, and choice as previously written is per single target. 
        // Would need to make another SelectCountEffect or edit every current usage such that it can take an array of targetPermanents. Not needed for the 1 card that uses this method so leaving it for now.
        // SelectCountEffect selectCountEffect = GManager.instance.GetComponent<SelectCountEffect>();

        // if (selectCountEffect != null && _degenerationCountRuling == null && _degenerationCount > 1)
        // {
        //     Player selectPlayer = _cardEffect.EffectSourceCard.Owner;

        //     selectCountEffect.SetUp(
        //         SelectPlayer: selectPlayer,
        //         targetPermanent: _permanent,
        //         MaxCount: maxCount,
        //         CanNoSelect: false,
        //         Message: "How many cards do you trash?",
        //         Message_Enemy: "The opponent is choosing how many cards to trash.",
        //         SelectCountCoroutine: SelectCountCoroutine);

        //     yield return ContinuousController.instance.StartCoroutine(selectCountEffect.Activate());

        //     IEnumerator SelectCountCoroutine(int count)
        //     {
        //         _degenerationCount = count;
        //         yield return null;
        //     }
        // }

        if (_degenerationCount >= 1)
        {
            foreach (Permanent _permanent in permanents_Fixed)
            {
                int count = 0;

                int maxCount = Math.Min(_degenerationCount, _permanent.DigivolutionCards.Count);

                List<CardSource> selectedCards = new List<CardSource>();

                while (true)
                {
                    bool StopCondition()
                    {
                        if (_permanent.HasNoDigivolutionCards)
                        {
                            return true;
                        }

                        if (_permanent.Level == 3)
                        {
                            if (_permanent.TopCard != null)
                            {
                                if (_permanent.TopCard.HasLevel)
                                {
                                    return true;
                                }
                            }
                        }

                        if (count >= maxCount)
                        {
                            return true;
                        }

                        return false;
                    }

                    if (StopCondition())
                    {
                        break;
                    }

                    if (count == 0)
                    {
                        yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().CreateDebuffEffect(_permanent));
                    }

                    CardSource cardSource = _permanent.TopCard;

                    selectedCards.Add(cardSource);

                    yield return ContinuousController.instance.StartCoroutine(new AceOverflowClass(new List<CardSource>() { cardSource }).Overflow());

                    yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveFromAllArea(cardSource));

                    if (!cardSource.IsToken)
                    {
                        yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddTrashCard(cardSource));
                    }

                    _permanent.ShowingPermanentCard.ShowPermanentData(true);
                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().RemoveDigivolveRootEffect(cardSource, _permanent));

                    _permanent.TopCard.SetChangedLocationTime();//register that the new topcard just became a top card for the purpose of the start of timestamped continuous effects

                    count++;
                }

                #region "When Top Card is Trashed" effect

                #region Hashtable Setting

                System.Collections.Hashtable hashtable = new System.Collections.Hashtable()
                            {
                                {"Permanent", _permanent},
                                {"CardSources", selectedCards}
                            };

                #endregion

                yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing
                    .StackSkillInfos(hashtable, EffectTiming.WhenTopCardTrashed));

                #endregion

                #region add log

                if (selectedCards.Count >= 1)
                {
                    string log = "";

                    log += $"\nDe-Digivolve :";

                    foreach (CardSource cardSource in selectedCards)
                    {
                        if (cardSource != null)
                        {
                            log += $"\n{cardSource.BaseENGCardNameFromEntity}({cardSource.CardID})";
                        }
                    }

                    log += "\n";

                    PlayLog.OnAddLog?.Invoke(log);
                }

                #endregion
            }
        }
    }
}

#endregion

#region Trash digivolution cards

public class ITrashDigivolutionCards
{
    public ITrashDigivolutionCards(Permanent permanent, List<CardSource> trashTargetCards, ICardEffect cardEffect)
    {
        _permanent = permanent;

        _trashTargetCards = trashTargetCards.Clone();

        _cardEffect = cardEffect;
    }

    public bool IsTrashed(CardSource cardSource)
    {
        return TrashedCards.Contains(cardSource);
    }

    Permanent _permanent = null;
    List<CardSource> _trashTargetCards = new List<CardSource>();
    public List<CardSource> TrashedCards = new List<CardSource>();
    ICardEffect _cardEffect = null;

    public IEnumerator TrashDigivolutionCards()
    {
        if (_trashTargetCards == null) yield break;
        if (_cardEffect == null) yield break;
        if (_permanent == null) yield break;
        if (_permanent.TopCard == null) yield break;
        if (_permanent.ImmuneFromStackTrashing(_cardEffect)) yield break;
        if (_permanent.TopCard.CanNotBeAffected(_cardEffect)) yield break;
        if (_permanent.HasNoDigivolutionCards) yield break;

        _trashTargetCards = _trashTargetCards.Filter((cardSource) =>
            _permanent.DigivolutionCards.Contains(cardSource) &&
            !cardSource.CanNotTrashFromDigivolutionCards(_cardEffect));

        if (_trashTargetCards.Count == 0) yield break;

        _trashTargetCards.ForEach(source => source.willBeRemoveSources = true);

        string message = "Discarded card" + Utils.PluralFormSuffix(_trashTargetCards.Count);
        yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(_trashTargetCards, message, true, true));

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().CreateDebuffEffect(_permanent));

        #region cut in effect - Would discard

        // "When digivolution cards would be trashed" effect

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(
            CardEffectCommons.WhenDigivolutionCardWouldDiscardedCheckHashtable(
                _permanent,
                _trashTargetCards,
                _cardEffect
            ),
            EffectTiming.WhenWouldDigivolutionCardDiscarded));

        if (GManager.instance.autoProcessing_CutIn.HasAwaitingActivateEffects())
        {
            // effect
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.ShrinkSecurityDigimonDisplay());

            // cut in effect process
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(false, AutoProcessing.HasExecutedSameEffect));
        }

        #endregion

        //fix trash target permanent
        Permanent permanentTarget_Fixed = _permanent;

        // fix trash sources
        List<CardSource> trashDigivolutionCards_Fixed = _trashTargetCards.Filter(cardsource =>
            cardsource != null
            && cardsource.willBeRemoveSources);

        #region "When digivolution cards are trashed" effect

        #region Hashtable Setting

        Hashtable hashtable = new Hashtable()
            {
                {"CardEffect", _cardEffect},
                {"Permanent", permanentTarget_Fixed},
                {"DiscardedCards", trashDigivolutionCards_Fixed},
            };

        #endregion

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(hashtable, EffectTiming.OnDigivolutionCardDiscarded));

        #endregion

        yield return ContinuousController.instance.StartCoroutine(new AceOverflowClass(_trashTargetCards).Overflow());

        foreach (CardSource cardSource in trashDigivolutionCards_Fixed)
        {
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().RemoveDigivolveRootEffect(cardSource, permanentTarget_Fixed));

            yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveFromAllArea(cardSource));

            if (!cardSource.IsToken)
            {
                yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddTrashCard(cardSource));
            }

            cardSource.willBeRemoveSources = false;
            TrashedCards.Add(cardSource);
        }
    }
}

#endregion

#region Trash link cards

public class ITrashLinkCards
{
    public ITrashLinkCards(Permanent permanent, List<CardSource> trashTargetCards, ICardEffect cardEffect)
    {
        _permanent = permanent;

        _trashTargetCards = trashTargetCards.Clone();

        _cardEffect = cardEffect;
    }

    public bool IsTrashed(CardSource cardSource)
    {
        return TrashedLinkCards.Contains(cardSource);
    }

    Permanent _permanent = null;
    List<CardSource> _trashTargetCards = new List<CardSource>();
    public List<CardSource> TrashedLinkCards = new List<CardSource>();
    ICardEffect _cardEffect = null;

    public IEnumerator TrashLinkCards()
    {
        if (_trashTargetCards == null) yield break;
        if (_permanent == null) yield break;
        if (_permanent.TopCard == null) yield break;
        if (_cardEffect != null && _permanent.TopCard.CanNotBeAffected(_cardEffect)) yield break;
        if (_permanent.HasNoLinkCards) yield break;

        _trashTargetCards = _trashTargetCards.Filter((cardSource) =>
            _permanent.LinkedCards.Contains(cardSource));

        if (_trashTargetCards.Count == 0) yield break;

        _trashTargetCards.ForEach(source => source.willBeRemoveSources = true);

        string message = "Discarded card" + Utils.PluralFormSuffix(_trashTargetCards.Count);
        yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(_trashTargetCards, message, true, true));

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().CreateDebuffEffect(_permanent));

        #region cut in effect - Would discard

        // "When link cards would be trashed" effect
        //TODO: Create CardEffectCommons.WhenLinkCardWouldDiscard function
        /*yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.StackSkillInfos(
            CardEffectCommons.WhenDigivolutionCardWouldDiscardedCheckHashtable(
                _permanent,
                _trashTargetCards,
                _cardEffect
            ),
            EffectTiming.WhenWouldDigivolutionCardDiscarded));*/

        if (GManager.instance.autoProcessing_CutIn.HasAwaitingActivateEffects())
        {
            // effect
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.ShrinkSecurityDigimonDisplay());

            // cut in effect process
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(false, AutoProcessing.HasExecutedSameEffect));
        }

        #endregion

        //fix trash target permanent
        Permanent permanentTarget_Fixed = _permanent;

        // fix trash sources sources
        List<CardSource> trashLinkCards_Fixed = _trashTargetCards.Filter(cardsource =>
            cardsource != null
            && cardsource.willBeRemoveSources);

        #region "When link cards are trashed" effect

        #region Hashtable Setting

        Hashtable hashtable = new Hashtable()
            {
                {"CardEffect", _cardEffect},
                {"Permanent", permanentTarget_Fixed},
                {"DiscardedCards", trashLinkCards_Fixed},
            };

        #endregion

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(hashtable, EffectTiming.OnLinkCardDiscarded));

        #endregion

        yield return ContinuousController.instance.StartCoroutine(new AceOverflowClass(_trashTargetCards).Overflow());

        foreach (CardSource cardSource in trashLinkCards_Fixed)
        {
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().RemoveDigivolveRootEffect(cardSource, permanentTarget_Fixed));

            if (!cardSource.IsToken)
            {
                yield return ContinuousController.instance.StartCoroutine(permanentTarget_Fixed.RemoveLinkedCard(cardSource));
            }

            cardSource.willBeRemoveSources = false;
            TrashedLinkCards.Add(cardSource);
        }
    }
}

#endregion

#region Return digivolution cards to deck bottom

public class ReturnToLibraryBottomDigivolutionCardsClass
{
    public ReturnToLibraryBottomDigivolutionCardsClass(Permanent permanent, List<CardSource> cardSources, Hashtable hashtable)
    {
        _permanent = permanent;

        _cardSources = cardSources.Clone();

        _hashtable = hashtable;
    }

    Permanent _permanent = null;
    List<CardSource> _cardSources = new List<CardSource>();
    Hashtable _hashtable = null;

    public IEnumerator ReturnToLibraryBottomDigivolutionCards()
    {
        if (_permanent == null) yield break;
        if (_permanent.TopCard == null) yield break;
        if (_cardSources == null) yield break;

        _cardSources = _cardSources.Filter(cardSource => _permanent.DigivolutionCards.Contains(cardSource));

        if (_cardSources.Count == 0) yield break;

        ICardEffect CardEffect = CardEffectCommons.GetCardEffectFromHashtable(_hashtable);

        if (CardEffect != null && _permanent.TopCard.CanNotBeAffected(CardEffect)) yield break;

        string message = "Deck Bottom card" + Utils.PluralFormSuffix(_cardSources.Count);

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().ShowCardEffect(_cardSources, message, true, true));

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().CreateDebuffEffect(_permanent));

        #region "When digivolution cards are returned to deck" effect

        #region Hashtable Setting

        Hashtable hashtable1 = new Hashtable()
        {
            {"Permanent", _permanent},
            {"DeckBottomCards", _cardSources},
            {"CardEffect", CardEffect},
        };

        #endregion

        yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(hashtable1, EffectTiming.OnDigivolutionCardReturnToDeckBottom));

        #endregion

        yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddLibraryBottomCards(_cardSources, cardEffect: CardEffect));
    }
}

#endregion

#region Reduce security

public class IReduceSecurity
{
    public IReduceSecurity(Player player, ref List<SkillInfo> refSkillInfos, ICardEffect cardEffect)
    {
        _player = player;
        _refSkillInfos = refSkillInfos;
        _cardEffect = cardEffect;
    }

    Player _player = null;
    List<SkillInfo> _refSkillInfos = null;
    ICardEffect _cardEffect = null;

    public IEnumerator ReduceSecurity()
    {
        GManager.OnSecurityStackChanged?.Invoke(_player);

        #region "When cards are removed from security" effect

        #region Hashtable Setting

        Hashtable hashtable = new Hashtable()
        {
            {"Player", _player},
            {"SkillInfo",_refSkillInfos },
            {"CardEffect",_cardEffect}
        };

        #endregion

        if (_refSkillInfos == null)
        {
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(hashtable, EffectTiming.OnLoseSecurity));
        }
        else
        {
            foreach (SkillInfo skillInfo in AutoProcessing.GetSkillInfos(hashtable, EffectTiming.OnLoseSecurity))
            {
                _refSkillInfos.Add(skillInfo);
            }
        }

        #endregion
    }
}

#endregion


#region Add Security

public class IAddSecurity
{
    public IAddSecurity(CardSource source, bool faceUp = false)
    {
        _player = source.Owner;
        _cardSource = source;
        _faceUp = faceUp;
    }

    Player _player { get; set; }
    CardSource _cardSource { get; set; }
    bool _faceUp { get; set; }

    public IEnumerator AddSecurity()
    {
        GManager.OnSecurityStackChanged?.Invoke(_player);

        #region "When security cards are added" effect

        Hashtable hashtable = new Hashtable()
        {
            {"Player", _player},
            {"CardSources", new List<CardSource> { _cardSource } },
            {"FaceUp", _faceUp }
        };

        yield return ContinuousController.instance.StartCoroutine(
            GManager.instance.autoProcessing.StackSkillInfos(
                hashtable, EffectTiming.OnAddSecurity));

        #endregion

        #region "When face up cards are added"

        if (!_cardSource.IsFlipped)
        {
            Hashtable faceUpHashtable = new Hashtable()
            {
                {"Player", _player},
                {"CardSources", new List<CardSource> { _cardSource } }
            };

            yield return ContinuousController.instance.StartCoroutine(
                GManager.instance.autoProcessing.StackSkillInfos(
                    faceUpHashtable, EffectTiming.OnFaceUpSecurityIncreased));
        }

        #endregion
    }
}

#endregion

#region Flip Security Face Up

public class IFlipSecurity
{
    public IFlipSecurity(CardSource source)
    {
        _player = source.Owner;
        _cardSource = source;
    }

    Player _player { get; set; }
    CardSource _cardSource { get; set; }

    public IEnumerator FlipFaceUp()
    {
        if (!_player.SecurityCards.Contains(_cardSource) || !_cardSource.IsFlipped)
            yield break;

        _cardSource.SetFace();

        #region "When face up cards are added"

        #region Hashtable setting

        Hashtable hashtable = new Hashtable()
        {
            {"Player", _player},
            {"CardSources", new List<CardSource> { _cardSource } }
        };

        #endregion

        if (!_cardSource.IsFlipped)
        {
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(hashtable, EffectTiming.OnFaceUpSecurityIncreased));
        }
        #endregion
    }
}

#endregion

#region Suspend permanents

public class SuspendPermanentsClass
{
    private static WaitForSeconds _waitForSeconds0_3 = new WaitForSeconds(0.3f);

    public SuspendPermanentsClass(List<Permanent> permanents, Hashtable hashtable)
    {
        _permanents = permanents;
        _hashtable = hashtable;
    }

    public bool IsSuspended(Permanent permanent)
    {
        return SuspendedPermanents.Contains(permanent);
    }

    List<Permanent> _permanents { get; set; }
    public List<Permanent> SuspendedPermanents { get; private set; } = new List<Permanent>();
    Hashtable _hashtable { get; set; }

    public IEnumerator Tap()
    {
        if (_permanents.Count == 0) yield break;

        ICardEffect CardEffect = CardEffectCommons.GetCardEffectFromHashtable(_hashtable);

        bool IsBlock = CardEffectCommons.IsBlock(_hashtable);

        bool IsAttack = CardEffectCommons.IsAttack(_hashtable);

        List<Permanent> suspendTargetPermanents = _permanents.Filter(PermanentCondition);

        bool PermanentCondition(Permanent permanent)
        {
            if (permanent != null)
            {
                if (permanent.TopCard != null)
                {
                    if (permanent.IsSuspended)
                    {
                        return false;
                    }

                    if (!permanent.CanSuspend)
                    {
                        return false;
                    }

                    if (CardEffect != null)
                    {
                        if (permanent.TopCard.CanNotBeAffected(CardEffect))
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        foreach (Permanent permanent in suspendTargetPermanents)
        {
            permanent.IsSuspended = true;

            permanent.DPWhenSuspended = permanent.DP;

            if (permanent.ShowingPermanentCard != null)
            {
                permanent.ShowingPermanentCard.ShowPermanentData(true);
            }

            SuspendedPermanents.Add(permanent);
        }

        if (suspendTargetPermanents.Count >= 1)
        {
            #region "Effects when permanents suspend

            #region Hashtable Setting

            Hashtable _hashtable = new Hashtable(){
                {"Permanents", suspendTargetPermanents},
                {"IsBlock", IsBlock}
            };

            if (CardEffect != null)
            {
                _hashtable.Add("CardEffect", CardEffect);
            }

            #endregion

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(_hashtable, EffectTiming.OnTappedAnyone));

            #endregion

            yield return _waitForSeconds0_3;
        }
    }
}

#endregion

#region Unsuspend permanents

public class IUnsuspendPermanents
{
    private static WaitForSeconds _waitForSeconds0_3 = new WaitForSeconds(0.3f);

    public IUnsuspendPermanents(List<Permanent> permanents, ICardEffect cardEffect)
    {
        _permanents = permanents.Clone().Filter(CardEffectCommons.IsPermanentExistsOnBattleArea);
        _cardEffect = cardEffect;
    }

    List<Permanent> _permanents { get; set; }
    ICardEffect _cardEffect { get; set; }

    public IEnumerator Unsuspend()
    {
        //Permanent list that will unsuspend
        List<Permanent> untappedPermanets = _permanents.Filter((permanent) =>
            permanent != null
            && permanent.TopCard != null
            && permanent.IsSuspended
            && permanent.CanUnsuspend
            && (_cardEffect == null || !permanent.TopCard.CanNotBeAffected(_cardEffect)));

        #region "When permanents would unsuspend" effect

        #region Hashtable Setting

        Hashtable hashtable1 = new Hashtable()
        {
            {"CardEffect", _cardEffect},
            {"Permanents", untappedPermanets},
        };

        #endregion

        List<SkillInfo> skillInfos = AutoProcessing.GetSkillInfos(hashtable1, EffectTiming.WhenUntapAnyone);

        if (skillInfos.Count >= 1)
        {
            foreach (SkillInfo skillInfo in skillInfos)
            {
                GManager.instance.autoProcessing_CutIn.PutStackedSkill(skillInfo);
            }

            foreach (Permanent permanent in untappedPermanets)
            {
                permanent.ShowUnsuspendEffect();
            }

            //cut in effects
            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing_CutIn.TriggeredSkillProcess(false, AutoProcessing.HasExecutedSameEffect));

            untappedPermanets.ForEach(permanent =>
            {
                if (permanent.ShowingPermanentCard != null)
                {
                    permanent.ShowingPermanentCard.WillUntapObject.SetActive(false);
                }
            });
        }

        #endregion

        // fix unsuspend target permanents
        List<Permanent> untappedPermanets_Fixed = untappedPermanets.Filter((permanent) =>
            permanent != null
            && permanent.TopCard != null
            && permanent.IsSuspended
            && permanent.CanUnsuspend
            && (_cardEffect == null || !permanent.TopCard.CanNotBeAffected(_cardEffect)));

        if (untappedPermanets_Fixed.Count >= 1)
        {
            foreach (Permanent permanent in untappedPermanets_Fixed)
            {
                permanent.IsSuspended = false;

                if (permanent.ShowingPermanentCard != null)
                {
                    permanent.ShowingPermanentCard.ShowPermanentData(true);
                }
            }

            #region "When permanents are unsuspended" effect

            #region Hashtable Setting

            Hashtable hashtable2 = new Hashtable()
            {
                {"CardEffect", _cardEffect},
                {"Permanents", untappedPermanets_Fixed},
            };

            #endregion

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(hashtable2, EffectTiming.OnUnTappedAnyone));

            #endregion

            yield return _waitForSeconds0_3;
        }
    }
}

#endregion

#region Trash cards from deck top

public class ITrashDeckCards
{
    public ITrashDeckCards(List<CardSource> cardSources, ICardEffect cardEffect)
    {
        this.cardSources = new List<CardSource>();

        foreach (CardSource cardSource in cardSources)
        {
            this.cardSources.Add(cardSource);
        }

        this.cardEffect = cardEffect;
    }

    List<CardSource> cardSources { get; set; } = new List<CardSource>();
    ICardEffect cardEffect { get; set; } = null;

    public IEnumerator TrashDeckCards()
    {
        List<CardSource> trashCards = new List<CardSource>();

        foreach (CardSource cardSource in cardSources)
        {
            if (cardSource.Owner.LibraryCards.Contains(cardSource))
            {
                trashCards.Add(cardSource);
            }
        }

        if (trashCards.Count >= 1)
        {
            foreach (CardSource cardSource in trashCards)
            {
                yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddTrashCard(cardSource));
            }

            #region "When cards are trashed from security" effect

            #region Hashtable setting

            Hashtable hashtable = new Hashtable()
            {
                {"DiscardedCards", trashCards},
                {"CardEffect", cardEffect},
            };

            #endregion

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing.StackSkillInfos(
                hashtable, EffectTiming.OnDiscardLibrary));

            #endregion
        }
    }
}

#endregion

#region Overflow of ace

public class AceOverflowClass
{
    public AceOverflowClass(List<CardSource> cardSources)
    {
        _cardSources = cardSources.Clone();
    }

    List<CardSource> _cardSources = new List<CardSource>();

    public IEnumerator Overflow()
    {
        _cardSources = _cardSources
        .Filter(cardSource => cardSource.IsACE && !cardSource.IsFlipped && CardEffectCommons.IsExistOnBattleArea(cardSource) || CardEffectCommons.IsExistOnBreedingAreaDigimon(cardSource))
        .OrderBy(cardSource => cardSource.Owner == GManager.instance.turnStateMachine.gameContext.TurnPlayer ? -1 : 1)
        .ToList();

        foreach (CardSource cardSource in _cardSources)
        {
            yield return ContinuousController.instance.StartCoroutine(cardSource.Owner.AddMemory(-cardSource.OverflowMemory, null));

            string log = $"\nOverflow -{cardSource.OverflowMemory}:\n{cardSource.BaseENGCardNameFromEntity}({cardSource.CardID})\n";

            PlayLog.OnAddLog?.Invoke(log);
        }
    }
}

#endregion

#region ReturnStackToLibrary

public class IReturnStackToLibrary
{
    /// <summary>
    /// Return Stack To Library Class
    /// </summary>
    /// <param name="permanent">Target Permanent</param>
    /// <param name="ReturnCount">Amount of stacked cards to return to the top of the library</param>
    /// <param name="cardEffect">Card Effect</param>
    public IReturnStackToLibrary(Permanent permanent, int ReturnCount, ICardEffect cardEffect)
    {
        _permanent = permanent;
        _returnCount = ReturnCount;
        _cardEffect = cardEffect;
    }

    Permanent _permanent = null;
    int _returnCount;
    ICardEffect _cardEffect = null;

    public IEnumerator ReturnStackToLibrary()
    {
        if (_cardEffect == null) yield break;
        if (_cardEffect.EffectSourceCard == null) yield break;
        if (_permanent == null) yield break;
        if (_permanent.TopCard == null) yield break;
        if (_permanent.ImmuneFromStackReturnToLibrary(_cardEffect)) yield break;
        if (_permanent.TopCard.CanNotBeAffected(_cardEffect)) yield break;

        int count = Math.Min(_permanent.StackCards.Count, _returnCount);

        if (count >= 1)
        {
            List<CardSource> returnedCards = _permanent.StackCards.GetRange(0, count);

            returnedCards.Reverse();

            yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddLibraryTopCards(returnedCards, cardEffect: _cardEffect));
        }
    }
}

#endregion

#region TrashStack

public class ITrashStack
{
    /// <summary>
    /// Trash Stack Class
    /// </summary>
    /// <param name="permanent">Target Permanent</param>
    /// <param name="TrashCount">Amount of cards to trash</param>
    /// <param name="cardEffect">Card Effect</param>
    /// <param name="fromTop">Should trashing start from top, true by default</param>
    public ITrashStack(Permanent permanent, int TrashCount, ICardEffect cardEffect, bool fromTop = true)
    {
        _permanent = permanent;
        _trashCount = TrashCount;
        _cardEffect = cardEffect;
        _fromTop = fromTop;
    }

    Permanent _permanent = null;
    int _trashCount;
    ICardEffect _cardEffect = null;
    bool _fromTop;

    public IEnumerator TrashStack()
    {
        if (_cardEffect == null) yield break;
        if (_cardEffect.EffectSourceCard == null) yield break;
        if (_permanent == null) yield break;
        if (_permanent.TopCard == null) yield break;
        if (_permanent.ImmuneFromStackTrashing(_cardEffect)) yield break;
        if (_permanent.TopCard.CanNotBeAffected(_cardEffect)) yield break;

        _trashCount = Math.Min(_permanent.StackCards.Count, _trashCount);

        if (_trashCount >= 1)
        {
            int count = 0;

            List<CardSource> selectedCards = new List<CardSource>();

            while (true)
            {
                bool StopCondition()
                {
                    if (_permanent.HasNoDigivolutionCards)
                    {
                        return true;
                    }

                    if (count >= _trashCount)
                    {
                        return true;
                    }

                    return false;
                }

                if (StopCondition())
                {
                    break;
                }

                if (count == 0)
                {
                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().CreateDebuffEffect(_permanent));
                }

                CardSource cardSource = _permanent.TopCard;

                selectedCards.Add(cardSource);

                yield return ContinuousController.instance.StartCoroutine(new AceOverflowClass(new List<CardSource>() { cardSource }).Overflow());

                yield return ContinuousController.instance.StartCoroutine(CardObjectController.RemoveFromAllArea(cardSource));

                if (!cardSource.IsToken)
                {
                    yield return ContinuousController.instance.StartCoroutine(CardObjectController.AddTrashCard(cardSource));
                }

                _permanent.ShowingPermanentCard.ShowPermanentData(true);
                yield return ContinuousController.instance.StartCoroutine(GManager.instance.GetComponent<Effects>().RemoveDigivolveRootEffect(cardSource, _permanent));

                _permanent.TopCard.SetChangedLocationTime();//register that the new topcard just became a top card for the purpose of the start of timestamped continuous effects

                count++;
            }

            #region "When Top Card is Trashed" effect

            #region Hashtable Setting

            System.Collections.Hashtable hashtable = new System.Collections.Hashtable()
                        {
                            {"Permanent", _permanent},
                            {"CardSources", selectedCards}
                        };

            #endregion

            yield return ContinuousController.instance.StartCoroutine(GManager.instance.autoProcessing
                .StackSkillInfos(hashtable, EffectTiming.WhenTopCardTrashed));

            #endregion

            #region add log

            if (selectedCards.Count >= 1)
            {
                string log = "";

                log += $"\nStack Trashed :";

                foreach (CardSource cardSource in selectedCards)
                {
                    if (cardSource != null)
                    {
                        log += $"\n{cardSource.BaseENGCardNameFromEntity}({cardSource.CardID})";
                    }
                }

                log += "\n";

                PlayLog.OnAddLog?.Invoke(log);
            }

            #endregion
        }
    }
}

#endregion
