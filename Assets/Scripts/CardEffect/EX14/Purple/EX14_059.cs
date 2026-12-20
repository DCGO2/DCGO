using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Lilithmon
namespace DCGO.CardEffects.EX14
{
    public class EX14_059 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            #region Alternate Digivolution Requirement
            if (timing == EffectTiming.None)
            {
                static bool PermanentCondition(Permanent targetPermanent)
                {
                    return targetPermanent.TopCard.EqualsTraits("Beastkin") || targetPermanent.TopCard.HasFallenAngelTraits || targetPermanent.TopCard.EqualsTraits("Lust");
                }

                cardEffects.Add(CardEffectFactory.AddSelfDigivolutionRequirementStaticEffect(permanentCondition: PermanentCondition, digivolutionCost: 3, ignoreDigivolutionRequirement: false, card: card, condition: null, level: 5));
            }
            #endregion

            #region Shared OP / WD / WA / Counter
            string SharedEffectName = "May play a level 5- [Mammal]/[Wizard]/[Dark Animal]/[Lust] from hand or trash for free";

            string SharedEffectHash = "EX14_059_OP_WD_WA_C";

            string SharedEffectDescription(string tag) => $"[{tag}] [Once Per Turn] You may play 1 play cost 5 or lower [Mammal], [Wizard], [Dark Animal] or [Lust] trait card from your hand or trash without paying the cost.";

            bool PlayableCardCondition(CardSource cardSource)
            {
                return cardSource.HasPlayCost
                    && cardSource.BasePlayCostFromEntity <= 5
                    && cardSource.EqualsAnyTrait("Mammal", "Wizard", "Dark Animal", "Lust");
            }

            bool SharedActivateCondition(Hashtable hashtable, ActivateClass activateClass)
            {
                return CardEffectCommons.HasMatchConditionOwnersHand(card, PlayableCardCondition)
                    || CardEffectCommons.HasMatchConditionOwnersCardInTrash(card, PlayableCardCondition);
            }

            IEnumerator SharedActivateCoroutine(Hashtable hashtable, ActivateClass activateClass)
            {
                bool canPlayFromHand = CardEffectCommons.HasMatchConditionOwnersHand(card, PlayableCardCondition);
                bool canPlayFromTrash = CardEffectCommons.HasMatchConditionOwnersCardInTrash(card, PlayableCardCondition);

                bool shouldPlay = true;
                SelectCardEffect.Root root = SelectCardEffect.Root.None;

                if (canPlayFromHand && canPlayFromTrash)
                {
                    List<SelectionElement<int>> selectionElements = new List<SelectionElement<int>>()
                    {
                        new(message: "Play from hand", value: 1, spriteIndex: 0),
                        new(message: "Play from trash", value: 2, spriteIndex: 0),
                        new(message: "Don't play a card", value: 3, spriteIndex: 1),
                    };

                    GManager.instance.userSelectionManager.SetIntSelection(selectionElements: selectionElements, selectPlayer: card.Owner, selectPlayerMessage: "Will you play a [Mammal]/[Wizard]/[Dark Animal]/[Lust] card?", notSelectPlayerMessage: "The opponent is choosing whether to play a [Mammal]/[Wizard]/[Dark Animal]/[Lust] card.");
                    yield return ContinuousController.instance.StartCoroutine(GManager.instance.userSelectionManager.WaitForEndSelect());

                    int selected = GManager.instance.userSelectionManager.SelectedIntValue;

                    shouldPlay = selected != 3;
                    root = selected == 1 ? SelectCardEffect.Root.Hand : SelectCardEffect.Root.Trash;
                }
                else
                {
                    root = canPlayFromHand ? SelectCardEffect.Root.Hand : SelectCardEffect.Root.Trash;
                }

                if (shouldPlay)
                {
                    yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.PlayByEffect(
                        canTargetCondition: PlayableCardCondition,
                        root: root,
                        cardEffect: activateClass,
                        payCost: false,
                        afterSelectCardCoroutine: AfterSelectCardCoroutine));

                    IEnumerator AfterSelectCardCoroutine(List<CardSource> cardSources)
                    {
                        if (!cardSources.Any())
                        {
                            activateClass.RemoveUse();
                        }
                        yield return null;
                    }
                }
                else
                {
                    activateClass.RemoveUse();
                }
            }

            CardEffectFactory.ActivateClassesForSharedEffects(ref cardEffects, timing, card,
                SharedEffectName,
                SharedActivateCoroutine,
                SharedEffectDescription,
                additionalActivateCondition: SharedActivateCondition,
                optional: false,
                isSkippable: true,
                maxCountPerTurn: 1,
                hashValue: SharedEffectHash,
                onPlay: true,
                whenDigivolving: true,
                whenAttacking: true,
                counter: true);
            #endregion

            #region When Play make battle
            if (timing == EffectTiming.OnEnterFieldAnyone)
            {
                ActivateClass activateClass = new ActivateClass();
                activateClass.SetUpICardEffect("May make 2 digimon battle", CanUseCondition, card);
                activateClass.SetUpActivateClass(CanActivateCondition, ActivateCoroutine, 1, false, EffectDescription());
                activateClass.SetIsSkippable(true);
                activateClass.SetHashString("EX14_059_Make_Battle");
                cardEffects.Add(activateClass);

                string EffectDescription()
                    => "[All Turns] [Once Per Turn] When effects play any Digimon or Tamers, you may have 2 Digimon battle.";

                bool CanSelectPermanentCondition(Permanent permanent) => CardEffectCommons.IsPermanentExistsOnBattleAreaDigimon(permanent);

                bool CanUseCondition(Hashtable hashtable)
                {
                    return CardEffectCommons.IsExistOnBattleAreaTrigger(card, activateClass)
                        && CardEffectCommons.CanTriggerOnPermanentPlay(hashtable, PermanentCondition)
                        && CardEffectCommons.IsByEffect(hashtable, null);
                }

                bool PermanentCondition(Permanent permanent)
                {
                    return CardEffectCommons.IsPermanentExistsOnBattleArea(permanent)
                        && (permanent.IsDigimon || permanent.IsTamer);
                }

                bool CanActivateCondition(Hashtable hashtable)
                {
                    return CardEffectCommons.IsExistOnBattleAreaActivate(card, activateClass)
                        && CardEffectCommons.MatchConditionPermanentCount(CanSelectPermanentCondition) >= 2;
                }

                IEnumerator ActivateCoroutine(Hashtable hashtable)
                {
                    SelectPermanentEffect selectPermanentEffect = GManager.instance.GetComponent<SelectPermanentEffect>();
                    selectPermanentEffect.SetUp(
                        selectPlayer: card.Owner,
                        canTargetCondition: CanSelectPermanentCondition,
                        canTargetCondition_ByPreSelecetedList: null,
                        canEndSelectCondition: null,
                        maxCount: 2,
                        canNoSelect: true,
                        canEndNotMax: false,
                        selectPermanentCoroutine: null,
                        afterSelectPermanentCoroutine: AfterSelectPermanentCoroutine,
                        mode: SelectPermanentEffect.Mode.Bounce,
                        cardEffect: activateClass);

                    selectPermanentEffect.SetUpCustomMessage("Select 2 Digimon to have them battle", "The opponent is selecting Digimon to make battle");
                    yield return ContinuousController.instance.StartCoroutine(selectPermanentEffect.Activate());

                    IEnumerator AfterSelectPermanentCoroutine(List<Permanent> permanents)
                    {
                        if (permanents.Count == 2)
                        {
                            yield return ContinuousController.instance.StartCoroutine(new IBattle(permanents[0], permanents[1], null, true).Battle());
                        }
                        else
                        {
                            activateClass.RemoveUse();
                        }
                    }
                }
            }
            #endregion

            #region Trash Security
            if (timing == EffectTiming.OnDestroyedAnyone)
            {
                ActivateClass activateClass = new ActivateClass();
                activateClass.SetUpICardEffect("Trash your opponent's top security card", CanUseCondition, card);
                activateClass.SetUpActivateClass(CanActivateCondition, ActivateCoroutine, 1, false, EffectDescription());
                activateClass.SetHashString("EX14_059_Trash_Security");
                cardEffects.Add(activateClass);

                string EffectDescription()
                {
                    return "[All Turns] [Once Per Turn] When other Digimon are deleted, trash your opponent's top security card.";
                }

                bool PermanentCondition(Permanent permanent)
                {
                    return CardEffectCommons.IsPermanentExistsOnBattleAreaDigimon(permanent)
                        && permanent != card.PermanentOfThisCard();
                }

                bool CanUseCondition(Hashtable hashtable)
                {
                    return CardEffectCommons.IsExistOnBattleAreaTrigger(card, activateClass)
                        && CardEffectCommons.CanTriggerOnPermanentDeleted(hashtable, PermanentCondition, activateClass);
                }

                bool CanActivateCondition(Hashtable hashtable)
                {
                    return CardEffectCommons.IsExistOnBattleAreaActivate(card, activateClass);
                }

                IEnumerator ActivateCoroutine(Hashtable hashtable)
                {
                    yield return ContinuousController.instance.StartCoroutine(new IDestroySecurity(
                        player: card.Owner.Enemy,
                        destroySecurityCount: 1,
                        cardEffect: activateClass,
                        fromTop: true).DestroySecurity());
                }
            }
            #endregion

            #region Assembly
            if (timing == EffectTiming.None)
            {
                AddAssemblyConditionClass addAssemblyConditionClass = new AddAssemblyConditionClass();
                addAssemblyConditionClass.SetUpICardEffect("Assembly", CanUseCondition, card);
                addAssemblyConditionClass.SetUpAddAssemblyConditionClass(getAssemblyCondition: GetAssembly);
                addAssemblyConditionClass.SetNotShowUI(true);
                cardEffects.Add(addAssemblyConditionClass);

                bool CanUseCondition(Hashtable hashtable)
                    => true;

                AssemblyCondition GetAssembly(CardSource cardSource)
                {
                    if (cardSource == card)
                    {
                        AssemblyConditionElement element = new AssemblyConditionElement(CanSelectCardCondition);

                        bool CanSelectCardCondition(CardSource cardSource)
                            => cardSource != null
                                && cardSource.Owner == card.Owner
                                && cardSource.IsDigimon
                                && cardSource.HasLevel
                                && cardSource.EqualsTraits("Lust");

                        bool CanTargetCondition_ByPreSelecetedList(List<CardSource> cardSources, CardSource cardSource)
                        {
                            List<int> cardLevels = new List<int>();

                            foreach (CardSource cardSource1 in cardSources)
                            {
                                if (!cardLevels.Contains(cardSource1.Level))
                                {
                                    cardLevels.Add(cardSource1.Level);
                                }
                                foreach (int level in cardSource1.Level_Assembly)
                                {
                                    if (!cardLevels.Contains(level))
                                    {
                                        cardLevels.Add(level);
                                    }
                                }
                            }

                            return !cardLevels.Contains(cardSource.Level)
                                && !cardSource.Level_Assembly.Some(level => cardLevels.Contains(level));
                        }

                        AssemblyCondition assemblyCondition = new AssemblyCondition(
                            element: element,
                            CanTargetCondition_ByPreSelecetedList: CanTargetCondition_ByPreSelecetedList,
                            selectMessage: "3 [Lust] trait Digimon cards w/different levels",
                            elementCount: 3,
                            reduceCost: 5);

                        return assemblyCondition;
                    }

                    return null;
                }
            }
            #endregion

            return cardEffects;
        }
    }
}
