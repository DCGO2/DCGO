using System.Collections;
using System.Collections.Generic;
using System;
using System.Linq;
using UnityEngine;

public partial class CardEffectCommons
{
    #region Target 1 Tamer becomes a Digimon for a digivolution attempt

    public static IEnumerator BecomeDigimonForDigivolutionAttempt(
        Permanent targetPermanent,
        int? level,
        CardColor? color,
        ICardEffect activateClass)
    {
        if (targetPermanent == null) yield break;
        if (!IsPermanentExistsOnBattleArea(targetPermanent)) yield break;
        if (activateClass == null) yield break;
        if (activateClass.EffectSourceCard == null) yield break;
        if (level < 0) yield break;

        CardSource card = activateClass.EffectSourceCard;

        bool PermanentCondition(Permanent permanent)
        {
            return permanent == targetPermanent;
        }

        bool CanUseCondition()
        {
            return IsPermanentExistsOnBattleArea(targetPermanent);
        }

        // Treat as Digimon
        TreatAsDigimonClass treatAsDigimonClass =
            CardEffectFactory.TreatAsDigimonStaticEffect(
                permanentCondition: PermanentCondition,
                isInheritedEffect: false,
                card: card,
                condition: CanUseCondition);

        treatAsDigimonClass.SetIsOptionEffect(activateClass.IsOptionEffect);

        AddEffectToPermanent(
            targetPermanent: targetPermanent,
            effectDuration: EffectDuration.UntilDigivolutionAttemptEnd,
            card: card,
            cardEffect: treatAsDigimonClass,
            timing: EffectTiming.None);

        // Change level only when specified
        if (level.HasValue)
        {
            ChangePermanentLevelClass changePermanentLevelClass =
                new ChangePermanentLevelClass();
    
            changePermanentLevelClass.SetUpChangePermanentLevelClass(
                (permanent, currentLevel) =>
                {
                    if (permanent == targetPermanent && CanUseCondition())
                    {
                        return level.Value;
                    }
    
                    return currentLevel;
                });
    
            changePermanentLevelClass.SetIsOptionEffect(activateClass.IsOptionEffect);
    
            AddEffectToPermanent(
                targetPermanent: targetPermanent,
                effectDuration: EffectDuration.UntilDigivolutionAttemptEnd,
                card: card,
                cardEffect: changePermanentLevelClass,
                timing: EffectTiming.None);
        }

        // Change color only when specified
        if (color.HasValue)
        {
            ChangeCardColorClass changeCardColorClass =
                new ChangeCardColorClass();

            changeCardColorClass.SetUpChangeCardColorClass(
                (cardSource, currentColors) =>
                {
                    if (cardSource != null &&
                        cardSource.PermanentOfThisCard() == targetPermanent &&
                        CanUseCondition())
                    {
                        return new List<CardColor> { color.Value };
                    }

                    return currentColors;
                });

            changeCardColorClass.SetIsOptionEffect(activateClass.IsOptionEffect);

            AddEffectToPermanent(
                targetPermanent: targetPermanent,
                effectDuration: EffectDuration.UntilDigivolutionAttemptEnd,
                card: card,
                cardEffect: changeCardColorClass,
                timing: EffectTiming.None);
        }

        yield return null;
    }

    #endregion
}
