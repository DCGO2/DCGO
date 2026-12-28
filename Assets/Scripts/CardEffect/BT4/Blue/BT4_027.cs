using System.Collections;
using System.Collections.Generic;
using System.Linq;

// KendoGarurumon
public class BT4_027 : CEntity_Effect
{
    public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
    {
        List<ICardEffect> cardEffects = new List<ICardEffect>();

        #region Alternate Digivolution Condition - Blue Tamer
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
                cardColor: CardColor.Blue,
                asADigimon: true));
        }
        #endregion

        #region Treat this Tamer as a level 3 blue Digimon for this digivolution attempt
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
                "Treat this Tamer as a level 3 blue Digimon for this digivolution attempt",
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
                    color: CardColor.Blue,
                    activateClass: activateClass);
            }

            cardEffects.Add(activateClass);
        }
        #endregion

        #region When Attacking
        if (timing == EffectTiming.OnAllyAttack)
        {
            ActivateClass activateClass = new ActivateClass();
            activateClass.SetUpICardEffect("Return 1 level 3 Digimon to hand", CanUseCondition, card);
            activateClass.SetUpActivateClass(CanActivateCondition, ActivateCoroutine, -1, false, EffectDescription());
            cardEffects.Add(activateClass);

            string EffectDescription()
            {
                return "[When Attacking] Return 1 of your opponent's level 3 Digimon to its owner's hand. Trash all of the digivolution cards of that Digimon.";
            }

            bool CanSelectPermanentCondition(Permanent permanent)
            {
                return CardEffectCommons.IsPermanentExistsOnOpponentBattleAreaDigimon(permanent, card)
                    && permanent.TopCard.HasLevel
                    && permanent.Level == 3;
            }

            bool CanUseCondition(Hashtable hashtable)
            {
                return CardEffectCommons.IsExistOnBattleAreaTrigger(card, activateClass)
                    && CardEffectCommons.CanTriggerOnAttack(hashtable, card);
            }

            bool CanActivateCondition(Hashtable hashtable)
            {
                return CardEffectCommons.IsExistOnBattleAreaActivate(card, activateClass)
                    && CardEffectCommons.HasMatchConditionPermanent(CanSelectPermanentCondition);
            }

            IEnumerator ActivateCoroutine(Hashtable _hashtable)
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
                    mode: SelectPermanentEffect.Mode.Bounce,
                    cardEffect: activateClass);

                yield return ContinuousController.instance.StartCoroutine(selectPermanentEffect.Activate());
            }
        }
        #endregion

        return cardEffects;
    }
}
