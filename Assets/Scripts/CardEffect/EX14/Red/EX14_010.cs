using System.Collections;
using System.Collections.Generic;
using System.Linq;

// GeoGreymon
namespace DCGO.CardEffects.EX14
{
    public class EX14_010 : CEntity_Effect
    {
        public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
        {
            List<ICardEffect> cardEffects = new List<ICardEffect>();

            #region Alternate Digivolution Requirement - Lv.3 w/[TERMINAL] trait
            if (timing == EffectTiming.None)
            {
                static bool PermanentCondition(Permanent targetPermanent)
                    => targetPermanent.TopCard.EqualsTraits("TERMINAL");

                cardEffects.Add(CardEffectFactory.AddSelfDigivolutionRequirementStaticEffect(
                    permanentCondition: PermanentCondition,
                    digivolutionCost: 2,
                    ignoreDigivolutionRequirement: false,
                    card: card,
                    condition: null,
                    level: 3));
            }
            #endregion

            #region Raid
            if (timing == EffectTiming.OnAllyAttack)
            {
                cardEffects.Add(CardEffectFactory.RaidSelfEffect(isInheritedEffect: false, card: card, condition: null));
            }
            #endregion

            #region When Digivolving
            if (timing == EffectTiming.OnEnterFieldAnyone)
            {
                bool SameNameAsOwnTamer(CardSource cardSource)
                    => card.Owner.GetBattleAreaPermanents()
                        .Where(permanent => permanent.IsTamer && permanent.TopCard != null)
                        .Any(permanent => permanent.TopCard.CardNames.Any(cardSource.EqualsCardName));

                bool CanSelectCardCondition(CardSource cardSource, ActivateClass activateClass)
                    => cardSource.IsTamer
                        && cardSource.EqualsTraits("TERMINAL")
                        && !SameNameAsOwnTamer(cardSource)
                        && CardEffectCommons.CanPlayAsNewPermanent(cardSource, false, activateClass);

                bool AdditionalActivateCondition(Hashtable hashtable, ActivateClass activateClass)
                    => CardEffectCommons.HasMatchConditionOwnersHand(card, cardSource => CanSelectCardCondition(cardSource, activateClass));

                IEnumerator ActivateCoroutine(Hashtable hashtable, ActivateClass activateClass)
                {
                    yield return ContinuousController.instance.StartCoroutine(CardEffectCommons.PlayByEffect(
                        canTargetCondition: cardSource => CanSelectCardCondition(cardSource, activateClass),
                        root: SelectCardEffect.Root.Hand,
                        cardEffect: activateClass,
                        payCost: false));
                }

                cardEffects.Add(CardEffectFactory.WhenDigivolvingClass(
                    card,
                    "May play 1 [TERMINAL] Tamer from hand for free",
                    ActivateCoroutine,
                    "[When Digivolving] You may play 1 Tamer card with the [TERMINAL] trait from your hand without paying the cost. This effect can't play cards with the same name as any of your Tamers.",
                    optional: true,
                    additionalActivateCondition: AdditionalActivateCondition));
            }
            #endregion

            #region Inherited - Raid
            if (timing == EffectTiming.OnAllyAttack)
            {
                cardEffects.Add(CardEffectFactory.RaidSelfEffect(isInheritedEffect: true, card: card, condition: null));
            }
            #endregion

            return cardEffects;
        }
    }
}
