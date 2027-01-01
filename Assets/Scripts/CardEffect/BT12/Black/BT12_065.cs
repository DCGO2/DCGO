using System.Collections;
using System.Collections.Generic;
using System.Linq;

// Sephirothmon
namespace DCGO.CardEffects.BT12
{
    public class BT12_065 : CEntity_Effect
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
                    digivolutionCost: 3,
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

            #region Alternate Digivolution Condition - Mercurymon
            if (timing == EffectTiming.None)
            {
                bool PermanentCondition(Permanent targetPermanent)
                {
                    return targetPermanent.TopCard.CardNames.Contains("Mercurymon");
                }

                cardEffects.Add(CardEffectFactory.AddSelfDigivolutionRequirementStaticEffect(permanentCondition: PermanentCondition, digivolutionCost: 1, ignoreDigivolutionRequirement: false, card: card, condition: null));
            }
            #endregion

            #region When Digivolving
            if (timing == EffectTiming.OnEnterFieldAnyone)
            {
                ActivateClass activateClass = new ActivateClass();
                activateClass.SetUpICardEffect("Opponent's 1 Digimon get effects", CanUseCondition, card);
                activateClass.SetUpActivateClass(CanActivateCondition, ActivateCoroutine, -1, false, EffectDescription());
                cardEffects.Add(activateClass);

                string EffectDescription()
                {
                    return "[When Digivolving] Until the end of your opponent's turn, 1 of your opponent's Digimon gains \"[Start of Your Main Phase] Attack with this Digimon.\"";
                }

                bool CanSelectPermanentCondition(Permanent permanent)
                {
                    return CardEffectCommons.IsPermanentExistsOnOpponentBattleAreaDigimon(permanent, card);
                }

                bool CanUseCondition(Hashtable hashtable)
                {
                    return CardEffectCommons.IsExistOnBattleAreaTrigger(card, activateClass)
                        && CardEffectCommons.CanTriggerWhenDigivolving(hashtable, card);
                }

                bool CanActivateCondition(Hashtable hashtable)
                {
                    return CardEffectCommons.IsExistOnBattleAreaActivate(card, activateClass);
                }

                IEnumerator ActivateCoroutine(Hashtable _hashtable)
                {
                    if (CardEffectCommons.HasMatchConditionPermanent(CanSelectPermanentCondition))
                    {
                        SelectPermanentEffect selectPermanentEffect = GManager.instance.GetComponent<SelectPermanentEffect>();

                        selectPermanentEffect.SetUp(
                            selectPlayer: card.Owner,
                            canTargetCondition: CanSelectPermanentCondition,
                            canTargetCondition_ByPreSelecetedList: null,
                            canEndSelectCondition: null,
                            maxCount: 1,
                            canNoSelect: false,
                            canEndNotMax: false,
                            selectPermanentCoroutine: null,
                            afterSelectPermanentCoroutine: null,
                            mode: SelectPermanentEffect.Mode.Taunt,
                            cardEffect: activateClass);

                        selectPermanentEffect.SetUpCustomMessage("Select 1 Digimon that will get effects.", "The opponent is selecting 1 Digimon that will get effects.");

                        yield return ContinuousController.instance.StartCoroutine(selectPermanentEffect.Activate());
                    }
                }
            }
            #endregion

            return cardEffects;
        }
    }
}