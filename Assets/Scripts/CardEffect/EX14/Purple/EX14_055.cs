using System;
using System.Collections;
using System.Collections.Generic;

// Beelzemon
namespace DCGO.CardEffects.EX14
{
    public class EX14_055 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            #region Alternate Digivolution Requirement - Lv.5 w/[Wizard]/[Gluttony] trait
            if (timing == EffectTiming.None)
            {
                static bool PermanentCondition(Permanent targetPermanent)
                    => targetPermanent.TopCard.HasWizardTraits
                        || targetPermanent.TopCard.EqualsTraits("Gluttony");

                cardEffects.Add(CardEffectFactory.AddSelfDigivolutionRequirementStaticEffect(
                    permanentCondition: PermanentCondition, digivolutionCost: 3, ignoreDigivolutionRequirement: false, card: card, condition: null, level: 5));
            }
            #endregion

            #region Alternate Digivolution Requirement - While 10+ cards in trash, Lv.3 w/[Impmon] in its name
            if (timing == EffectTiming.None)
            {
                static bool PermanentCondition(Permanent targetPermanent)
                    => targetPermanent.TopCard.HasImpmonName;

                bool Condition()
                    => card.Owner.TrashCards.Count >= 10;

                cardEffects.Add(CardEffectFactory.AddSelfDigivolutionRequirementStaticEffect(
                    permanentCondition: PermanentCondition, digivolutionCost: 4, ignoreDigivolutionRequirement: false, card: card, condition: Condition, level: 3));
            }
            #endregion

            #region Security A. +1
            if (timing == EffectTiming.None)
            {
                cardEffects.Add(CardEffectFactory.ChangeSelfSAttackStaticEffect(
                    changeValue: 1,
                    isInheritedEffect: false,
                    card: card,
                    condition: null));
            }
            #endregion

            #region Execute
            if (timing == EffectTiming.OnEndTurn)
            {
                cardEffects.Add(CardEffectFactory.ExecuteSelfEffect(isInheritedEffect: false, card: card, condition: null));
            }
            #endregion

            #region Decode
            if (timing == EffectTiming.WhenRemoveField)
            {
                bool SourceCondition(CardSource source)
                    => source.IsDigimon
                        && source.IsLevel3
                        && source.HasImpmonName;

                string[] decodeStrings = { "(Lv.3 w/[Impmon] in its name)", "Level 3 Digimon card with [Impmon] in its name" };
                cardEffects.Add(CardEffectFactory.DecodeSelfEffect(card: card, isInheritedEffect: false, decodeStrings: decodeStrings, sourceCondition: SourceCondition, condition: null));
            }
            #endregion

            #region Shared OP/WD/WA - OPT
            string SharedEffectName = "Trash the top 3 deck cards and <De-Digivolve 1> all opponent's Digimon, then with 10+ trash cards, attack target can't change";

            string SharedEffectDescription(string tag)
                => $"[{tag}] [Once Per Turn] Trash the top 3 cards of your deck and <De-Digivolve 1> all of your opponent's Digimon. Then, if your trash has 10 or more cards, this Digimon's attack target can't change for the turn.";

            IEnumerator SharedActivateCoroutine(Hashtable hashtable, ActivateClass activateClass)
            {
                yield return ContinuousController.instance.StartCoroutine(new IAddTrashCardsFromLibraryTop(3, card.Owner, activateClass).AddTrashCardsFromLibraryTop());

                yield return ContinuousController.instance.StartCoroutine(new IMassDegeneration(
                    card.Owner.Enemy.GetBattleAreaDigimons(), 1, activateClass).Degeneration());

                Permanent thisPermanent = card.PermanentOfThisCard();

                if (thisPermanent != null && card.Owner.TrashCards.Count >= 10)
                {
                    thisPermanent.UntilEachTurnEndEffects.Add(_timing => PermanentEffectFactory.CanNotSwitchAttackTargetEffect(thisPermanent, activateClass));
                }
            }

            CardEffectFactory.ActivateClassesForSharedEffects(
                ref cardEffects, timing, card,
                SharedEffectName,
                SharedActivateCoroutine,
                SharedEffectDescription,
                optional: false,
                maxCountPerTurn: 1,
                hashValue: "EX14_055_OP_WD_WA",
                onPlay: true,
                whenDigivolving: true,
                whenAttacking: true);
            #endregion

            #region All Turns - OPT - Deck trashed
            if (timing == EffectTiming.OnDiscardLibrary)
            {
                ActivateClass activateClass = new ActivateClass();
                activateClass.SetUpICardEffect("May delete up to 2 of opponent's Lv.4 or lower Digimon (+1 level per 10 trash cards)", CanUseCondition, card);
                activateClass.SetUpActivateClass(CanActivateCondition, ActivateCoroutine, 1, true, EffectDescription());
                activateClass.SetHashString("EX14_055_AT");
                cardEffects.Add(activateClass);

                string EffectDescription()
                    => "[All Turns] [Once Per Turn] When your deck is trashed from, you may delete up to 2 of your opponent's level 4 or lower Digimon. For every 10 cards in your trash, add 1 to the level maximum.";

                int MaxLevel()
                    => 4 + card.Owner.TrashCards.Count / 10;

                bool CanSelectPermanentCondition(Permanent permanent)
                    => CardEffectCommons.IsPermanentExistsOnOpponentBattleAreaDigimon(permanent, card)
                        && permanent.TopCard.HasLevel
                        && permanent.Level <= MaxLevel();

                bool CanUseCondition(Hashtable hashtable)
                    => CardEffectCommons.IsExistOnBattleAreaDigimonTrigger(card, activateClass)
                        && CardEffectCommons.CanTriggerWhenDiscardLibrary(hashtable, cardSource => cardSource.Owner == card.Owner);

                bool CanActivateCondition(Hashtable hashtable)
                    => CardEffectCommons.IsExistOnBattleAreaDigimonActivate(card, activateClass)
                        && CardEffectCommons.HasMatchConditionPermanent(CanSelectPermanentCondition);

                IEnumerator ActivateCoroutine(Hashtable _hashtable)
                {
                    int maxCount = Math.Min(2, CardEffectCommons.MatchConditionPermanentCount(CanSelectPermanentCondition));

                    SelectPermanentEffect selectPermanentEffect = GManager.instance.GetComponent<SelectPermanentEffect>();

                    selectPermanentEffect.SetUp(
                        selectPlayer: card.Owner,
                        canTargetCondition: CanSelectPermanentCondition,
                        canTargetCondition_ByPreSelecetedList: null,
                        canEndSelectCondition: null,
                        maxCount: maxCount,
                        canNoSelect: true,
                        canEndNotMax: true,
                        selectPermanentCoroutine: null,
                        afterSelectPermanentCoroutine: AfterSelectPermanentCoroutine,
                        mode: SelectPermanentEffect.Mode.Destroy,
                        cardEffect: activateClass);

                    selectPermanentEffect.SetUpCustomMessage($"Select up to {maxCount} level {MaxLevel()} or lower Digimon to delete.", "The opponent is selecting Digimon to delete.");

                    IEnumerator AfterSelectPermanentCoroutine(List<Permanent> selectedPermanents)
                    {
                        if (selectedPermanents.Count == 0) activateClass.RemoveUse();

                        yield return null;
                    }

                    yield return ContinuousController.instance.StartCoroutine(selectPermanentEffect.Activate());
                }
            }
            #endregion

            return cardEffects;
        }
    }
}
