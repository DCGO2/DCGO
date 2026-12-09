using System.Collections.Generic;

// Thundermon
public class BT8_061 : CEntity_Effect
{
    public override List<ICardEffect> CardEffects(EffectTiming timing, CardSource card)
    {
        List<ICardEffect> cardEffects = new List<ICardEffect>();

        #region Name Rule
        if (timing == EffectTiming.None)
        {
            cardEffects.Add(CardEffectFactory.NameIsAlso(card, "Mamemon"));
        }
        #endregion

        return cardEffects;
    }
}
