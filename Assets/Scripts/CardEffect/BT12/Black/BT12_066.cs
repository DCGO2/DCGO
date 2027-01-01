using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Mercurymon
namespace DCGO.CardEffects.BT12
{
    public class BT12_066 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            #region Alternate Digivolution Condition - Black Tamer
            if (timing == EffectTiming.None)
            {
                bool Condition()
                {
                    return card.Owner.HandCards.Contains(card);
                }

                bool PermanentCondition(Permanent targetPermanent)
                {
                    return targetPermanent.IsTamer;
                }

                cardEffects.Add(CardEffectFactory.AddSelfDigivolutionRequirementStaticEffect(
                    permanentCondition: PermanentCondition,
                    digivolutionCost: 2,
                    ignoreDigivolutionRequirement: false,
                    card: card,
                    condition: Condition,
                    cardColor: CardColor.Black,
                    asADigimon: true));
            }
            #endregion

            #region Treat this Tamer as a level 3 black Digimon for this digivolution attempt
            if (timing == EffectTiming.BeforePayCost)
            {
                bool CanUseCondition(Hashtable hashtable)
                {
                    if (CardEffectCommons.IsExistOnHand(card))
                    {
                        bool PermanentCondition(Permanent targetPermanent)
                        {
                            return targetPermanent.IsTamer;
                        }

                        bool CardCondition(CardSource cardSource)
                        {
                            return cardSource == card;
                        }

                        return CardEffectCommons.CanTriggerWhenPermanentWouldDigivolve(
                            hashtable,
                            PermanentCondition,
                            CardCondition);
                    }

                    return false;
                }

                ActivateClass activateClass = new ActivateClass();

                activateClass.SetUpICardEffect(
                    "Treat this Tamer as a level 3 black Digimon for this digivolution attempt",
                    CanUseCondition,
                    card);

                activateClass.SetUpActivateClass(
                    null,
                    ActivateCoroutine,
                    -1,
                    false,
                    "");

                activateClass.SetIsBackgroundProcess(true);

                IEnumerator ActivateCoroutine(Hashtable hashtable)
                {
                    List<Permanent> targetPermanents =
                        CardEffectCommons.GetPermanentsFromHashtable(hashtable);

                    if (targetPermanents == null || targetPermanents.Count == 0)
                        yield break;

                    Permanent targetPermanent = targetPermanents.FirstOrDefault(
                        permanent => permanent != null && permanent.IsTamer);

                    if (targetPermanent == null)
                        yield break;

                    yield return CardEffectCommons.BecomeDigimonForDigivolutionAttempt(
                        targetPermanent: targetPermanent,
                        level: 3,
                        color: CardColor.Black,
                        activateClass: activateClass);
                }

                cardEffects.Add(activateClass);
            }
            #endregion

            #region Alternate Digivolution Condition - Sephirothmon
            if (timing == EffectTiming.None)
            {
                bool PermanentCondition(Permanent targetPermanent)
                {
                    return targetPermanent.TopCard.CardNames.Contains("Sephirothmon");
                }

                cardEffects.Add(CardEffectFactory.AddSelfDigivolutionRequirementStaticEffect(permanentCondition: PermanentCondition, digivolutionCost: 0, ignoreDigivolutionRequirement: false, card: card, condition: null));
            }
            #endregion

            #region Shared OP/WD
            string SharedEffectName = "Your 1 Digimon gains Blocker";

            CardEffectFactory.ActivateClassesForSharedEffects(
                ref cardEffects, timing, card,
                SharedEffectName,
                SharedActivateCoroutine,
                SharedEffectDescription,
                optional: false,
                onPlay: true,
                whenDigivolving: true);

            string SharedEffectDescription(string tag)
                => $"[{tag}] 1 of your Digimon gains <Blocker> until the end of your opponent's turn.";

            bool CanSelectPermanentCondition(Permanent permanent)
            {
                return CardEffectCommons.IsPermanentExistsOnOwnerBattleAreaDigimon(permanent, card);
            }

            IEnumerator SharedActivateCoroutine(Hashtable hashtable, ActivateClass activateClass)
            {
                if (!CardEffectCommons.HasMatchConditionPermanent(CanSelectPermanentCondition)) yield break;

                SelectPermanentEffect selectPermanentEffect = GManager.instance.GetComponent<SelectPermanentEffect>();

                selectPermanentEffect.SetUp(
                    selectPlayer: card.Owner,
                    canTargetCondition: CanSelectPermanentCondition,
                    canTargetCondition_ByPreSelecetedList: null,
                    canEndSelectCondition: null,
                    maxCount: 1,
                    canNoSelect: false,
                    canEndNotMax: false,
                    selectPermanentCoroutine: SelectPermanentCoroutine,
                    afterSelectPermanentCoroutine: null,
                    mode: SelectPermanentEffect.Mode.Custom,
                    cardEffect: activateClass);

                selectPermanentEffect.SetUpCustomMessage("Select 1 Digimon that will get Blocker.", "The opponent is selecting 1 Digimon that will get Blocker.");

                yield return ContinuousController.instance.StartCoroutine(selectPermanentEffect.Activate());

                IEnumerator SelectPermanentCoroutine(Permanent permanent)
                {
                    yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.GainBlocker(targetPermanent: permanent, effectDuration: EffectDuration.UntilOpponentTurnEnd, activateClass: activateClass));
                }
            }
            #endregion

            return cardEffects;
        }
    }
}